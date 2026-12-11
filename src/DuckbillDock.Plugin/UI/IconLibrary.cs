using System.Diagnostics;
using System.Security.Cryptography;
using Dalamud.Interface.Textures;
using Dalamud.Plugin.Services;

namespace DuckbillDock.Plugin.UI;

// All discovery, imports and texture requests run on Framework, not Draw.
internal sealed class IconLibrary(ITextureProvider textures, string directory)
{
    private readonly List<uint>[] found = [[], [], [], []];
    private readonly uint[] cursors = [1, 20000, 60000, 100000];
    private static readonly uint[] Ends = [19999, 59999, 99999, 999999];
    public bool Browsing { get; set; }
    public int Category { get; set; }
    private readonly int[] requested = [96, 96, 96, 96];
    public int LoadedCategory { get; private set; } = -1;
    public uint[] Items { get; private set; } = [];
    public bool Loading { get; private set; }
    public bool More { get; private set; }
    public Dictionary<string, ISharedImmediateTexture?> CustomTextures { get; } = [];

    public void ResetView()
    { Array.Fill(requested, 96); Items = []; LoadedCategory = -1; Loading = More = false; }

    public void RequestMore()
    {
        var category = Math.Clamp(Category, 0, 3);
        if (LoadedCategory == category && More && !Loading)
            requested[category] = Math.Min(1000000, requested[category] + 96);
    }

    public void Update()
    {
        if (!Browsing) return;
        var category = Math.Clamp(Category, 0, 3);
        var count = requested[category];
        var list = found[category];
        var timer = Stopwatch.StartNew();
        for (var i = 0; i < 256 && timer.ElapsedMilliseconds < 3 &&
             cursors[category] <= Ends[category] && list.Count < count + 1; i++)
        {
            var id = cursors[category]++;
            if (textures.TryGetIconPath(new GameIconLookup(id), out _)) list.Add(id);
        }
        var length = Math.Min(count, list.Count);
        if (LoadedCategory != category || Items.Length != length) Items = list.Take(length).ToArray();
        LoadedCategory = category;
        Loading = list.Count < count && cursors[category] <= Ends[category];
        More = list.Count > count || cursors[category] <= Ends[category];
    }

    public string Import(string path)
    {
        var extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg")) throw new InvalidDataException("Unsupported image.");
        using var input = File.OpenRead(path);
        if (input.Length is < 8 or > 8388608) throw new InvalidDataException("Image must be at most 8 MiB.");
        var bytes = new byte[(int)input.Length];
        input.ReadExactly(bytes);
        var png = bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
        var jpeg = bytes[0] == 255 && bytes[1] == 216 && bytes[2] == 255;
        if (!(extension == ".png" ? png : jpeg)) throw new InvalidDataException("Invalid image header.");
        var name = Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant() + (png ? ".png" : ".jpg");
        Directory.CreateDirectory(directory);
        var target = Path.Combine(directory, name);
        if (!File.Exists(target)) File.WriteAllBytes(target, bytes);
        return name;
    }

    public void UpdateCustom(IEnumerable<string?> names)
    {
        var needed = names.Where(n => !string.IsNullOrWhiteSpace(n)).Cast<string>().ToHashSet(StringComparer.Ordinal);
        foreach (var old in CustomTextures.Keys.Where(k => !needed.Contains(k)).ToArray()) CustomTextures.Remove(old);
        foreach (var name in needed)
        {
            if (CustomTextures.ContainsKey(name)) continue;
            if (name != Path.GetFileName(name) || name.Length != 68 ||
                !(name.EndsWith(".png", StringComparison.Ordinal) || name.EndsWith(".jpg", StringComparison.Ordinal)) ||
                name.AsSpan(0, 64).ContainsAnyExcept("0123456789abcdef".AsSpan()))
            { CustomTextures[name] = null; continue; }
            var path = Path.Combine(directory, name);
            try { CustomTextures[name] = File.Exists(path) ? textures.GetFromFile(path) : null; }
            catch { CustomTextures[name] = null; }
        }
    }
}
