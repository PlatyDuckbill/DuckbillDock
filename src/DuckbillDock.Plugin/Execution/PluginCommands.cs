using Dalamud.Game.Command;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;

namespace DuckbillDock.Plugin.Execution;

// Dispatch only a currently registered plugin handler; never fall back to game chat.
internal static class PluginCommands
{
    public static bool TryResolve(ICommandManager commands, string input,
        out string command, out string arguments, out IReadOnlyCommandInfo.HandlerDelegate? handler)
    {
        command = arguments = "";
        handler = null;
        if (input.Length > 256 || input.Any(char.IsControl)) return false;
        var text = input.Trim();
        if (!text.StartsWith('/')) return false;
        var split = text.IndexOf(' ');
        command = split < 0 ? text : text[..split];
        arguments = split < 0 ? "" : text[(split + 1)..].TrimStart();
        if (!commands.Commands.TryGetValue(command, out var info)) return false;
        var calls = info.Handler.GetInvocationList();
        var host = typeof(IDalamudPluginInterface).Assembly;
        if (calls.Length != 1 || calls[0].Method.Module.Assembly == host) return false;
        handler = info.Handler;
        return true;
    }
}
