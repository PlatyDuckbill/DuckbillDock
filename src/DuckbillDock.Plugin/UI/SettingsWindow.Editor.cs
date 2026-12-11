using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ImGuiFileDialog;
using DuckbillDock.Core;
using DuckbillDock.Plugin.Execution;
using DuckbillDock.Plugin.Localization;

namespace DuckbillDock.Plugin.UI;

internal sealed partial class SettingsWindow
{
    private readonly FileDialogManager imageDialog = new();
    private long editorGeneration;
    public long TestVersion { get; private set; }
    private (string Path, long Generation)? pendingImage;
    private bool imageFailed, legacyPicture;
    private ShortcutAction originalAction;
    private GameBinding? originalBinding;
    private string originalInput = "";
    private bool resetIconScroll;
    private uint[] viewportIcons = [];

    private void ResetEditorSearch()
    {
        editorGeneration++;
        TestVersion++;
        deleteButtonPending = false;
        pendingImage = null; imageFailed = false;
        library.Browsing = false; library.ResetView(); viewportIcons = []; resetIconScroll = true;
        imageDialog.Reset();
        legacyPicture = editingId is not null && draft is { IconId: null, CustomIconFile: null };
        originalAction = draft?.Action ?? ShortcutAction.None;
        originalBinding = draft?.Game;
        originalInput = draft?.Input ?? "";
    }

    public void DrawImageDialog() { if (IsOpen && buttonEditor) imageDialog.Draw(); }
    public string? EditorCustomImage => IsOpen && buttonEditor ? draft?.CustomIconFile : null;
    public MacroInput? EditorInput => IsOpen && buttonEditor && draft is not null ? MacroInput.From(draft) : null;

    // Called from Framework only: filesystem reads, imports and game data stay out of Draw.
    public void UpdateEditor()
    {
        if (!IsOpen || !buttonEditor || draft is null) return;
        if (legacyPicture)
        {
            var previous = originalAction == ShortcutAction.Game && originalBinding is not null ? game.Find(originalBinding) :
                originalAction == ShortcutAction.Command ? game.ResolveCommand(originalInput).Entry : null;
            draft.IconId = previous?.Icon ?? 0; legacyPicture = false;
        }
        if (pendingImage is { } request)
        {
            pendingImage = null;
            if (request.Generation != editorGeneration) return;
            try { draft.CustomIconFile = library.Import(request.Path); imageFailed = false; }
            catch { imageFailed = true; Notify(TextKey.ImageImportFailed); }
        }
    }

    public IEnumerable<uint> EditorIcons()
    {
        if (!IsOpen || !buttonEditor || draft is null) yield break;
        if (draft.IconId is > 0) yield return draft.IconId.Value;
        foreach (var id in viewportIcons) yield return id;
    }

    private bool ValidDraft => draft is { Action: ShortcutAction.Command } && !legacyPicture &&
        macros.PreviewInput == EditorInput && macros.Preview?.Plan is not null;
    private string ExecutionLabel() => ValidDraft ? draft!.InputKind switch
    {
        CommandInputKind.SavedMacro => macros.Preview?.Name ?? T(TextKey.SavedMacroInput),
        CommandInputKind.Script => T(TextKey.ScriptInput),
        _ => draft.Input,
    } : T(TextKey.NoAction);

    private void DrawButtonEditor()
    {
        var dock = config.Docks.FirstOrDefault(d => d.Id == selected);
        if (dock is null || dock.Locked || draft is null) { OpenManager(); return; }
        var scale = Math.Max(.5f, ImGui.GetFontSize() / 17f);
        ImGui.PushStyleVar(ImGuiStyleVar.ItemSpacing, new Vector2(8 * scale));
        var footer = ImGui.GetTextLineHeight() + ImGui.GetFrameHeight() + ImGui.GetStyle().ItemSpacing.Y * 3 + 3 * scale;
        if (ImGui.BeginChild("EditorContent", new Vector2(0, -footer), false))
        {
            ImGui.PushID("Summary");
            DrawEditorPicture(40 * scale);
            ImGui.SameLine();
            ImGui.BeginGroup();
            ImGui.TextUnformatted(T(TextKey.Name));
            ImGui.SetNextItemWidth(-1);
            var name = draft.Name;
            if (ImGui.InputText("###ButtonName", ref name, 120)) draft.Name = name;
            ImGui.EndGroup();
            ImGui.PopID();
            ImGui.Separator();
            if (ImGui.BeginTabBar("ButtonParts"))
            {
                if (ImGui.BeginTabItem(T(TextKey.PictureTab)))
                {
                    DrawIconTab();
                    ImGui.EndTabItem();
                }
                if (ImGui.BeginTabItem(T(TextKey.ExecutionTab)))
                {
                    library.Browsing = false; viewportIcons = [];
                    DrawExecutionTab();
                    ImGui.EndTabItem();
                }
                ImGui.EndTabBar();
            }
        }
        ImGui.EndChild();
        ImGui.Separator();
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        if (ImGui.BeginChild("EditorStatus", new Vector2(0, ImGui.GetTextLineHeight()), false,
            ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse))
        {
            var status = deleteButtonPending ? T(TextKey.DeleteButtonPrompt) : SaveFailed ? T(TextKey.SaveFailed) : !ValidDraft ? T(TextKey.SelectActionFirst) :
                UiText.Get(TextKey.ExecutionSummary, ExecutionLabel());
            ImGui.TextUnformatted(status);
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(status);
        }
        ImGui.EndChild();
        ImGui.PopStyleVar();
        var valid = ValidDraft && pendingImage is null && !deleteButtonPending;
        var rowStart = ImGui.GetCursorPosX();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        float Width(TextKey key) => ImGui.CalcTextSize(T(key)).X + ImGui.GetStyle().FramePadding.X * 2 + 12 * scale;
        var cancelWidth = Width(TextKey.Cancel);
        var saveWidth = Width(TextKey.ApplyOnly);
        if (GameThemeChrome.Button(L(TextKey.Cancel), new(cancelWidth, 0)))
        { if (deleteButtonPending) deleteButtonPending = false; else { IsOpen = false; OnClose(); } }
        var leftWidth = cancelWidth;
        if (editingId is not null)
        {
            ImGui.SameLine();
            var deleteWidth = Width(deleteButtonPending ? TextKey.ConfirmDelete : TextKey.DeleteButton);
            if (DangerButton(deleteButtonPending ? TextKey.ConfirmDelete : TextKey.DeleteButton, new(deleteWidth, 0)))
            { if (deleteButtonPending) DeleteEdited(dock); else deleteButtonPending = true; }
            leftWidth += 8 * scale + deleteWidth;
        }
        ImGui.SameLine(rowStart + Math.Max(leftWidth + 8 * scale, rowWidth - saveWidth));
        ImGui.BeginDisabled(!valid);
        if (GameThemeChrome.Button(L(TextKey.ApplyOnly), new(saveWidth, 0))) Apply(dock);
        ImGui.EndDisabled();
        ImGui.PopStyleVar();
    }

    private void DrawIconTab()
    {
        library.Browsing = true;
        var height = ImGui.GetFrameHeight();
        var scale = Math.Max(.5f, ImGui.GetFontSize() / 17f);
        float Width(TextKey key) => ImGui.CalcTextSize(T(key)).X + ImGui.GetStyle().FramePadding.X * 2 + 8 * scale;
        if (ImGui.BeginTable("IconActions", 3, ImGuiTableFlags.SizingStretchProp))
        {
            ImGui.TableSetupColumn("Category", ImGuiTableColumnFlags.WidthStretch);
            ImGui.TableSetupColumn("Import", ImGuiTableColumnFlags.WidthFixed, Width(TextKey.ImportImage));
            ImGui.TableSetupColumn("Clear", ImGuiTableColumnFlags.WidthFixed, Width(TextKey.UseName));
            ImGui.TableNextColumn();
            ImGui.SetNextItemWidth(-1);
            var category = library.Category;
            if (GameThemeChrome.Combo("###IconCategory", ref category,
                new[] { TextKey.IconSkills, TextKey.IconItems, TextKey.IconMenus, TextKey.IconOther }.Select(T).ToArray(), 4))
            { library.Category = category; viewportIcons = []; resetIconScroll = true; }
            ImGui.TableNextColumn();
            if (GameThemeChrome.Button(L(TextKey.ImportImage), new(-1, height)))
            {
                var generation = editorGeneration;
                imageDialog.OpenFileDialog(T(TextKey.ImportImage), ".png,.jpg,.jpeg", (bool ok, string path) =>
                { if (ok && generation == editorGeneration && draft is not null) pendingImage = (path, generation); });
            }
            if (ImGui.IsItemHovered()) ImGui.SetTooltip(T(TextKey.ImageImportHint));
            ImGui.TableNextColumn();
            if (GameThemeChrome.Button(L(TextKey.UseName), new(-1, height)))
            { draft!.IconId = 0; draft.CustomIconFile = null; legacyPicture = false; imageFailed = false; }
            ImGui.EndTable();
        }
        if (imageFailed) ImGui.TextWrapped(T(TextKey.ImageImportFailed));
        DrawGameIcons();
    }

    private void DrawGameIcons()
    {
        var category = library.Category;
        var items = library.LoadedCategory == category ? library.Items : [];
        var scale = Math.Max(.5f, ImGui.GetFontSize() / 17f);
        if (ImGui.BeginChild("GameIconGrid", new Vector2(0, 0), true, ImGuiWindowFlags.AlwaysVerticalScrollbar))
        {
            // Compute from the child's actual usable width, including its scrollbar.
            // Each row fills that width; resize leftover is shared by every cell.
            var target = 44f * scale;
            var gap = 6f * scale;
            var width = Math.Max(1, ImGui.GetContentRegionAvail().X);
            var columns = Math.Max(1, (int)((width + gap) / (target + gap)));
            var size = Math.Max(1, (width - gap * (columns - 1)) / columns);
            var rows = (items.Length + columns - 1) / columns;
            var pitch = size + gap;
            var reset = resetIconScroll;
            if (reset) { ImGui.SetScrollY(0); resetIconScroll = false; }
            var origin = ImGui.GetCursorPos();
            var scroll = reset ? 0 : ImGui.GetScrollY();
            var first = Math.Max(0, (int)((scroll - origin.Y) / pitch) - 1);
            var last = Math.Min(rows, first + (int)Math.Ceiling(ImGui.GetWindowHeight() / pitch) + 3);
            var visible = new List<uint>();
            for (var row = first; row < last; row++)
            for (var col = 0; col < columns; col++)
            {
                var index = row * columns + col;
                if (index >= items.Length) break;
                var id = items[index];
                visible.Add(id);
                ImGui.SetCursorPos(origin + new Vector2(col * pitch, row * pitch));
                ImGui.PushID(id.ToString());
                var start = ImGui.GetCursorScreenPos();
                if (GameThemeChrome.Button("###ChooseIcon", new(size)))
                { draft!.IconId = id; draft.CustomIconFile = null; legacyPicture = false; imageFailed = false; }
                if (icons.TryGetValue(id, out var texture) && texture?.GetWrapOrDefault() is { } wrap)
                    ImGui.GetWindowDrawList().AddImage(wrap.Handle, start + new Vector2(3 * scale), start + new Vector2(size - 3 * scale));
                if (draft!.CustomIconFile is null && draft.IconId == id)
                    ImGui.GetWindowDrawList().AddRect(start, start + new Vector2(size), ImGui.GetColorU32(ImGuiCol.CheckMark), 3, ImDrawFlags.None, 2);
                ImGui.PopID();
            }
            viewportIcons = visible.ToArray();
            ImGui.SetCursorPos(origin + new Vector2(0, rows * pitch));
            if (library.LoadedCategory != category || library.Loading) ImGui.TextUnformatted(T(TextKey.Searching));
            else if (!library.More) ImGui.TextUnformatted(T(TextKey.IconListEnd));
            else ImGui.Dummy(new(1, ImGui.GetTextLineHeight()));
            if (!reset && library.LoadedCategory == category && ImGui.GetScrollMaxY() - ImGui.GetScrollY() <= pitch * 2)
                library.RequestMore();
        }
        else viewportIcons = [];
        ImGui.EndChild();
    }

    private void DrawExecutionTab()
    {
        var mode = (int)draft!.InputKind;
        if (GameThemeChrome.Combo(L(TextKey.ExecutionFormat), ref mode,
                new[] { TextKey.SingleInput, TextKey.ScriptInput, TextKey.SavedMacroInput }.Select(T).ToArray(), 3))
        { draft.InputKind = (CommandInputKind)mode; draft.Action = ShortcutAction.Command; TestVersion++; }
        ImGui.Separator();
        ImGui.BeginDisabled(!ValidDraft || !macros.Ready || macros.Running);
        if (GameThemeChrome.Button(L(TextKey.TestAction)) && EditorInput is { } request) test(request, TestVersion);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled)) ImGui.SetTooltip(T(TextKey.TestActionHint));
        if (macros.Running)
        { ImGui.SameLine(); if (GameThemeChrome.Button(L(TextKey.StopMacro))) stop(); }
        var input = draft!.Action == ShortcutAction.Command ? draft.Input : "";
        if (draft.InputKind == CommandInputKind.SavedMacro)
        {
            var shared = draft.MacroShared;
            if (ImGui.Checkbox(L(TextKey.SharedMacro), ref shared)) { draft.MacroShared = shared; draft.Action = ShortcutAction.Command; TestVersion++; }
            var slot = draft.MacroSlot + 1;
            if (ImGui.InputInt(L(TextKey.MacroNumber), ref slot)) { draft.MacroSlot = Math.Clamp(slot, 1, 100) - 1; draft.Action = ShortcutAction.Command; TestVersion++; }
            if (macros.PreviewInput == EditorInput && macros.Preview is { Script: { } script } check)
            {
                ImGui.TextUnformatted(check.Name ?? "");
                var previewHeight = Math.Clamp(ImGui.GetContentRegionAvail().Y - ImGui.GetTextLineHeightWithSpacing() * 3,
                    ImGui.GetTextLineHeightWithSpacing() * 3, ImGui.GetTextLineHeightWithSpacing() * 7);
                if (ImGui.BeginChild("SavedMacroPreview", new Vector2(0, previewHeight), true)) ImGui.TextUnformatted(script);
                ImGui.EndChild();
            }
            else ImGui.TextWrapped(T(TextKey.SavedMacroUnavailable));
        }
        else
        {
            ImGui.SetNextItemWidth(-1);
            var scriptHeight = Math.Clamp(ImGui.GetContentRegionAvail().Y - ImGui.GetTextLineHeightWithSpacing() * 3,
                ImGui.GetTextLineHeightWithSpacing() * 3, ImGui.GetTextLineHeightWithSpacing() * 8);
            var edited = draft.InputKind == CommandInputKind.Script ?
                ImGui.InputTextMultiline("###MacroScript", ref input, 4096, new(-1, scriptHeight)) :
                ImGui.InputTextWithHint("###ExecutionCommand", T(TextKey.CommandPlaceholder), ref input, 256);
            if (edited) { draft.Action = ShortcutAction.Command; draft.Input = input; game.PreviewInput = input; TestVersion++; }
        }
        ImGui.TextWrapped(T(TextKey.MacroHelp));
        if (draft.Action != ShortcutAction.Command) ImGui.TextWrapped(T(TextKey.ReplaceLegacyAction));
        else if (macros.PreviewInput == EditorInput && macros.Preview is { Plan: null } invalid)
            ImGui.TextWrapped(invalid.ErrorLine > 0 ? UiText.Get(TextKey.MacroLineBlocked, invalid.ErrorLine) : T(TextKey.CommandBlocked));
    }

    private void DrawEditorPicture(float size)
    {
        var wrap = draft?.CustomIconFile is { } file ?
            (library.CustomTextures.TryGetValue(file, out var custom) ? custom?.GetWrapOrDefault() : null) :
            draft?.IconId is { } id && icons.TryGetValue(id, out var texture) ? texture?.GetWrapOrDefault() : null;
        if (wrap is not null)
        {
            var start = ImGui.GetCursorScreenPos();
            ImGui.Dummy(new(size));
            var imageSize = new Vector2(wrap.Width, wrap.Height) * (size / Math.Max(1, Math.Max(wrap.Width, wrap.Height)));
            var imageStart = start + (new Vector2(size) - imageSize) / 2;
            ImGui.GetWindowDrawList().AddImage(wrap.Handle, imageStart, imageStart + imageSize);
        }
        else GameThemeChrome.Button(T(TextKey.PictureFallback) + "###Preview", new(size));
    }
}
