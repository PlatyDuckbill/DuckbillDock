#Requires -Version 7.0
[CmdletBinding()]
param(
    [ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug',
    [string]$DalamudPath = $env:DALAMUD_HOME
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
. (Join-Path $PSScriptRoot 'enter-dev.ps1') -DalamudPath $DalamudPath
$dockRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
Push-Location -LiteralPath $dockRoot
try {
    dotnet restore DuckbillDock.slnx --locked-mode --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Locked dependency restore failed.' }
    dotnet build DuckbillDock.slnx -c $Configuration --no-restore --nologo
    if ($LASTEXITCODE -ne 0) { throw 'Build failed.' }
    $output = Join-Path $dockRoot "src/DuckbillDock.Plugin/bin/$Configuration"
    $dll = Join-Path $output 'DuckbillDock.dll'
    dotnet run --project tools/GameDataProbe -c $Configuration --no-build -- resources $dll
    if ($LASTEXITCODE -ne 0) { throw 'Built DLL resource/reference verification failed.' }
    foreach ($file in @('DuckbillDock.dll','DuckbillDock.Core.dll','DuckbillDock.json','DuckbillDock.deps.json',
        'ko/DuckbillDock.resources.dll','images/icon.png','THIRD-PARTY-NOTICES.txt')) {
        if (!(Test-Path -LiteralPath (Join-Path $output $file) -PathType Leaf)) { throw "Missing output: $file" }
    }
    [xml]$project = Get-Content -LiteralPath 'src/DuckbillDock.Plugin/DuckbillDock.Plugin.csproj' -Raw
    $version = [string]$project.Project.PropertyGroup.Version
    $manifest = Get-Content -LiteralPath (Join-Path $output 'DuckbillDock.json') -Raw | ConvertFrom-Json
    $identity = [Reflection.AssemblyName]::GetAssemblyName($dll)
    if ($manifest.InternalName -cne 'DuckbillDock' -or $manifest.DalamudApiLevel -ne 15 -or
        $manifest.AssemblyVersion -ne $version -or $identity.Version.ToString() -ne $version -or
        $manifest.RepoUrl -cne 'https://github.com/PlatyDuckbill/DuckbillDock') { throw 'Manifest/DLL identity, version, API or URL mismatch.' }
    $icon = Join-Path $dockRoot 'assets/duckbilldock-icon.png'
    $bytes = [IO.File]::ReadAllBytes($icon)
    if ([Convert]::ToHexString($bytes[0..7]) -cne '89504E470D0A1A0A' -or
        [Convert]::ToHexString($bytes[16..23]) -cne '0000020000000200' -or $bytes[25] -ne 6) { throw 'Expected 512x512 RGBA PNG.' }
    if ((Get-FileHash -LiteralPath $icon).Hash -cne
        (Get-FileHash -LiteralPath (Join-Path $output 'images/icon.png')).Hash) { throw 'Output icon differs from source.' }
    if ($manifest.IconUrl -cne 'https://raw.githubusercontent.com/PlatyDuckbill/DuckbillDock/main/assets/duckbilldock-icon.png') { throw 'Unexpected development icon URL.' }
    $deps = [IO.File]::ReadAllText((Join-Path $output 'DuckbillDock.deps.json'))
    if ($deps -match 'DuckbillTweak|DuckbillFisher|DuckbillCalendar|DuckbillBattleTrace|KamiToolKit') {
        throw 'Another plugin or UI library leaked into runtime dependencies.'
    }
    foreach ($hostFile in @('Dalamud.dll','FFXIVClientStructs.dll','Lumina.dll','Dalamud.Bindings.ImGui.dll')) {
        if (Test-Path -LiteralPath (Join-Path $output $hostFile)) { throw "Host file must not be redistributed: $hostFile" }
    }
    Write-Output 'Manifest=Identity/API/VersionMatch; Icon=512x512/RGBA/SourceMatch; HostDlls=NotBundled'
    Write-Output "Development DLL: $dll"
} finally { Pop-Location }
