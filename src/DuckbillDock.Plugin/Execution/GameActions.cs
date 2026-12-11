using DuckbillDock.Core;
using DuckbillDock.Plugin.Localization;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel.Sheets;

namespace DuckbillDock.Plugin.Execution;

internal sealed record GameEntry(GameBinding Binding, string Name, uint Icon);

// KR 2026.11.25.0000.0000 disk-image audit: docs/KR-NATIVE.md.
// Runtime still requires each host-resolved address; no signatures/RVAs here.
internal static class KrGameContract
{
    public static bool ActionsVerified => true;
}

// Framework-only adapter. Uses the installed host's generated bindings, never
// scans a signature, embeds an address/field offset, or forwards text to chat.
internal sealed unsafe class GameActions(IDataManager data, ITargetManager targets, IObjectTable objects)
{
    private readonly Dictionary<GameBindingKind, List<GameEntry>> catalog = [];
    private readonly Dictionary<(GameBindingKind, uint), GameEntry> index = [];
    private readonly Dictionary<(GameBindingKind, string), GameEntry?> names = [];
    private readonly Dictionary<string, (GameEntry? Entry, ShortcutAction Local)> commands = [];
    public bool Available { get; private set; }
    public string PreviewInput { get; set; } = "";
    public string PreviewSource { get; private set; } = "";
    public GameEntry? PreviewEntry { get; private set; }
    public ShortcutAction PreviewLocal { get; private set; }
    public void Clear()
    {
        Available = false; PreviewEntry = null; PreviewLocal = ShortcutAction.None; PreviewSource = "";
    }

    public void Update(bool ready, bool editMode)
    {
        Available = ready && KrGameContract.ActionsVerified && ActionManager.Addresses.Instance.Value != 0 &&
            ActionManager.Addresses.UseAction.Value != 0 && ActionManager.Addresses.GetActionStatus.Value != 0;
        if (editMode)
        {
            var preview = ResolveCommand(PreviewInput);
            PreviewEntry = preview.Entry; PreviewLocal = preview.Local; PreviewSource = PreviewInput;
        }
        if (!ready) { Clear(); return; }



    }

    public GameEntry? Find(GameBinding binding)
    {
        if (binding.Kind is not (GameBindingKind.Action or GameBindingKind.Item or GameBindingKind.GeneralAction or GameBindingKind.Mount) || binding.Id == 0) return null;
        var baseId = binding.Kind == GameBindingKind.Item && binding.Id is >= 1000000 and < 2000000 ? binding.Id - 1000000 : binding.Id;
        if (binding.Kind == GameBindingKind.Item && baseId >= 1000000) return null;
        // Numeric inputs need one row, not an inventory-sized scan.
        // A name index is built only when the user actually enters a name.
        if (!index.TryGetValue((binding.Kind, baseId), out var entry))
        {
            entry = ReadEntry(binding.Kind, baseId);
            if (entry is not null) index[(binding.Kind, baseId)] = entry;
        }
        return entry is null ? null : entry with { Binding = binding };
    }

    private GameEntry? ReadEntry(GameBindingKind kind, uint id)
    {
        string name; uint icon;
        switch (kind)
        {
            case GameBindingKind.Action when data.GetExcelSheet<Lumina.Excel.Sheets.Action>().TryGetRow(id, out var action) && action.IsPlayerAction:
                name = action.Name.ToString(); icon = action.Icon; break;
            case GameBindingKind.Item when data.GetExcelSheet<Item>().TryGetRow(id, out var item) && item.ItemAction.RowId != 0:
                name = item.Name.ToString(); icon = item.Icon; break;
            case GameBindingKind.GeneralAction when data.GetExcelSheet<GeneralAction>().TryGetRow(id, out var general) && general.Icon > 0:
                name = general.Name.ToString(); icon = (uint)general.Icon; break;
            case GameBindingKind.Mount when data.GetExcelSheet<Mount>().TryGetRow(id, out var mount) && mount.Icon > 0:
                name = mount.Singular.ToString(); icon = (uint)mount.Icon; break;
            default: return null;
        }
        return icon != 0 && !string.IsNullOrWhiteSpace(name) ? new(new(kind, id), name, icon) : null;
    }

    private List<GameEntry> Catalog(GameBindingKind kind)
    {
        if (catalog.TryGetValue(kind, out var saved)) return saved;
        var list = new List<GameEntry>();
        void Add(uint id, string name, uint icon)
        { if (id != 0 && icon != 0 && !string.IsNullOrWhiteSpace(name)) list.Add(new(new(kind, id), name, icon)); }
        switch (kind)
        {
            case GameBindingKind.Action:
                foreach (var r in data.GetExcelSheet<Lumina.Excel.Sheets.Action>()) if (r.IsPlayerAction) Add(r.RowId, r.Name.ToString(), r.Icon);
                break;
            case GameBindingKind.Item:
                foreach (var r in data.GetExcelSheet<Item>()) if (r.ItemAction.RowId != 0) Add(r.RowId, r.Name.ToString(), r.Icon);
                break;
            case GameBindingKind.GeneralAction:
                foreach (var r in data.GetExcelSheet<GeneralAction>()) if (r.Icon > 0) Add(r.RowId, r.Name.ToString(), (uint)r.Icon);
                break;
            case GameBindingKind.Mount:
                foreach (var r in data.GetExcelSheet<Mount>()) if (r.Icon > 0) Add(r.RowId, r.Singular.ToString(), (uint)r.Icon);
                break;
        }
        catalog[kind] = list;
        foreach (var entry in list)
        {
            index[(kind, entry.Binding.Id)] = entry;
            var key = (kind, entry.Name);
            // Duplicate names are ambiguous. Require an explicit numeric command
            // rather than selecting an arbitrary row.
            names[key] = names.ContainsKey(key) ? null : entry;
        }
        return list;
    }

    public (GameEntry? Entry, ShortcutAction Local) ResolveCommand(string? input)
    {
        input ??= "";
        if (commands.TryGetValue(input, out var cached)) return cached;
        var result = ParseCommand(input);
        if (commands.Count > 512) commands.Clear();
        commands[input] = result;
        return result;
    }
    private (GameEntry? Entry, ShortcutAction Local) ParseCommand(string input)
    {
        if (input.Length > 256 || input.Any(char.IsControl)) return (null, ShortcutAction.None);
        var text = input.Trim();
        var local = text.ToLowerInvariant() switch
        {
            "/dbdock" or "/duckbilldock" => ShortcutAction.DockSettings,
            "/xlsettings" => ShortcutAction.DalamudSettings,
            "/xlplugins" => ShortcutAction.PluginInstaller,
            "/map" or "/지도" => ShortcutAction.CurrentMap,
            _ => ShortcutAction.None,
        };
        if (local != ShortcutAction.None) return (null, local);
        var split = text.IndexOf(' ');
        if (split < 0) return (null, ShortcutAction.None);
        var kind = text[..split].ToLowerInvariant() switch
        {
            "/ac" or "/action" => (GameBindingKind?)GameBindingKind.Action,
            "/item" or "/아이템" => GameBindingKind.Item,
            "/generalaction" => GameBindingKind.GeneralAction,
            _ => null,
        };
        if (kind is null) return (null, ShortcutAction.None);
        var name = text[(split + 1)..].Trim();
        var self = name.EndsWith(" <me>", StringComparison.Ordinal);
        if (self || name.EndsWith(" <t>", StringComparison.Ordinal)) name = name[..name.LastIndexOf(' ')].TrimEnd();
        if (name.Length >= 2 && name[0] == '"' && name[^1] == '"') name = name[1..^1];
        if (name.IndexOfAny(['"', '<', '>']) >= 0) return (null, ShortcutAction.None);
        GameEntry? entry;
        if (uint.TryParse(name, out var id)) entry = Find(new(kind.Value, id, self));
        else { _ = Catalog(kind.Value); entry = names.GetValueOrDefault((kind.Value, name)); }
        return (entry is null ? null : entry with { Binding = entry.Binding with { TargetSelf = self } }, ShortcutAction.None);
    }

    private static ActionType Type(GameBindingKind kind) => kind switch
    {
        GameBindingKind.Action => ActionType.Action,
        GameBindingKind.Item => ActionType.Item,
        GameBindingKind.GeneralAction => ActionType.GeneralAction,
        GameBindingKind.Mount => ActionType.Mount,
        _ => ActionType.None,
    };
    private ulong Target(GameBinding binding) => binding.TargetSelf
        ? objects.LocalPlayer?.GameObjectId ?? 0xE0000000UL : targets.Target?.GameObjectId ?? 0xE0000000UL;
    public TextKey? Unavailable(GameBinding? binding)
    {
        if (binding is null || Find(binding) is null) return TextKey.GameUnknown;
        if (!Available) return TextKey.NativeUnavailable;
        var target = binding.TargetSelf ? objects.LocalPlayer : targets.Target;
        if (binding.TargetSelf && target is null || target is not null && target.GameObjectId == 0)
            return TextKey.SessionUnknown;
        var manager = ActionManager.Instance();
        if (manager == null) return TextKey.NativeUnavailable;
        var id = Adjust(binding);
        if (id == 0) return TextKey.NativeUnavailable;
        return manager->GetActionStatus(Type(binding.Kind), id, Target(binding)) == 0 ? null : TextKey.GameNotReady;
    }
    private static uint Adjust(GameBinding binding) => binding.Kind != GameBindingKind.Action ? binding.Id :
        ActionManager.Addresses.GetAdjustedActionId.Value == 0 ? 0 : ActionManager.Instance()->GetAdjustedActionId(binding.Id);
    public bool Execute(GameBinding binding)
    {
        if (Unavailable(binding) is not null) return false;
        return ActionManager.Instance()->UseAction(Type(binding.Kind), binding.Id, Target(binding),
            binding.Kind == GameBindingKind.Item ? 0xFFFFu : 0);
    }
}
