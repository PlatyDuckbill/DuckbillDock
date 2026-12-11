#Requires -Version 7.0
[CmdletBinding()]
param(
    [switch]$SkipBuild,
    [string]$OutputDirectory
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$dockRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
if (!$SkipBuild) { & (Join-Path $PSScriptRoot 'build.ps1') -Configuration Release }
$built = Join-Path $dockRoot 'src/DuckbillDock.Plugin/bin/Release'
$manifest = Get-Content -LiteralPath (Join-Path $built 'DuckbillDock.json') -Raw | ConvertFrom-Json -AsHashtable
$version = [string]$manifest.AssemblyVersion
$repo = 'https://github.com/PlatyDuckbill/DuckbillDock'
if ($manifest.InternalName -cne 'DuckbillDock' -or $manifest.RepoUrl -cne $repo -or $manifest.DalamudApiLevel -ne 15) {
    throw 'Unexpected release manifest identity, repository or API.'
}
if ([Reflection.AssemblyName]::GetAssemblyName((Join-Path $built 'DuckbillDock.dll')).Version.ToString() -cne $version) {
    throw 'Release manifest and DLL versions differ.'
}
if (!$OutputDirectory) {
    $OutputDirectory = Join-Path $dockRoot ('artifacts/release/' + $version + '-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
}
$OutputDirectory = [IO.Path]::GetFullPath($OutputDirectory)
New-Item -ItemType Directory -Path $OutputDirectory -Force | Out-Null
$assetName = "DuckbillDock-$version.zip"
$assetUrl = "$repo/releases/download/v$version/$assetName"
foreach ($name in @('DownloadLinkInstall','DownloadLinkUpdate')) { $manifest[$name] = $assetUrl }
[void]$manifest.Remove('DownloadLinkTesting')
$manifest.IconUrl = "https://raw.githubusercontent.com/PlatyDuckbill/DuckbillDock/v$version/assets/duckbilldock-icon.png"
$manifest.IsHide = $false
$manifest.IsTestingExclusive = $false
$manifestJson = ($manifest | ConvertTo-Json -Depth 20) + "`n"
$files = @('DuckbillDock.dll','DuckbillDock.Core.dll','DuckbillDock.deps.json','DuckbillDock.json',
    'ko/DuckbillDock.resources.dll','images/icon.png','THIRD-PARTY-NOTICES.txt')
foreach ($file in $files) {
    if (!(Test-Path -LiteralPath (Join-Path $built $file) -PathType Leaf)) { throw "Missing release file: $file" }
}
$archivePath = Join-Path $OutputDirectory $assetName
$stream = [IO.File]::Open($archivePath, [IO.FileMode]::CreateNew)
try {
    $zip = [IO.Compression.ZipArchive]::new($stream, [IO.Compression.ZipArchiveMode]::Create, $true)
    try {
        foreach ($file in ($files | Sort-Object)) {
            $entry = $zip.CreateEntry($file, [IO.Compression.CompressionLevel]::Optimal)
            $entry.LastWriteTime = [DateTimeOffset]::new(2000,1,1,0,0,0,[TimeSpan]::Zero)
            $destination = $entry.Open()
            try {
                if ($file -ceq 'DuckbillDock.json') {
                    $bytes = [Text.Encoding]::UTF8.GetBytes($manifestJson)
                    $destination.Write($bytes, 0, $bytes.Length)
                } else {
                    $source = [IO.File]::OpenRead((Join-Path $built $file))
                    try { $source.CopyTo($destination) } finally { $source.Dispose() }
                }
            } finally { $destination.Dispose() }
        }
    } finally { $zip.Dispose() }
} finally { $stream.Dispose() }

# Inspect the actual upload archive, not the SDK's separate intermediate ZIP.
$zip = [IO.Compression.ZipFile]::OpenRead($archivePath)
try {
    $actual = @($zip.Entries.FullName | Sort-Object)
    if (($actual -join "`n") -cne (($files | Sort-Object) -join "`n")) { throw 'Unexpected archive entries.' }
    foreach ($file in $files | Where-Object { $_ -cne 'DuckbillDock.json' }) {
        $content = $zip.GetEntry($file).Open()
        try { $packedHash = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($content)) }
        finally { $content.Dispose() }
        if ($packedHash -cne (Get-FileHash -LiteralPath (Join-Path $built $file) -Algorithm SHA256).Hash) {
            throw "Archive content differs: $file"
        }
    }
    $reader = [IO.StreamReader]::new($zip.GetEntry('DuckbillDock.json').Open())
    try { $packedManifest = $reader.ReadToEnd() | ConvertFrom-Json } finally { $reader.Dispose() }
    if ($packedManifest.AssemblyVersion -cne $version -or $packedManifest.DownloadLinkInstall -cne $assetUrl) {
        throw 'Archive release manifest mismatch.'
    }
} finally { $zip.Dispose() }
$hash = (Get-FileHash -LiteralPath $archivePath -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $OutputDirectory "$assetName.sha256"), "$hash  $assetName`n", [Text.UTF8Encoding]::new($false))
[IO.File]::WriteAllText((Join-Path $OutputDirectory 'release.json'), $manifestJson, [Text.UTF8Encoding]::new($false))
[pscustomobject]@{Version=$version;Tag="v$version";Archive=$archivePath;Sha256=$hash;
    Checksums=(Join-Path $OutputDirectory "$assetName.sha256");ReleaseManifest=(Join-Path $OutputDirectory 'release.json');
    Entries=$files.Count} | ConvertTo-Json
