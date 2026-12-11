using System.Globalization;
using System.Text;
using DuckbillDock.Core;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;
using FFXIVClientStructs.FFXIV.Client.UI.Misc;
using Dalamud.Plugin.Services;

namespace DuckbillDock.Plugin.Execution;

internal sealed record MacroInput(CommandInputKind Kind, string Text, bool Shared, int Slot)
{
    public static MacroInput From(ShortcutDefinition button) => new(button.InputKind, button.Input, button.MacroShared, button.MacroSlot);
}
internal sealed record MacroStep(string? Command, int WaitMs);
internal sealed record MacroPlan(IReadOnlyList<MacroStep> Steps);
internal sealed record MacroCheck(MacroPlan? Plan, int ErrorLine, string? Name = null, string? Script = null);

// This is a closed command interpreter, not a call to the game's macro/chat engine.
internal sealed class MacroEngine(GameActions game, IGameGui gui, ICommandManager commands)
{
    private readonly Dictionary<MacroInput, (long At, MacroCheck Check)> cache = [];
    public bool Ready { get; set; }
    public MacroInput? PreviewInput { get; private set; }
    public MacroCheck? Preview { get; private set; }
    private MacroPlan? running;
    private int next;
    private long due, lastTick;
    public bool Running => running is not null;
    public void Cancel() { running = null; next = 0; due = lastTick = 0; }
    public void Clear() { Cancel(); cache.Clear(); PreviewInput = null; Preview = null; Ready = false; }
    public bool Start(MacroPlan plan)
    {
        if (Running) return false;
        running = plan; next = 0; due = lastTick = Environment.TickCount64; return true;
    }
    public bool? Tick(bool allowed, Func<string, bool> execute)
    {
        if (running is null) return null;
        var now = Environment.TickCount64;
        if (!allowed || now - lastTick > 500) { Cancel(); return false; }
        lastTick = now;
        if (now < due) return null;
        if (next >= running.Steps.Count) { Cancel(); return true; }
        var step = running.Steps[next++];
        if (step.Command is { } command && !execute(command)) { Cancel(); return false; }
        due = now + step.WaitMs;
        if (next >= running.Steps.Count && step.WaitMs == 0) { Cancel(); return true; }
        return null;
    }
    public void UpdatePreview(MacroInput? input)
    { PreviewInput = input; Preview = input is null ? null : Check(input); }

    public MacroCheck Check(MacroInput input, bool fresh = false)
    {
        if (!Enum.IsDefined(input.Kind)) return new(null, 0);
        var now = Environment.TickCount64;
        if (!fresh && cache.TryGetValue(input, out var old) &&
            input.Kind == CommandInputKind.SavedMacro && now - old.At < 250 && old.Check.Script is { } cachedSource)
            return Parse(cachedSource, false) with { Name = old.Check.Name, Script = cachedSource };
        var source = input.Text;
        string? name = null;
        if (input.Kind == CommandInputKind.SavedMacro)
        {
            var saved = Ready ? ReadSaved(input.Shared, input.Slot) : null;
            if (saved is null) return new(null, 0);
            (name, source) = saved.Value;
        }
        var check = Parse(source, input.Kind == CommandInputKind.SingleLine) with { Name = name, Script = source };
        if (cache.Count >= 256) cache.Clear();
        cache[input] = (now, check);
        return check;
    }

    private MacroCheck Parse(string source, bool single)
    {
        if (source.Length > 4096 || source.IndexOf('\0') >= 0) return new(null, 0);
        var lines = source.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n');
        if (lines.Length > (single ? 1 : 15)) return new(null, 0);
        var steps = new List<MacroStep>();
        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0) continue;
            if (line.Length > 256 || line.Any(char.IsControl)) return new(null, i + 1);
            var wait = 0;
            if (!single && line.EndsWith('>'))
            {
                var at = line.LastIndexOf(" <wait.", StringComparison.Ordinal);
                if (at >= 0)
                {
                    if (!Seconds(line[(at + 7)..^1], out wait)) return new(null, i + 1);
                    line = line[..at].TrimEnd();
                }
            }
            if (!single && line.StartsWith("/wait ", StringComparison.OrdinalIgnoreCase))
            {
                if (wait != 0 || !Seconds(line[6..], out wait)) return new(null, i + 1);
                steps.Add(new(null, wait)); continue;
            }
            // Icon metadata has no effect on this button's independent picture.
            if (!single && (line.StartsWith("/micon ", StringComparison.OrdinalIgnoreCase) ||
                            line.StartsWith("/macroicon ", StringComparison.OrdinalIgnoreCase))) continue;
            var resolved = game.ResolveCommand(line);
            if (resolved.Entry is null && resolved.Local == ShortcutAction.None &&
                !PluginCommands.TryResolve(commands, line, out _, out _, out _)) return new(null, i + 1);
            steps.Add(new(line, wait));
        }
        return steps.Count == 0 ? new(null, 0) : new(new(steps.ToArray()), 0);
    }

    private static bool Seconds(string text, out int milliseconds)
    {
        milliseconds = 0;
        if (!int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) || seconds is < 1 or > 60) return false;
        milliseconds = seconds * 1000; return true;
    }

    // KR disk audit in docs/KR-NATIVE.md: UI getter, set/slot bounds, 15 UTF-8 lines.
    // Only copies managed text; never writes or invokes a macro execution function.
    private unsafe (string Name, string Script)? ReadSaved(bool shared, int slot)
    {
        if (slot is < 0 or > 99 || RaptureMacroModule.Addresses.GetMacro.Value == 0) return null;
        var ui = (UIModule*)gui.GetUIModule().Address;
        if (ui == null || *(nint*)ui == 0) return null;
        var module = ui->GetRaptureMacroModule();
        if (module == null) return null;
        var macro = module->GetMacro(shared ? 1u : 0u, (uint)slot);
        if (macro == null) return null;
        var name = Copy(macro->Name);
        if (name is null) return null;
        var lines = new string[15];
        for (var i = 0; i < lines.Length; i++)
        {
            var line = Copy(macro->Lines[i]);
            if (line is null) return null;
            lines[i] = line;
        }
        return (name, string.Join('\n', lines));
    }

    private static unsafe string? Copy(in Utf8String text)
    {
        if (text.BufUsed is < 1 or > 2049 || text.BufSize < text.BufUsed || text.BufSize > 1048576 ||
            text.StringLength is < 0 or > 2048 || (byte*)text.StringPtr == null) return null;
        try { return new UTF8Encoding(false, true).GetString(text.AsSpan()); }
        catch (DecoderFallbackException) { return null; }
    }
}
