using System.Collections;
using System.Reflection;
using System.Resources;
using System.Runtime.Loader;
using System.Text.RegularExpressions;
using System.Xml.Linq;

if (args.Length != 2 || args[0] != "resources")
    throw new ArgumentException("Usage: resources <DuckbillDock.dll>; DALAMUD_HOME must point to the pinned compile references.");
var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../"));
var dll = Path.GetFullPath(args[1]);
var output = Path.GetDirectoryName(dll)!;
var referenceDirectory = Environment.GetEnvironmentVariable("DALAMUD_HOME")
    ?? throw new InvalidOperationException("Set DALAMUD_HOME using scripts/enter-dev.ps1.");
var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(dll);
if (assembly.GetName().Name != "DuckbillDock") throw new InvalidDataException("Unexpected plugin identity.");
var references = assembly.GetReferencedAssemblies();
if (references.Single(value => value.Name == "Dalamud").Version?.ToString() != "15.0.3.7")
    throw new InvalidDataException("Plugin does not target the pinned KR Dalamud assembly.");
foreach (var reference in references)
{
    var bundled = Path.Combine(referenceDirectory, reference.Name + ".dll");
    if (!File.Exists(bundled)) continue;
    var expected = AssemblyName.GetAssemblyName(bundled);
    if (reference.Version != expected.Version)
        throw new InvalidDataException($"Shared dependency version mismatch: {reference.Name}");
    if (File.Exists(Path.Combine(output, reference.Name + ".dll")))
        throw new InvalidDataException($"Host dependency copied to plugin output: {reference.Name}");
    Console.WriteLine($"SharedReference={reference.Name}/{reference.Version}; PinnedMatch=True");
}
var core = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(output, "DuckbillDock.Core.dll"));
if (core.GetName().Name != "DuckbillDock.Core" || core.GetReferencedAssemblies().Any(reference =>
    reference.Name is not null && (reference.Name.StartsWith("Dalamud") || reference.Name.StartsWith("Lumina")
        || reference.Name.StartsWith("FFXIV") || reference.Name.StartsWith("ImGui"))))
    throw new InvalidDataException("Core must not depend on game/UI assemblies.");
var keys = Enum.GetNames(assembly.GetType("DuckbillDock.Plugin.Localization.TextKey", throwOnError: true)!)
    .ToHashSet(StringComparer.Ordinal);
Dictionary<string, string>? neutral = null;
foreach (var culture in new[] { "", "ko" })
{
    var suffix = culture == "" ? "" : "." + culture;
    var source = XDocument.Load(Path.Combine(root, $"src/DuckbillDock.Plugin/Localization/Strings{suffix}.resx"))
        .Root!.Elements("data").ToDictionary(element => element.Attribute("name")!.Value, element => element.Element("value")!.Value);
    if (!keys.SetEquals(source.Keys)) throw new InvalidDataException("Localization enum/source keys differ.");
    var resourceAssembly = culture == "" ? assembly : AssemblyLoadContext.Default.LoadFromAssemblyPath(
        Path.Combine(output, culture, "DuckbillDock.resources.dll"));
    using var stream = resourceAssembly.GetManifestResourceStream($"DuckbillDock.Plugin.Localization.Strings{suffix}.resources")
        ?? throw new InvalidDataException("Embedded localization is missing.");
    using var reader = new ResourceReader(stream);
    var actual = reader.Cast<DictionaryEntry>().ToDictionary(entry => (string)entry.Key, entry => (string)entry.Value!);
    if (actual.Count != source.Count || source.Any(pair => actual.GetValueOrDefault(pair.Key) != pair.Value))
        throw new InvalidDataException("Built localization differs from source.");
    if (neutral is null) neutral = source;
    else foreach (var (key, value) in source)
    {
        static string Slots(string text) => string.Join(',', Regex.Matches(text, @"\{\d+(?:[^{}]*)\}")
            .Select(match => match.Value).Order());
        if (Slots(value) != Slots(neutral[key])) throw new InvalidDataException($"Format placeholders differ: {key}");
    }
    Console.WriteLine($"Localization={(culture == "" ? "en-neutral" : culture)}; Keys={actual.Count}; SourceMatch=True");
}
Console.WriteLine("Core=GameIndependent; Resources=Verified; InGame=NotChecked");
