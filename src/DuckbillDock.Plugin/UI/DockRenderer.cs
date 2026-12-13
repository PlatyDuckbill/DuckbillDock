using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures;
using DuckbillDock.Core;
using DuckbillDock.Plugin.Execution;
using DuckbillDock.Plugin.Localization;

namespace DuckbillDock.Plugin.UI;

internal sealed unsafe class DockRenderer
{
    private sealed class HoverState { public double Until; public bool Open, Menu, Locked; public float Reveal; }
    private readonly Dictionary<Guid, HoverState> states = [];
    private readonly record struct SlotPayload(Guid Dock, Guid Button, Guid Owner, long Epoch);
    private readonly Guid owner = Guid.NewGuid();
    private double lastDraw;
    private long epoch;
    private static double Now => (double)Stopwatch.GetTimestamp() / Stopwatch.Frequency;
    private const ImGuiWindowFlags Flags = ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoMove |
        ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoFocusOnAppearing |
        ImGuiWindowFlags.NoBringToFrontOnFocus | ImGuiWindowFlags.NoNav;
    public void Reset() { states.Clear(); lastDraw = 0; epoch++; }
    private static float Finite(float value, float fallback, float min, float max) =>
        float.IsFinite(value) ? Math.Clamp(value, min, max) : fallback;
    private readonly record struct Rect(Vector2 Min, Vector2 Size)
    {
        public Vector2 Max => Min + Size;
        public bool Contains(Vector2 mouse) => mouse.X >= Min.X && mouse.Y >= Min.Y && mouse.X < Max.X && mouse.Y < Max.Y;
    }
    private static Rect Place(float x, float y, Vector2 size)
    {
        var viewport = ImGui.GetMainViewport();
        size = Vector2.Clamp(size, Vector2.One, Vector2.Max(Vector2.One, viewport.WorkSize));
        var offset = new Vector2(Finite(x, .1f, 0, 1), Finite(y, .3f, 0, 1)) * viewport.WorkSize;
        return new(viewport.WorkPos + Vector2.Clamp(offset, Vector2.Zero, Vector2.Max(Vector2.Zero, viewport.WorkSize - size)), size);
    }
    private static void StorePosition(DockDefinition dock, Vector2 position)
    {
        var viewport = ImGui.GetMainViewport();
        var offset = position - viewport.WorkPos;
        dock.X = Math.Clamp(offset.X / Math.Max(1, viewport.WorkSize.X), 0, 1);
        dock.Y = Math.Clamp(offset.Y / Math.Max(1, viewport.WorkSize.Y), 0, 1);
    }
    private static Rect ScreenEdge(DockDefinition dock, float scale)
    {
        // Observe the main game viewport without an input window covering its edge.
        var viewport = ImGui.GetMainViewport();
        var size = Vector2.Max(Vector2.One, viewport.Size);
        var width = Math.Min(Finite(dock.EdgeRevealWidth, 8, 2, 64) * scale, Math.Min(size.X, size.Y));
        return dock.RevealEdge switch
        {
            DockScreenEdge.Top => new(viewport.Pos, new(size.X, width)),
            DockScreenEdge.Bottom => new(viewport.Pos + new Vector2(0, size.Y - width), new(size.X, width)),
            DockScreenEdge.Left => new(viewport.Pos, new(width, size.Y)),
            DockScreenEdge.Right => new(viewport.Pos + new Vector2(size.X - width, 0), new(width, size.Y)),
            _ => default,
        };
    }
    private static Vector2 SlidePosition(DockDefinition dock, Rect bar, float reveal)
    {
        var viewport = ImGui.GetMainViewport();
        var start = dock.SlideFrom switch
        {
            DockScreenEdge.Top => new Vector2(bar.Min.X, viewport.Pos.Y - bar.Size.Y - 1),
            DockScreenEdge.Bottom => new Vector2(bar.Min.X, viewport.Pos.Y + viewport.Size.Y + 1),
            DockScreenEdge.Left => new Vector2(viewport.Pos.X - bar.Size.X - 1, bar.Min.Y),
            DockScreenEdge.Right => new Vector2(viewport.Pos.X + viewport.Size.X + 1, bar.Min.Y),
            _ => bar.Min,
        };
        // Smoothstep gives gentle starts/stops and continuous positions on reversal.
        var eased = reveal * reveal * (3 - 2 * reveal);
        return Vector2.Lerp(start, bar.Min, eased);
    }
    public void Draw(Configuration config, SettingsWindow settings, bool ready, bool clickArmed,
        IReadOnlyDictionary<Guid, TextKey?> availability, IReadOnlyDictionary<uint, ISharedImmediateTexture?> icons,
        IReadOnlyDictionary<Guid, GameEntry?> entries, IReadOnlyDictionary<string, ISharedImmediateTexture?> customIcons, Action<Guid, Guid> click)
    {
        var now = Now;
        var elapsed = lastDraw == 0 || now - lastDraw > .5 ? 0 : (float)Math.Max(0, now - lastDraw);
        if (!ready || now - lastDraw > .5) { states.Clear(); epoch++; }
        lastDraw = now;
        if (!ready) return;
        foreach (var id in states.Keys.Where(id => !config.Docks.Any(d => d.Id == id)).ToArray()) states.Remove(id);
        var scale = Math.Max(.5f, ImGui.GetFontSize() / 17f);
        Action? afterDraw = null;
        foreach (var dock in config.Docks.Take(Configuration.MaxDocks))
        {
            var edit = !dock.Locked;
            if (!edit && (!dock.Enabled || !Enum.IsDefined(dock.Visibility))) { states.Remove(dock.Id); continue; }
            if (!edit && dock.HideEmptySlots && dock.Shortcuts.Count == 0) { states.Remove(dock.Id); continue; }
            if (!states.TryGetValue(dock.Id, out var state)) states[dock.Id] = state = new() { Locked = dock.Locked };
            if (state.Locked != dock.Locked) { state.Open = false; state.Until = 0; state.Reveal = 0; state.Locked = dock.Locked; }
            var columns = Math.Clamp(dock.Columns, 1, Configuration.MaxAxis);
            var rows = Math.Clamp(dock.Rows, 1, Configuration.MaxAxis);
            var slot = Finite(dock.ButtonSize, 44, 20, 128) * scale;
            var spacing = Finite(dock.Spacing, 4, 0, 24) * scale;
            var editorPadding = new Vector2(6 * scale);
            var padding = edit ? editorPadding : Vector2.Zero;
            var gridSize = new Vector2(columns * slot + (columns - 1) * spacing, rows * slot + (rows - 1) * spacing);
            var framePadX = MathF.Round(ImGui.GetFontSize() * .55f);
            var exitWidth = ImGui.CalcTextSize(UiText.Get(TextKey.EndEditMode)).X + framePadX * 2;
            var editorWidth = Math.Max(gridSize.X, ImGui.CalcTextSize(dock.Name).X + framePadX * 2 + spacing + exitWidth);
            var header = ImGui.GetFrameHeight() + spacing;
            var gridOffset = Vector2.Round(editorPadding + new Vector2(0, header));
            var contentSize = edit ? new Vector2(editorWidth, gridSize.Y + header) : gridSize;
            var border = edit ? 1f : 0f;
            // Clamp one common editor footprint in both modes, then anchor run
            // mode to its grid origin. Removing the header never moves a slot.
            var requiredSize = editorPadding * 2 + new Vector2(editorWidth, gridSize.Y + header) + new Vector2(2);
            var editor = Place(dock.X, dock.Y, new(MathF.Ceiling(requiredSize.X), MathF.Ceiling(requiredSize.Y)));
            var bar = edit ? editor : new Rect(editor.Min + gridOffset, new(MathF.Ceiling(gridSize.X), MathF.Ceiling(gridSize.Y)));
            var trigger = dock.UseBarAreaForHover ? bar : Place(dock.HoverX, dock.HoverY,
                new Vector2(Finite(dock.HoverWidth, 180, 8, 1200), Finite(dock.HoverHeight, 24, 8, 600)) * scale);
            var overEdge = dock.RevealOnScreenEdge && Enum.IsDefined(dock.RevealEdge) && ScreenEdge(dock, scale).Contains(ImGui.GetMousePos());
            var overTrigger = !edit && dock.Visibility == DockVisibility.OnHover &&
                (overEdge || !state.Open && Trigger(dock.Id, trigger));
            var bridge = new Rect(Vector2.Min(trigger.Min, bar.Min), Vector2.Max(trigger.Max, bar.Max) - Vector2.Min(trigger.Min, bar.Min));
            // The original hover bridge stays local to the bar/reveal area. Edge
            // reveal adds an opening condition, not a screen-wide keep-open rectangle.
            if (overTrigger || state.Open && !ImGui.IsWindowHovered(ImGuiHoveredFlags.AnyWindow) && bridge.Contains(ImGui.GetMousePos()))
                state.Until = now + Math.Clamp(dock.CloseDelayMs, 150, 2000) / 1000d;
            var animate = !edit && dock.Visibility == DockVisibility.OnHover && dock.SlideEnabled && Enum.IsDefined(dock.SlideFrom);
            var visible = edit || state.Menu || dock.Visibility == DockVisibility.Always || overTrigger ||
                state.Open && (now <= state.Until || animate && state.Reveal < 1);
            if (animate)
            {
                var wasOpening = visible && state.Reveal < 1;
                var step = elapsed * 1000 / Math.Clamp(dock.SlideDurationMs, 100, 1000);
                state.Reveal = Math.Clamp(state.Reveal + (visible ? step : -step), 0, 1);
                // Start the full close delay after arrival, even if it is shorter
                // than the animation. The bar must not reverse halfway into opening.
                if (wasOpening) state.Until = now + Math.Clamp(dock.CloseDelayMs, 150, 2000) / 1000d;
            }
            else state.Reveal = visible ? 1 : 0;
            var interactive = !animate || visible && state.Reveal >= 1;
            if (visible || state.Reveal > 0)
            {
                if (animate) ImGui.SetNextWindowViewport(ImGui.GetMainViewport().ID);
                ImGui.SetNextWindowPos(animate ? SlidePosition(dock, bar, state.Reveal) : bar.Min);
                ImGui.SetNextWindowSize(bar.Size);
                ImGui.SetNextWindowContentSize(contentSize);
                ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(spacing));
                ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, padding);
                ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
                ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, border);
                if (ImGui.Begin($"###DuckbillDock.Bar.{dock.Id}", Flags | ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse |
                    (interactive ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoInputs) |
                    (edit ? ImGuiWindowFlags.None : ImGuiWindowFlags.NoBackground)))
                {
                    ImGui.SetScrollX(0); ImGui.SetScrollY(0);
                    using var content = GameThemeChrome.Content();
                    if (edit)
                    {
                        ImGui.SetCursorPos(editorPadding);
                        var pressed = GameThemeChrome.Button(dock.Name.Replace('#', '＃') + "###DockHandle", new(editorWidth - exitWidth - spacing, 0));
                        if (!dock.PositionLocked && ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
                        { StorePosition(dock, bar.Min + ImGui.GetIO().MouseDelta); settings.MarkDirty(); }
                        if (pressed && ImGui.GetMouseDragDelta(ImGuiMouseButton.Left).LengthSquared() == 0) settings.OpenDock(dock);
                        if (ImGui.IsItemHovered()) ImGui.SetTooltip(dock.Name);
                        ImGui.SameLine();
                        if (GameThemeChrome.Button(UiText.Get(TextKey.EndEditMode) + "###EndEdit", new(exitWidth, 0)))
                            settings.SetEditMode(dock, false);
                    }
                    ImGui.SetCursorPos(edit ? gridOffset : Vector2.Zero);
                    var gridStart = ImGui.GetCursorPos();
                    var first = Math.Clamp((int)((ImGui.GetScrollY() - gridStart.Y) / Math.Max(1, slot + spacing)), 0, rows - 1);
                    var last = Math.Min(rows, first + (int)(bar.Size.Y / Math.Max(1, slot + spacing)) + 3);
                    var canArrange = edit;
                    for (var row = first; row < last; row++)
                    for (var col = 0; col < columns; col++)
                    {
                        var index = row * columns + col;
                        var button = dock.Shortcuts.FirstOrDefault(b => b.Slot == index);
                        if (!edit && dock.HideEmptySlots && button is null) continue;
                        ImGui.SetCursorPos(gridStart + new Vector2(col * (slot + spacing), row * (slot + spacing)));
                        ImGui.PushID(index);
                        var unavailable = button is null ? null : availability.TryGetValue(button.Id, out var reason) ? reason : TextKey.SessionUnknown;
                        var start = ImGui.GetCursorScreenPos();
                        var dim = button is not null && !edit && unavailable is not null;
                        if (dim) ImGui.PushStyleVar(ImGuiStyleVar.Alpha, ImGui.GetStyle().Alpha * .45f);
                        var pressed = GameThemeChrome.Button("###Slot", new(slot));
                        if (button is not null)
                        {
                            entries.TryGetValue(button.Id, out var entry);
                            var icon = button.IconId ?? entry?.Icon;
                            var wrap = button.CustomIconFile is { } file ? (customIcons.TryGetValue(file, out var custom) ? custom?.GetWrapOrDefault() : null) :
                                icon is { } id && icons.TryGetValue(id, out var texture) ? texture?.GetWrapOrDefault() : null;
                            if (wrap is not null)
                            {
                                var imageSize = new Vector2(wrap.Width, wrap.Height) * ((slot - 6) / Math.Max(1, Math.Max(wrap.Width, wrap.Height)));
                                var imageStart = start + (new Vector2(slot) - imageSize) / 2;
                                ImGui.GetWindowDrawList().AddImage(wrap.Handle, imageStart, imageStart + imageSize);
                            }
                            else Caption(start, new(slot), string.IsNullOrWhiteSpace(button.Name) ? entry?.Name ?? "?" : button.Name, ImGui.GetColorU32(ImGuiCol.Text));
                        }
                        if (dim) ImGui.PopStyleVar();
                        if (canArrange && button is not null && ImGui.BeginDragDropSource())
                        {
                            var payload = new SlotPayload(dock.Id, button.Id, owner, epoch);
                            ImGui.SetDragDropPayload("DuckbillDock.Slot", new ReadOnlySpan<byte>(&payload, sizeof(SlotPayload)));
                            ImGui.TextUnformatted(button.Name); ImGui.EndDragDropSource();
                        }
                        if (canArrange && DropTarget(out var source) && source.Owner == owner && source.Epoch == epoch)
                        {
                            var destination = index;
                            afterDraw = () => { if (source.Epoch == epoch) settings.MoveSlot(source.Dock, source.Button, dock, destination); };
                        }
                        if (button is not null && !string.IsNullOrWhiteSpace(button.Name) && ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                            ImGui.SetTooltip(button.Name);
                        if (interactive && pressed && ImGui.GetMouseDragDelta(ImGuiMouseButton.Left).LengthSquared() == 0)
                        {
                            if (edit) { if (!settings.ButtonEditorOpen) settings.EditSlot(dock, index); }
                            else if (button is null) settings.OpenDock(dock);
                            else if (clickArmed && unavailable is null) click(dock.Id, button.Id);
                            else if (unavailable is { } why) settings.Notify(why);
                        }
                        ImGui.PopID();
                    }
                    ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10 * scale));
                    var menu = ImGui.BeginPopupContextWindow("DockMenu", ImGuiPopupFlags.MouseButtonRight);
                    if (menu) { Context(dock, settings); ImGui.EndPopup(); }
                    ImGui.PopStyleVar();
                    state.Menu = menu;
                    if (ImGui.IsWindowHovered() || state.Menu || ImGui.IsWindowFocused() && ImGui.IsAnyItemActive())
                        state.Until = now + Math.Clamp(dock.CloseDelayMs, 150, 2000) / 1000d;
                }
                ImGui.End(); ImGui.PopStyleVar(4);
            }
            state.Open = visible;
        }
        afterDraw?.Invoke();
    }
    private static bool DropTarget(out SlotPayload source)
    {
        source = default;
        if (!ImGui.BeginDragDropTarget()) return false;
        var payload = ImGui.AcceptDragDropPayload("DuckbillDock.Slot");
        var delivered = !payload.IsNull && payload.IsDelivery() && payload.DataSize == sizeof(SlotPayload);
        if (delivered) source = *(SlotPayload*)payload.Data;
        ImGui.EndDragDropTarget();
        return delivered;
    }
    private static void Context(DockDefinition dock, SettingsWindow settings)
    {
        if (ImGui.MenuItem(UiText.Get(TextKey.BarSettings))) settings.OpenDock(dock);
        if (ImGui.MenuItem(UiText.Get(TextKey.EditModeChoice), "", !dock.Locked)) settings.SetEditMode(dock, dock.Locked);
        if (ImGui.MenuItem(UiText.Get(TextKey.PositionLocked), "", dock.PositionLocked))
        { dock.PositionLocked = !dock.PositionLocked; settings.MarkDirty(); }
    }
    private static bool Trigger(Guid id, Rect rect)
    {
        ImGui.SetNextWindowPos(rect.Min); ImGui.SetNextWindowSize(rect.Size);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowMinSize, Vector2.One);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowBorderSize, 0);
        ImGui.SetNextWindowBgAlpha(0);
        var hovered = false;
        if (ImGui.Begin($"###DuckbillDock.Trigger.{id}", Flags | ImGuiWindowFlags.NoScrollbar)) hovered = ImGui.IsWindowHovered();
        ImGui.End(); ImGui.PopStyleVar(3); return hovered;
    }
    private static void Caption(Vector2 start, Vector2 size, string text, uint color)
    {
        if (size.Y < ImGui.GetFontSize() + 2) return;
        var width = Math.Max(1, size.X - 8);
        var maxLines = Math.Clamp((int)(size.Y / ImGui.GetFontSize()), 1, 2);
        var lines = new List<string>(); var current = "";
        foreach (var rune in text.EnumerateRunes())
        {
            var next = current + rune;
            if (current.Length > 0 && ImGui.CalcTextSize(next).X > width)
            { lines.Add(current); current = rune.ToString(); if (lines.Count == maxLines) break; }
            else current = next;
        }
        if (lines.Count < maxLines && current.Length > 0) lines.Add(current);
        var draw = ImGui.GetWindowDrawList(); draw.PushClipRect(start + Vector2.One, start + size - Vector2.One, true);
        var top = start.Y + Math.Max(0, (size.Y - lines.Count * ImGui.GetFontSize()) / 2);
        for (var i = 0; i < lines.Count; i++) draw.AddText(new(start.X + Math.Max(4, (size.X - ImGui.CalcTextSize(lines[i]).X) / 2), top + i * ImGui.GetFontSize()), color, lines[i]);
        draw.PopClipRect();
    }
}
