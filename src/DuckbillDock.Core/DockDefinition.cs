namespace DuckbillDock.Core;

// Persisted definitions only. Rendering, game access and execution belong in Plugin.
public sealed class DockDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Dock";
    public bool Enabled { get; set; }
    public int Columns { get; set; } = 4;
    public int Rows { get; set; } = 2;
    public DockVisibility Visibility { get; set; } = DockVisibility.OnHover;
    public List<ShortcutDefinition> Shortcuts { get; set; } = [];
}

public enum DockVisibility
{
    Always,
    OnHover,
}

public sealed class ShortcutDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Command { get; set; } = "";
    public uint? IconId { get; set; }
}
