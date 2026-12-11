using Dalamud.Configuration;
using DuckbillDock.Core;

namespace DuckbillDock.Plugin;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public const int CurrentVersion = 7;
    public const int MaxDocks = 10;
    public const int MaxAxis = 12;
    public const int MaxSlots = MaxAxis * MaxAxis;
    public int Version { get; set; } = CurrentVersion;
    public string UiLanguage { get; set; } = "ko";
    public string Theme { get; set; } = "smoke";
    public List<DockDefinition> Docks { get; set; } = [];

    public bool HasSupportedGrid() => Docks.Count <= MaxDocks && Docks.All(d =>
        d.Columns is >= 1 and <= MaxAxis && d.Rows is >= 1 and <= MaxAxis &&
        d.Shortcuts.Count <= d.Rows * d.Columns &&
        d.Shortcuts.All(b => b.Slot >= 0 && b.Slot < d.Rows * d.Columns) &&
        d.Shortcuts.Select(b => b.Slot).Distinct().Count() == d.Shortcuts.Count);

    public bool MigrateKnownVersion()
    {
        // Schema 7 only adds an opt-in empty-slot display policy. Fixed slots,
        // coordinates and activation from schema 6 stay exactly as stored.
        if (Version == 6)
        {
            if (!HasSupportedGrid()) return false;
            Version = CurrentVersion; return true;
        }
        if (Version is not (1 or 2 or 3 or 4 or 5)) return false;
        // No truncation: an older file above the new limits stays unsupported
        // and untouched rather than silently losing bars or shortcuts.
        if (Docks.Count > MaxDocks || Docks.Any(d => d.Shortcuts.Count > MaxSlots)) return false;
        // Schema 1 stored commands but never executed them. Preserve their text, and
        // require an explicit opt-in to both each bar and each new typed action.
        foreach (var dock in Docks)
        {
            if (Version == 1)
            {
                dock.Enabled = false;
                foreach (var shortcut in dock.Shortcuts)
                {
                    shortcut.Enabled = false;
                    shortcut.Action = ShortcutAction.None;
                }
            }
            // Schema 2 only had separately positioned reveal areas. Keep their
            // coordinates and existing enablement; never move a user's bar here.
            if (Version < 3) dock.UseBarAreaForHover = false;
            if (Version <= 3) dock.Locked = true;
            // Legacy Command is preserved; it never opts into the new parser.
            if (Version <= 3)
                foreach (var button in dock.Shortcuts) { button.Input = ""; button.Game = null; }
            // The old ordered list becomes stable row-major slots. Preserve
            // every button and its enabled state; expand rows if necessary.
            dock.Columns = Math.Clamp(dock.Columns, 1, MaxAxis);
            dock.Rows = Math.Clamp(Math.Max(dock.Rows, (dock.Shortcuts.Count + dock.Columns - 1) / dock.Columns), 1, MaxAxis);
            if (dock.Rows * dock.Columns < dock.Shortcuts.Count)
            { dock.Columns = MaxAxis; dock.Rows = (dock.Shortcuts.Count + MaxAxis - 1) / MaxAxis; }
            for (var i = 0; i < dock.Shortcuts.Count; i++) dock.Shortcuts[i].Slot = i;
        }
        Version = CurrentVersion;
        return true;
    }
}
