using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using DuckbillDock.Core;
using DuckbillDock.Plugin.Execution;
using DuckbillDock.Plugin.Localization;

namespace DuckbillDock.Plugin.UI;

internal sealed partial class SettingsWindow(Configuration config, Action save, Action changed,
    IReadOnlyDictionary<uint, ISharedImmediateTexture?> icons,
    GameActions game, MacroEngine macros, IconLibrary library, Action<TextKey> report,
    Action<MacroInput, long> test, Action stop, bool readOnly)
    : Window("DuckbillDock###DuckbillDock.Settings")
{
    private Guid? selected, editingId, deleteDock;
    private int editingSlot;
    private Guid? fieldsDock;
    private int fieldColumns, fieldRows, fieldSize, fieldDelay;
    private ShortcutDefinition? draft;
    private bool buttonEditor, deleteButtonPending;
    public bool ButtonEditorOpen => IsOpen && buttonEditor;
    public bool SaveFailed { get; set; }
    public bool Dirty { get; set; }
    public Action? ShowChangelog { get; set; }
    public Func<bool>? HasUnreadChangelog { get; set; }
    public override void OnOpen()
    {
        if (!buttonEditor && HasUnreadChangelog?.Invoke() == true) ShowChangelog?.Invoke();
    }
    public void Notify(TextKey key) => report(key);
    public void ClearPreview()
    {
        draft = null;
        if (buttonEditor) IsOpen = false;
        buttonEditor = false; ResetEditorSearch();
    }
    public override void OnClose() { draft = null; buttonEditor = false; ResetEditorSearch(); }
    public void OpenManager() { selected = null; deleteDock = null; draft = null; buttonEditor = false; ResetEditorSearch(); IsOpen = true; }
    public void OpenDock(DockDefinition dock)
    { selected = dock.Id; fieldsDock = null; deleteDock = null; draft = null; buttonEditor = false; ResetEditorSearch(); IsOpen = true; }
    public void MarkDirty() { Dirty = true; SaveFailed = false; changed(); }
    public void SavedSuccessfully() { SaveFailed = Dirty = false; }
    private static string T(TextKey key) => UiText.Get(key);
    private static string L(TextKey key) => T(key) + "###" + key;
    private static string Safe(string name) => name.Replace('#', '＃');
    internal static int Capacity(DockDefinition dock) => Math.Clamp(dock.Rows, 1, Configuration.MaxAxis) * Math.Clamp(dock.Columns, 1, Configuration.MaxAxis);

    public void NewDock()
    {
        if (readOnly || config.Docks.Count >= Configuration.MaxDocks) { Notify(TextKey.BarLimitReached); return; }
        var dock = new DockDefinition { Name = T(TextKey.NewBar) + " " + (config.Docks.Count + 1),
            Visibility = DockVisibility.Always, Columns = 4, Rows = 1, UseBarAreaForHover = true,
            Locked = false, PositionLocked = false, X = .1f + config.Docks.Count * .02f, Y = .3f + config.Docks.Count * .03f };
        config.Docks.Add(dock); MarkDirty(); OpenDock(dock);
    }

    public void EditSlot(DockDefinition dock, int slot)
    {
        if (readOnly || dock.Locked || slot < 0 || slot >= Capacity(dock)) return;
        var button = dock.Shortcuts.FirstOrDefault(b => b.Slot == slot);
        selected = dock.Id; editingId = button?.Id; editingSlot = slot;
        draft = new()
        {
            Id = button?.Id ?? Guid.NewGuid(), Slot = slot, Name = button?.Name ?? "",
            Enabled = button?.Enabled ?? false,
            Action = button is { Action: not ShortcutAction.None } ? button.Action : ShortcutAction.Command,
            Input = button?.Input ?? "", Game = button?.Game,
            InputKind = button?.InputKind ?? CommandInputKind.SingleLine,
            MacroShared = button?.MacroShared ?? false, MacroSlot = button?.MacroSlot ?? 0,
            Command = button?.Command ?? "", IconId = button is null ? 0 : button.IconId,
            CustomIconFile = button?.CustomIconFile, Location = button?.Location,
        };
        deleteButtonPending = false; ResetEditorSearch();
        game.PreviewInput = draft.Input; buttonEditor = true; IsOpen = true;
    }

    public void MoveSlot(Guid sourceDock, Guid buttonId, DockDefinition target, int slot)
    {
        var origin = config.Docks.FirstOrDefault(d => d.Id == sourceDock);
        if (readOnly || origin is null || origin.Locked || target.Locked ||
            !config.Docks.Contains(target) || slot < 0 || slot >= Capacity(target)) return;
        var button = origin.Shortcuts.FirstOrDefault(b => b.Id == buttonId);
        if (button is null || button.Slot < 0 || button.Slot >= Capacity(origin) || origin == target && button.Slot == slot) return;
        var previous = button.Slot;
        var other = target.Shortcuts.FirstOrDefault(b => b.Slot == slot);
        if (ButtonEditorOpen && editingId is null && selected == target.Id && editingSlot == slot)
        { Notify(TextKey.SlotBeingEdited); return; }
        if (origin != target)
        {
            origin.Shortcuts.Remove(button); target.Shortcuts.Add(button);
            if (other is not null) { target.Shortcuts.Remove(other); origin.Shortcuts.Add(other); }
        }
        button.Slot = slot;
        if (other is not null) other.Slot = previous;
        // Keep an unsaved editor attached to the button's identity, even after
        // a swap or a move to another bar. Never overwrite an unrelated slot.
        if (ButtonEditorOpen && editingId is { } edited)
        {
            var ownerDock = config.Docks.FirstOrDefault(d => d.Shortcuts.Any(b => b.Id == edited));
            var current = ownerDock?.Shortcuts.FirstOrDefault(b => b.Id == edited);
            if (ownerDock is not null && current is not null && draft is not null)
            { selected = ownerDock.Id; editingSlot = current.Slot; draft.Slot = current.Slot; }
        }
        MarkDirty();
    }

    public void SetEditMode(DockDefinition dock, bool editing)
    {
        dock.Locked = !editing;
        MarkDirty();
    }

    public override void PreDraw()
    {
        var dock = config.Docks.FirstOrDefault(d => d.Id == selected);
        WindowName = "DuckbillDock · " + (buttonEditor ? T(TextKey.ButtonEditor) : dock is not null ? Safe(dock.Name) : T(TextKey.SettingsTitle)) + "###DuckbillDock.Settings";
        SizeConstraints = new() { MinimumSize = new(580, 430), MaximumSize = new(float.MaxValue) };
        ImGui.SetNextWindowSize(buttonEditor ? new(640, 560) : new Vector2(620, 540), ImGuiCond.Appearing);
        BgAlpha = GameThemeScope.Current?.Surface.W ?? .95f;
    }
    public override void Draw()
    {
        using var content = GameThemeChrome.Content(); GameThemeChrome.WindowSurface();
        if (readOnly) { ImGui.TextWrapped(UiText.Get(TextKey.UnsupportedConfig, config.Version)); return; }
        if (buttonEditor && draft is not null) { DrawButtonEditor(); return; }
        var dock = config.Docks.FirstOrDefault(d => d.Id == selected);
        var footer = ImGui.GetTextLineHeightWithSpacing() + ImGui.GetFrameHeightWithSpacing() + ImGui.GetFontSize() * .5f;
        if (ImGui.BeginChild("BarSettings", new Vector2(0, -footer), false))
        {
            if (dock is not null)
            {
                if (GameThemeChrome.SmallButton(L(TextKey.BackToBars))) { OpenManager(); }
                ImGui.Separator(); DrawDock(dock);
            }
            else
            {
                if (GameThemeChrome.Button(L(HasUnreadChangelog?.Invoke() == true ? TextKey.UpdatesNew : TextKey.UpdatesOpen), new(-1, 0)))
                    ShowChangelog?.Invoke();
                ImGui.Separator();
                ImGui.TextWrapped(T(TextKey.GridIntro));
                ImGui.BeginDisabled(config.Docks.Count >= Configuration.MaxDocks);
                if (GameThemeChrome.Button(L(TextKey.AddBar))) NewDock();
                ImGui.EndDisabled();
                ImGui.SameLine(); ImGui.TextUnformatted($"{config.Docks.Count} / {Configuration.MaxDocks}");
                ImGui.Separator();
                foreach (var bar in config.Docks.ToArray())
                {
                    ImGui.PushID(bar.Id.ToString());
                    if (GameThemeChrome.Button(Safe(bar.Name) + "###OpenBar", new(-1, 0))) OpenDock(bar);
                    ImGui.PopID();
                }
            }
        }
        ImGui.EndChild(); ImGui.Separator();
        ImGui.TextWrapped(T(SaveFailed ? TextKey.SaveFailed : Dirty ? TextKey.AutoSaving : TextKey.Saved));
        if (GameThemeChrome.Button(L(TextKey.Save))) save();
        ImGui.SameLine();
        if (GameThemeChrome.Button(L(TextKey.Done))) { save(); IsOpen = false; }
        if (macros.Running)
        { ImGui.SameLine(); if (GameThemeChrome.Button(L(TextKey.StopMacro))) stop(); }
        if (dock is not null)
        {
            var width = ImGui.CalcTextSize(T(TextKey.DeleteBar)).X + ImGui.GetStyle().FramePadding.X * 2 + 16;
            ImGui.SameLine(Math.Max(ImGui.GetCursorPosX() + 16, ImGui.GetWindowContentRegionMax().X - width));
            var popup = T(TextKey.DeleteBar) + "###DeleteDock";
            if (DangerButton(TextKey.DeleteBar, new(width, 0))) { deleteDock = dock.Id; ImGui.OpenPopup(popup); }
            var confirming = deleteDock == dock.Id;
            if (ImGui.BeginPopupModal(popup, ref confirming, ImGuiWindowFlags.AlwaysAutoResize | ImGuiWindowFlags.NoSavedSettings))
            {
                ImGui.TextUnformatted(dock.Name);
                ImGui.TextWrapped(T(TextKey.DeleteBarPrompt));
                ImGui.Separator();
                if (GameThemeChrome.Button(L(TextKey.Cancel))) { deleteDock = null; ImGui.CloseCurrentPopup(); }
                ImGui.SameLine();
                if (DangerButton(TextKey.ConfirmDelete))
                { config.Docks.Remove(dock); MarkDirty(); OpenManager(); ImGui.CloseCurrentPopup(); }
                ImGui.EndPopup();
            }
            if (!confirming) deleteDock = null;
        }
        else
        {
            ImGui.SameLine(); ImGui.SetNextItemWidth(140);
            if (GameThemeChrome.BeginCombo("###Language", config.UiLanguage == "en" ? "English" : "한국어"))
            {
                foreach (var language in new[] { "ko", "en" })
                    if (ImGui.Selectable(language == "ko" ? "한국어" : "English", config.UiLanguage == language))
                    { config.UiLanguage = language; MarkDirty(); }
                ImGui.EndCombo();
            }
        }
    }
    private void DrawDock(DockDefinition dock)
    {
        var scale = Math.Max(.5f, ImGui.GetFontSize() / 17f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(12 * scale, 6 * scale));
        try
        {
            ImGui.TextUnformatted(T(TextKey.Name));
            var name = dock.Name; ImGui.SetNextItemWidth(-1);
            if (ImGui.InputText("###DockName", ref name, 120)) { dock.Name = name; MarkDirty(); }
            var enabled = dock.Enabled;
            if (ImGui.Checkbox(L(TextKey.BarEnabled), ref enabled)) { dock.Enabled = enabled; MarkDirty(); }
            ImGui.SameLine(0, 20 * scale);
            var editing = !dock.Locked;
            if (ImGui.Checkbox(L(TextKey.EditModeChoice), ref editing)) SetEditMode(dock, editing);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(T(TextKey.GridEditHint));
            ImGui.SameLine(0, 20 * scale);
            var locked = dock.PositionLocked;
            if (ImGui.Checkbox(L(TextKey.PositionLocked), ref locked)) { dock.PositionLocked = locked; MarkDirty(); }
            ImGui.Separator();
            DrawBarOptions(dock);
        }
        finally { ImGui.PopStyleVar(); }
    }
    private static bool DangerButton(TextKey key, Vector2 size = default)
    {
        ImGui.PushStyleColor(ImGuiCol.Button, new Vector4(.43f, .19f, .18f, 1));
        ImGui.PushStyleColor(ImGuiCol.ButtonHovered, new Vector4(.58f, .24f, .22f, 1));
        ImGui.PushStyleColor(ImGuiCol.ButtonActive, new Vector4(.36f, .13f, .12f, 1));
        ImGui.PushStyleColor(ImGuiCol.Text, new Vector4(1, .95f, .92f, 1));
        try { return ImGui.Button(L(key), size); }
        finally { ImGui.PopStyleColor(4); }
    }
    private void DrawBarOptions(DockDefinition dock)
    {
        if (fieldsDock != dock.Id)
        {
            fieldsDock = dock.Id; fieldColumns = dock.Columns; fieldRows = dock.Rows;
            fieldSize = (int)dock.ButtonSize; fieldDelay = dock.CloseDelayMs;
        }
        if (ImGui.BeginTable("GridDimensions", 2, ImGuiTableFlags.SizingStretchSame))
        {
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.Columns)); ImGui.SetNextItemWidth(-1);
            var edited = ImGui.InputInt("###GridColumns", ref fieldColumns, 1, 1);
            if (CommitNumber(edited))
            { Resize(dock, dock.Rows, fieldColumns); fieldColumns = dock.Columns; }
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.Rows)); ImGui.SetNextItemWidth(-1);
            edited = ImGui.InputInt("###GridRows", ref fieldRows, 1, 1);
            if (CommitNumber(edited))
            { Resize(dock, fieldRows, dock.Columns); fieldRows = dock.Rows; }
            ImGui.EndTable();
        }
        ImGui.TextDisabled(UiText.Get(TextKey.GridCapacity, dock.Rows, dock.Columns, Capacity(dock)));
        ImGui.TextUnformatted(T(TextKey.ButtonSize));
        if (ImGui.BeginTable("ButtonDimensions", 2, ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("Size", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("ExactSize", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 7);
            ImGui.TableNextColumn(); ImGui.SetNextItemWidth(-1);
            var size = (int)dock.ButtonSize;
            if (ImGui.SliderInt("###ButtonSize", ref size, 20, 128, "%d px", ImGuiSliderFlags.AlwaysClamp))
            { dock.ButtonSize = Math.Clamp(size, 20, 128); fieldSize = (int)dock.ButtonSize; MarkDirty(); }
            ImGui.TableNextColumn(); ImGui.SetNextItemWidth(-1);
            var edited = ImGui.InputInt("###ExactSize", ref fieldSize, 1, 4);
            if (CommitNumber(edited))
            {
                fieldSize = Math.Clamp(fieldSize, 20, 128);
                if (dock.ButtonSize != fieldSize) { dock.ButtonSize = fieldSize; MarkDirty(); }
            }
            ImGui.EndTable();
        }
        ImGui.Separator();
        if (ImGui.BeginTable("DisplayPolicy", 2, ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("Visibility", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Delay", ImGuiTableColumnFlags.WidthFixed, ImGui.GetFontSize() * 10);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.Visibility)); ImGui.SetNextItemWidth(-1);
            var visibility = Enum.IsDefined(dock.Visibility) ? (int)dock.Visibility : -1;
            if (GameThemeChrome.Combo("###Visibility", ref visibility, [T(TextKey.Always), T(TextKey.SimpleHide)], 2))
            {
                dock.Visibility = (DockVisibility)visibility;
                if (dock.Visibility == DockVisibility.OnHover) dock.UseBarAreaForHover = true;
                MarkDirty();
            }
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.CloseDelay)); ImGui.SetNextItemWidth(-1);
            ImGui.BeginDisabled(dock.Visibility != DockVisibility.OnHover);
            var edited = ImGui.InputInt("###CloseDelay", ref fieldDelay, 50, 250);
            if (CommitNumber(edited))
            {
                fieldDelay = Math.Clamp(fieldDelay, 150, 2000);
                if (dock.CloseDelayMs != fieldDelay) { dock.CloseDelayMs = fieldDelay; MarkDirty(); }
            }
            ImGui.EndDisabled(); ImGui.EndTable();
        }
        ImGui.BeginDisabled(dock.Visibility != DockVisibility.OnHover);
        var revealOnEdge = dock.RevealOnScreenEdge;
        var edgeRow = BeginBehaviorRow("EdgeRevealOptions", TextKey.RevealOnScreenEdge, TextKey.EdgeRevealHint, ref revealOnEdge, out var changed);
        if (changed) { dock.RevealOnScreenEdge = revealOnEdge; MarkDirty(); }
        if (edgeRow)
        {
            ImGui.BeginDisabled(!revealOnEdge);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.RevealEdge)); ImGui.SetNextItemWidth(-1);
            var edge = Enum.IsDefined(dock.RevealEdge) ? (int)dock.RevealEdge : -1;
            if (GameThemeChrome.Combo("###RevealEdge", ref edge,
                [T(TextKey.EdgeTop), T(TextKey.EdgeBottom), T(TextKey.EdgeLeft), T(TextKey.EdgeRight)], 4))
            { dock.RevealEdge = (DockScreenEdge)edge; MarkDirty(); }
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.EdgeRevealWidth)); ImGui.SetNextItemWidth(-1);
            var width = dock.EdgeRevealWidth;
            if (ImGui.SliderFloat("###EdgeRevealWidth", ref width, 2, 64, "%.0f px", ImGuiSliderFlags.AlwaysClamp))
            { dock.EdgeRevealWidth = Math.Clamp(width, 2, 64); MarkDirty(); }
            ImGui.EndDisabled(); ImGui.EndTable();
        }
        var slideEnabled = dock.SlideEnabled;
        var slideRow = BeginBehaviorRow("SlideOptions", TextKey.SlideEnabled, TextKey.SlideHint, ref slideEnabled, out changed);
        if (changed) { dock.SlideEnabled = slideEnabled; MarkDirty(); }
        if (slideRow)
        {
            ImGui.BeginDisabled(!slideEnabled);
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.SlideFrom)); ImGui.SetNextItemWidth(-1);
            var from = Enum.IsDefined(dock.SlideFrom) ? (int)dock.SlideFrom : -1;
            if (GameThemeChrome.Combo("###SlideFrom", ref from,
                [T(TextKey.SlideFromTop), T(TextKey.SlideFromBottom), T(TextKey.SlideFromLeft), T(TextKey.SlideFromRight)], 4))
            { dock.SlideFrom = (DockScreenEdge)from; MarkDirty(); }
            ImGui.TableNextColumn(); ImGui.TextUnformatted(T(TextKey.SlideDuration)); ImGui.SetNextItemWidth(-1);
            var duration = dock.SlideDurationMs;
            if (ImGui.SliderInt("###SlideDuration", ref duration, 100, 1000, "%d ms", ImGuiSliderFlags.AlwaysClamp))
            { dock.SlideDurationMs = Math.Clamp(duration, 100, 1000); MarkDirty(); }
            ImGui.EndDisabled(); ImGui.EndTable();
        }
        ImGui.EndDisabled();
        ImGui.Separator();
        var hideEmpty = dock.HideEmptySlots;
        if (ImGui.Checkbox(L(TextKey.HideEmptySlots), ref hideEmpty)) { dock.HideEmptySlots = hideEmpty; MarkDirty(); }
        ImGui.TextUnformatted(T(TextKey.Spacing)); ImGui.SetNextItemWidth(-1);
        var gap = dock.Spacing;
        if (ImGui.SliderFloat("###SlotSpacing", ref gap, 0, 24, "%.0f px")) { dock.Spacing = Math.Clamp(gap, 0, 24); MarkDirty(); }
    }
    private static bool BeginBehaviorRow(string id, TextKey option, TextKey hint, ref bool enabled, out bool changed)
    {
        // Reserve the same toggle width in both rows; wrap before controls get cramped.
        var labelWidth = Math.Max(ImGui.CalcTextSize(T(TextKey.RevealOnScreenEdge)).X, ImGui.CalcTextSize(T(TextKey.SlideEnabled)).X);
        var toggleWidth = labelWidth + ImGui.GetFrameHeight() + ImGui.CalcTextSize("(?)").X + ImGui.GetStyle().ItemSpacing.X * 3;
        var inline = ImGui.GetContentRegionAvail().X >= toggleWidth + ImGui.GetFontSize() * 18;
        changed = !inline && BehaviorToggle(option, hint, ref enabled);
        if (!ImGui.BeginTable(id, inline ? 3 : 2, ImGuiTableFlags.SizingStretchProp)) return false;
        if (inline) ImGui.TableSetupColumn("Toggle", ImGuiTableColumnFlags.WidthFixed, toggleWidth);
        ImGui.TableSetupColumn("Direction", ImGuiTableColumnFlags.WidthStretch, 1);
        ImGui.TableSetupColumn("Amount", ImGuiTableColumnFlags.WidthStretch, 1);
        if (inline)
        {
            ImGui.TableNextColumn(); ImGui.Dummy(new(0, ImGui.GetTextLineHeight()));
            changed = BehaviorToggle(option, hint, ref enabled);
        }
        return true;
    }
    private static bool BehaviorToggle(TextKey option, TextKey hint, ref bool enabled)
    {
        var changed = ImGui.Checkbox(L(option), ref enabled);
        var hovered = ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled);
        ImGui.SameLine(); ImGui.TextDisabled("(?)");
        if (hovered || ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
        {
            ImGui.BeginTooltip(); ImGui.PushTextWrapPos(ImGui.GetFontSize() * 26);
            ImGui.TextUnformatted(T(hint));
            ImGui.PopTextWrapPos(); ImGui.EndTooltip();
        }
        return changed;
    }
    private static bool CommitNumber(bool edited) => ImGui.IsItemDeactivatedAfterEdit() || edited && !ImGui.IsItemActive();
    private void Resize(DockDefinition dock, int rows, int columns)
    {
        rows = Math.Clamp(rows, 1, Configuration.MaxAxis); columns = Math.Clamp(columns, 1, Configuration.MaxAxis);
        if (dock.Shortcuts.Any(b => b.Slot >= rows * columns)) { Notify(TextKey.GridResizeBlocked); return; }
        dock.Rows = rows; dock.Columns = columns; MarkDirty();
    }
    private bool Apply(DockDefinition dock)
    {
        if (draft is null || dock.Locked || editingSlot < 0 || editingSlot >= Capacity(dock)) return false;
        var occupying = dock.Shortcuts.FirstOrDefault(b => b.Slot == editingSlot);
        if (occupying is not null && occupying.Id != editingId) { Notify(TextKey.SlotChanged); return false; }
        draft.Slot = editingSlot; draft.Enabled = true;
        if (string.IsNullOrWhiteSpace(draft.Name)) draft.Name = ExecutionLabel();
        var at = dock.Shortcuts.FindIndex(b => b.Id == editingId);
        if (at < 0) dock.Shortcuts.Add(draft); else dock.Shortcuts[at] = draft;
        MarkDirty(); save(); draft = null; buttonEditor = false; ResetEditorSearch(); IsOpen = false;
        return true;
    }
    private void DeleteEdited(DockDefinition dock)
    {
        var at = dock.Shortcuts.FindIndex(b => b.Id == editingId);
        if (at < 0 || dock.Locked) return;
        dock.Shortcuts.RemoveAt(at); MarkDirty(); save();
        draft = null; buttonEditor = false; deleteButtonPending = false; ResetEditorSearch(); IsOpen = false;
    }
    internal static TextKey ActionText(ShortcutAction action) => action switch
    {
        ShortcutAction.DockSettings => TextKey.DockSettings, ShortcutAction.DalamudSettings => TextKey.DalamudSettings,
        ShortcutAction.PluginInstaller => TextKey.PluginInstaller, ShortcutAction.CurrentMap => TextKey.CurrentMap,
        ShortcutAction.SavedMap => TextKey.SavedMap, ShortcutAction.Command => TextKey.CommandInput,
        ShortcutAction.Game => TextKey.GameIcon, _ => TextKey.NoAction,
    };
}
