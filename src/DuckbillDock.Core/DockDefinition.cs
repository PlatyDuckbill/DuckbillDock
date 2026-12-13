namespace DuckbillDock.Core;

// Persisted definitions only. Rendering, game access and execution belong in Plugin.
public sealed class DockDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Dock";
    public bool Enabled { get; set; }
    public bool Locked { get; set; } = true;
    public bool PositionLocked { get; set; }
    public bool HideEmptySlots { get; set; }
    public int Columns { get; set; } = 4;
    public int Rows { get; set; } = 2;
    public DockVisibility Visibility { get; set; } = DockVisibility.OnHover;
    public bool RevealOnScreenEdge { get; set; }
    public DockScreenEdge RevealEdge { get; set; } = DockScreenEdge.Bottom;
    public float EdgeRevealWidth { get; set; } = 8;
    public bool SlideEnabled { get; set; }
    // Entry direction is chosen explicitly, independently of the reveal edge.
    public DockScreenEdge SlideFrom { get; set; } = DockScreenEdge.Bottom;
    public int SlideDurationMs { get; set; } = 220;
    // Positions are fractions of the main viewport; dimensions are logical UI pixels.
    public float X { get; set; } = .1f;
    public float Y { get; set; } = .3f;
    public float ButtonSize { get; set; } = 44;
    public float Spacing { get; set; } = 4;
    public float HoverX { get; set; } = .1f;
    public float HoverY { get; set; } = .3f;
    public float HoverWidth { get; set; } = 180;
    public float HoverHeight { get; set; } = 24;
    // False preserves separately placed reveal areas in existing schema-2 files.
    public bool UseBarAreaForHover { get; set; }
    public int CloseDelayMs { get; set; } = 450;
    public List<ShortcutDefinition> Shortcuts { get; set; } = [];
}

public enum DockVisibility
{
    Always,
    OnHover,
}

public enum DockScreenEdge { Top, Bottom, Left, Right }

public sealed class ShortcutDefinition
{
    public int Slot { get; set; } = -1;
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Command { get; set; } = "";
    // Null preserves legacy automatic icons; 0 explicitly displays the name.
    // The two-tab editor freezes a legacy icon before changing either part.
    public uint? IconId { get; set; }
    public string? CustomIconFile { get; set; }
    public bool Enabled { get; set; }
    public ShortcutAction Action { get; set; }
    public MapLocation? Location { get; set; }
    public string Input { get; set; } = "";
    public CommandInputKind InputKind { get; set; }
    public bool MacroShared { get; set; }
    public int MacroSlot { get; set; }
    public GameBinding? Game { get; set; }
}

// Closed typed actions. Command is parsed by Plugin; no free-form chat/macro/IPC.
public enum ShortcutAction
{
    None,
    DockSettings,
    DalamudSettings,
    PluginInstaller,
    CurrentMap,
    SavedMap,
    Command,
    Game,
}

public enum GameBindingKind { Action, Item, GeneralAction, MainCommand, CraftAction, Mount, Companion }
public enum CommandInputKind { SingleLine, Script, SavedMacro }
public sealed record GameBinding(GameBindingKind Kind, uint Id, bool TargetSelf = false);

public sealed record MapLocation(uint TerritoryId, uint MapId, float X, float Y, float Z);
