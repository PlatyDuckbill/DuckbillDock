using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.Command;
using Dalamud.Interface;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using DuckbillDock.Core;
using DuckbillDock.Plugin.Localization;
using Lumina.Excel.Sheets;

namespace DuckbillDock.Plugin.Execution;

// All game reads and execution happen on Framework, never in Draw.
internal sealed class ActionExecutor(
    IDalamudPluginInterface pluginInterface, IClientState client, IPlayerState player,
    IObjectTable objects, ICondition conditions, IGameGui gameGui, IDataManager data,
    GameActions game, ICommandManager commands, System.Action openSettings)
{
    public MapLocation? CurrentLocation { get; private set; }
    public bool Ready { get; private set; }
    public (bool LoggedIn, ulong Character, uint Territory, uint Map, bool Transition) Identity { get; private set; }

    public void Clear()
    {
        Ready = false;
        CurrentLocation = null;
    }

    public void Update()
    {
        Clear();
        var transition = conditions[ConditionFlag.BetweenAreas] || conditions[ConditionFlag.BetweenAreas51] ||
            conditions[ConditionFlag.WatchingCutscene] || conditions[ConditionFlag.WatchingCutscene78] ||
            conditions[ConditionFlag.OccupiedInCutSceneEvent];
        Identity = (client.IsLoggedIn, player.IsLoaded ? player.ContentId : 0,
            client.TerritoryType, client.MapId, transition);
        Ready = Identity.LoggedIn && Identity.Character != 0 && Identity.Territory != 0 && !transition;
        if (!Ready || objects.LocalPlayer is not { } local || Identity.Map == 0) return;
        var position = local.Position;
        var location = new MapLocation(Identity.Territory, Identity.Map, position.X, position.Y, position.Z);
        if (ValidLocation(location)) CurrentLocation = location;
    }

    public TextKey? Unavailable(ShortcutDefinition shortcut)
    {
        if (!shortcut.Enabled || shortcut.Action == ShortcutAction.None) return TextKey.ActionDisabled;
        if (!Enum.IsDefined(shortcut.Action)) return TextKey.ActionUnsupported;
        if (!Ready) return TextKey.SessionUnknown;
        if (shortcut.Action == ShortcutAction.Game) return game.Unavailable(shortcut.Game);
        if (shortcut.Action == ShortcutAction.Command)
        {
            var resolved = game.ResolveCommand(shortcut.Input);
            if (resolved.Entry is { } entry) return game.Unavailable(entry.Binding);
            if (resolved.Local == ShortcutAction.None &&
                !PluginCommands.TryResolve(commands, shortcut.Input, out _, out _, out _)) return TextKey.CommandBlocked;
            if (resolved.Local == ShortcutAction.PluginInstaller && PluginInstallerToggle() is null) return TextKey.ActionUnsupported;
            if (resolved.Local == ShortcutAction.CurrentMap && CurrentLocation is null) return TextKey.LocationUnknown;
        }
        if (shortcut.Action == ShortcutAction.CurrentMap && CurrentLocation is null) return TextKey.LocationUnknown;
        if (shortcut.Action == ShortcutAction.SavedMap && !ValidLocation(shortcut.Location)) return TextKey.LocationUnknown;
        return null;
    }

    private bool ValidLocation(MapLocation? location)
    {
        if (location is null || location.TerritoryId == 0 || location.MapId == 0 ||
            !float.IsFinite(location.X) || !float.IsFinite(location.Y) || !float.IsFinite(location.Z)) return false;
        // Targeted row lookup only. Failure is Unknown, never a guessed valid target.
        return data.GetExcelSheet<Map>().TryGetRow(location.MapId, out var map) &&
            map.TerritoryType.RowId == location.TerritoryId &&
            data.GetExcelSheet<TerritoryType>().TryGetRow(location.TerritoryId, out _);
    }

    public bool Execute(ShortcutDefinition shortcut)
    {
        if (Unavailable(shortcut) is not null) return false;
        switch (shortcut.Action)
        {
            case ShortcutAction.DockSettings:
                openSettings();
                return true;
            case ShortcutAction.DalamudSettings:
                return pluginInterface.OpenDalamudSettingsTo(SettingsOpenKind.General);
            case ShortcutAction.PluginInstaller:
                return pluginInterface.OpenPluginInstallerTo(PluginInstallerOpenKind.InstalledPlugins);
            case ShortcutAction.CurrentMap:
                return OpenMap(CurrentLocation);
            case ShortcutAction.SavedMap:
                return OpenMap(shortcut.Location);
            case ShortcutAction.Game:
                return shortcut.Game is { } binding && game.Execute(binding);
            case ShortcutAction.Command:
                var resolved = game.ResolveCommand(shortcut.Input);
                if (resolved.Entry is null && resolved.Local == ShortcutAction.None &&
                    PluginCommands.TryResolve(commands, shortcut.Input, out var command, out var arguments, out var handler))
                {
                    try { handler!(command, arguments); return true; }
                    catch { return false; }
                }
                if (resolved.Local == ShortcutAction.PluginInstaller)
                {
                    var toggle = PluginInstallerToggle();
                    if (toggle is null) return false;
                    toggle("/xlplugins", string.Empty);
                    return true;
                }
                return resolved.Entry is { } entry ? game.Execute(entry.Binding) : resolved.Local != ShortcutAction.None &&
                    Execute(new() { Enabled = true, Action = resolved.Local });
            default:
                return false;
        }
    }

    private IReadOnlyCommandInfo.HandlerDelegate? PluginInstallerToggle()
    {
        // A closed, argument-free local UI command. Never dispatch user text or
        // invoke an overriding plugin's handler. Check the live registration on
        // each attempt so external opens/closes stay in sync with the host.
        if (!commands.Commands.TryGetValue("/xlplugins", out var info)) return null;
        var handler = info.Handler;
        var host = typeof(IDalamudPluginInterface).Assembly;
        var calls = handler.GetInvocationList();
        if (calls.Length != 1 || calls[0].Method.Module.Assembly != host ||
            calls[0].Target is { } target && target.GetType().Assembly != host) return null;
        return handler;
    }

    public GameEntry? Entry(ShortcutDefinition shortcut) => shortcut.Action switch
    {
        ShortcutAction.Game when shortcut.Game is { } binding => game.Find(binding),
        ShortcutAction.Command => game.ResolveCommand(shortcut.Input).Entry,
        _ => null,
    };

    private bool OpenMap(MapLocation? location) => ValidLocation(location) && gameGui.OpenMapWithMapLink(
        location!.TerritoryId, location.MapId, new Vector3(location.X, location.Y, location.Z));
}
