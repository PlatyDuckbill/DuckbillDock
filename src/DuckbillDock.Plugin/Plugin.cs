using Dalamud.Game.Text;
using Dalamud.Game.Text.SeStringHandling;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.Command;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using DuckbillDock.Plugin.Execution;
using DuckbillDock.Plugin.Localization;
using DuckbillDock.Plugin.UI;

namespace DuckbillDock.Plugin;

public sealed class Plugin : IDalamudPlugin
{
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly IFramework framework;
    private readonly IClientState client;
    private readonly IGameGui gameGui;
    private readonly ITextureProvider textures;
    private readonly IPluginLog log;
    private readonly IChatGui chat;
    private readonly Queue<TextKey> messages = new();
    private readonly Configuration config;
    private readonly bool readOnly;
    private readonly object gate = new();
    private readonly WindowSystem windows = new("DuckbillDock");
    private readonly Dictionary<string, CommandInfo> registeredCommands = [];
    private readonly Dictionary<Guid, TextKey?> availability = [];
    private readonly Dictionary<uint, ISharedImmediateTexture?> icons = [];
    private readonly Dictionary<Guid, GameEntry?> entries = [];
    private readonly DockRenderer renderer = new();
    private readonly SettingsWindow settings;
    private readonly ChangelogWindow changelog;
    private bool changelogDirty;
    private readonly ActionExecutor executor;
    private readonly GameActions game;
    private readonly IconLibrary iconLibrary;
    private readonly MacroEngine macros;
    private Guid runDock, runButton;
    private long runSession, runRevision;
    private sealed record PendingClick(Guid Dock, Guid Button, long Session, long Revision, long Created);
    private PendingClick? pending;
    private sealed record PendingTest(MacroInput Input, long Version, long Session, long Revision, long Created);
    private PendingTest? pendingTest;
    private bool runIsTest, runAnnounced;
    private MacroInput? runTestInput;
    private long runTestVersion;
    private long session, revision;
    private long saveAt = long.MaxValue;
    private long lastDrawTick;
    private bool initialized, uiMouseDown;
    private bool disposed, saveRequested, updateFailed, uiHidden, clickArmed;

    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commands, IFramework framework,
        IClientState client, IPlayerState player, IObjectTable objects, ICondition conditions,
        IGameGui gameGui, IDataManager data, ITextureProvider textures, ITargetManager targets, IChatGui chat, IPluginLog log)
    {
        this.pluginInterface = pluginInterface;
        this.commands = commands;
        this.framework = framework;
        this.client = client;
        this.gameGui = gameGui;
        this.textures = textures;
        this.log = log;
        this.chat = chat;
        config = pluginInterface.GetPluginConfig() as Configuration ?? new();
        var migrated = config.MigrateKnownVersion();
        readOnly = config.Version != Configuration.CurrentVersion || !config.HasSupportedGrid();
        game = new(data, targets, objects);
        macros = new(game, gameGui, commands);
        iconLibrary = new(textures, Path.Combine(pluginInterface.GetPluginConfigDirectory(), "icons"));
        executor = new(pluginInterface, client, player, objects, conditions, gameGui, data, game, commands, () => settings!.OpenManager());
        settings = new(config, () => saveRequested = true, OnEdited, icons, game, macros, iconLibrary, Report, QueueTest, StopRun, readOnly) { Dirty = migrated };
        changelog = new(config, () =>
        {
            if (readOnly) return;
            config.LastSeenChangelogVersion = ChangelogWindow.LatestVersion;
            changelogDirty = saveRequested = true;
        });
        settings.ShowChangelog = changelog.Open;
        settings.HasUnreadChangelog = () => changelog.HasUnread;
        try
        {
            windows.AddWindow(settings);
            windows.AddWindow(changelog);
            foreach (var command in new[] { "/dbdock", "/duckbilldock" })
            {
                var info = new CommandInfo(OnCommand) { HelpMessage = "DuckbillDock settings / 덕빌 독 설정; /dbdock changelog: 업데이트 내역; /dbdock stop: stop macro" };
                if (!commands.AddHandler(command, info))
                    throw new InvalidOperationException($"Command already registered: {command}");
                registeredCommands.Add(command, info);
            }
            pluginInterface.UiBuilder.Draw += Draw;
            pluginInterface.UiBuilder.OpenMainUi += OpenSettings;
            pluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
            framework.Update += Update;
            client.Login += OnLogin;
            client.Logout += OnLogout;
            client.TerritoryChanged += OnTerritoryChanged;
            client.MapIdChanged += OnTerritoryChanged;
            client.InstanceChanged += OnTerritoryChanged;
            if (readOnly) log.Warning("Unsupported configuration schema {Version}; settings are read-only", config.Version);
            initialized = true;
        }
        catch { Dispose(); throw; }
    }

    private void OnEdited()
    {
        if (macros.Running) Report(TextKey.MacroStopped);
        macros.Cancel(); pendingTest = null;
        revision++;
        saveAt = Environment.TickCount64 + 500;
        clickArmed = false;
        pending = null;
        availability.Clear();
        entries.Clear();
        renderer.Reset();
    }

    private void ResetSession()
    {
        macros.Clear(); pendingTest = null; messages.Clear();
        session++;
        clickArmed = false;
        pending = null;
        renderer.Reset();
        availability.Clear();
        executor.Clear();
        game.Clear(); entries.Clear();
        settings.ClearPreview();
    }
    private void OnLogin() { lock (gate) { if (!disposed) ResetSession(); } }
    private void OnLogout(int type, int code) => OnLogin();
    private void OnTerritoryChanged(uint territory) => OnLogin();

    private void Update(IFramework unused)
    {
        lock (gate)
        {
            if (disposed || readOnly) return;
            try
            {
                var before = executor.Identity;
                executor.Update();
                var hidden = gameGui.GameUiHidden;
                if (before != executor.Identity || hidden != uiHidden)
                {
                    ResetSession();
                    executor.Update();
                }
                uiHidden = hidden;
                if (hidden) { pending = null; renderer.Reset(); clickArmed = false; }
                game.Update(executor.Ready && !hidden, settings.IsOpen || config.Docks.Any(d => !d.Locked));
                settings.UpdateEditor();
                macros.Ready = executor.Ready && !hidden;
                macros.UpdatePreview(settings.EditorInput);
                iconLibrary.Update();
                iconLibrary.UpdateCustom(config.Docks.SelectMany(d => d.Shortcuts).Select(b => b.CustomIconFile)
                    .Append(settings.EditorCustomImage));
                availability.Clear();
                entries.Clear();
                var neededIcons = new HashSet<uint>();
                foreach (var dock in config.Docks)
                foreach (var shortcut in dock.Shortcuts)
                {
                    availability[shortcut.Id] = ButtonUnavailable(shortcut);
                    var entry = executor.Entry(shortcut);
                    entries[shortcut.Id] = entry;
                    if (entry is not null) neededIcons.Add(entry.Icon);
                    if (shortcut.IconId is > 0 and <= 999999) neededIcons.Add(shortcut.IconId.Value);
                }
                if (game.PreviewEntry is { } previewEntry) neededIcons.Add(previewEntry.Icon);
                foreach (var icon in settings.EditorIcons()) neededIcons.Add(icon);
                foreach (var id in icons.Keys.Where(id => !neededIcons.Contains(id)).ToArray()) icons.Remove(id);
                foreach (var id in neededIcons)
                {
                    if (icons.ContainsKey(id)) continue;
                    try { icons[id] = textures.GetFromGameIcon(new GameIconLookup(id)); }
                    catch (Exception exception)
                    {
                        // An unavailable decoration must not break other shortcuts.
                        icons[id] = null;
                        log.Warning(exception, "Could not request icon {IconId}; using the button name", id);
                    }
                }
                var request = pending;
                pending = null;
                if (request is not null && request.Session == session && request.Revision == revision &&
                    Environment.TickCount64 - request.Created <= 350 && !hidden && executor.Ready)
                {
                    var dock = config.Docks.FirstOrDefault(d => d.Id == request.Dock && d.Enabled && d.Locked && Enum.IsDefined(d.Visibility));
                    var button = dock?.Shortcuts.FirstOrDefault(b => b.Id == request.Button);
                    if (button is not null)
                    {
                        var reason = ButtonUnavailable(button);
                        if (reason is not null) Report(reason.Value);
                        else
                        {
                            var check = macros.Check(MacroInput.From(button), fresh: true);
                            if (check.Plan is null || !macros.Start(check.Plan)) Report(TextKey.ExecutionFailed);
                            else
                            {
                                runDock = dock!.Id; runButton = button.Id; runSession = session; runRevision = revision;
                                runIsTest = false; runTestInput = null;
                                runAnnounced = check.Plan.Steps.Count > 1 || check.Plan.Steps.Any(s => s.WaitMs > 0);
                                if (runAnnounced) Report(TextKey.MacroRunning);
                            }
                        }
                    }
                }
                var trial = pendingTest;
                pendingTest = null;
                if (trial is not null && trial.Session == session && trial.Revision == revision &&
                    trial.Version == settings.TestVersion && trial.Input == settings.EditorInput &&
                    Environment.TickCount64 - trial.Created <= 350 && !hidden && executor.Ready)
                {
                    var check = macros.Check(trial.Input, fresh: true);
                    if (check.Plan is null) Report(TextKey.CommandBlocked);
                    else if (!macros.Start(check.Plan)) Report(TextKey.MacroBusy);
                    else
                    {
                        runIsTest = true; runTestInput = trial.Input; runTestVersion = trial.Version;
                        runSession = session; runRevision = revision; runAnnounced = true;
                        Report(TextKey.TestStarted);
                    }
                }
                var activeDock = config.Docks.FirstOrDefault(d => d.Id == runDock && d.Enabled && d.Locked);
                var activeButton = activeDock?.Shortcuts.FirstOrDefault(b => b.Id == runButton && b.Enabled);
                var sourceValid = runIsTest ? settings.TestVersion == runTestVersion && settings.EditorInput == runTestInput : activeButton is not null;
                var allowed = !hidden && executor.Ready && runSession == session && runRevision == revision && sourceValid;
                if (macros.Running && !allowed) StopRun();
                TextKey? failedStep = null;
                var completed = macros.Tick(allowed, command =>
                {
                    var action = new Core.ShortcutDefinition { Enabled = true, Action = Core.ShortcutAction.Command, Input = command };
                    failedStep = executor.Unavailable(action);
                    return failedStep is null && executor.Execute(action);
                });
                if (completed is { } success)
                {
                    if (!success) Report(failedStep ?? TextKey.ExecutionFailed);
                    else if (runIsTest) Report(TextKey.TestSucceeded);
                    else if (runAnnounced) Report(TextKey.ExecutionSucceeded);
                }
                updateFailed = false;
            }
            catch (Exception exception)
            {
                ResetSession();
                if (!updateFailed)
                {
                    log.Error(exception, "DuckbillDock update/action unavailable; no retry of queued clicks");
                    Report(TextKey.ExecutionFailed);
                }
                updateFailed = true;
            }
            if (saveRequested || settings.Dirty && !uiMouseDown && Environment.TickCount64 >= saveAt)
            {
                saveRequested = false;
                saveAt = long.MaxValue;
                try { pluginInterface.SavePluginConfig(config); settings.SavedSuccessfully(); changelogDirty = false; }
                catch (Exception exception)
                { settings.SaveFailed = true; settings.Notify(TextKey.SaveFailed); log.Error(exception, "Could not save DuckbillDock settings"); }
            }
            FlushMessages();
        }
    }

    private void Report(TextKey key)
    {
        if (messages.Count >= 64) messages.Dequeue();
        messages.Enqueue(key);
    }
    private void FlushMessages()
    {
        UiText.English = config.UiLanguage == "en";
        while (messages.TryDequeue(out var key))
        {
            try { chat.Print(new XivChatEntry { Type = XivChatType.SystemMessage,
                Message = new SeStringBuilder().AddText("[DuckbillDock] " + UiText.Get(key)).Build() }); }
            catch (Exception exception) { log.Warning(exception, "Could not print local DuckbillDock message"); }
        }
    }
    private void QueueTest(MacroInput input, long version)
    {
        if (macros.Running || pendingTest is not null) { Report(TextKey.MacroBusy); return; }
        pendingTest = new(input, version, session, revision, Environment.TickCount64);
    }
    private void StopRun()
    {
        var active = macros.Running || pendingTest is not null;
        macros.Cancel(); pendingTest = null;
        if (active) Report(TextKey.MacroStopped);
    }
    private TextKey? ButtonUnavailable(Core.ShortcutDefinition button)
    {
        // Preserve legacy data, but this editor/release only opts into commands
        // and validated macros. Old direct-action buttons must be converted.
        if (button.Action != Core.ShortcutAction.Command) return TextKey.ActionUnsupported;
        if (!button.Enabled) return TextKey.ActionDisabled;
        if (!executor.Ready) return TextKey.SessionUnknown;
        if (macros.Running) return TextKey.MacroBusy;
        var check = macros.Check(MacroInput.From(button));
        if (check.Plan is null) return TextKey.CommandBlocked;
        var first = check.Plan.Steps.FirstOrDefault()?.Command;
        return first is null ? null : executor.Unavailable(new() { Enabled = true, Action = Core.ShortcutAction.Command, Input = first });
    }

    private void Draw()
    {
        lock (gate)
        {
            if (disposed) return;
            var drawTick = Environment.TickCount64;
            if (drawTick - lastDrawTick > 500)
            { pending = null; pendingTest = null; macros.Cancel(); game.Clear(); renderer.Reset(); clickArmed = false; }
            lastDrawTick = drawTick;
            UiText.English = config.UiLanguage == "en";
            using var theme = new ThemeScope(ThemeScope.IsLight(config.Theme));
            windows.Draw();
            settings.DrawImageDialog();
            uiMouseDown = ImGui.IsMouseDown(ImGuiMouseButton.Left);
            if (!readOnly && !uiHidden)
                renderer.Draw(config, settings, executor.Ready && !updateFailed, clickArmed, availability, icons, entries, iconLibrary.CustomTextures, (dock, button) =>
                {
                    if (pending is null && config.Docks.Any(d => d.Id == dock && d.Locked))
                        pending = new(dock, button, session, revision, Environment.TickCount64);
                });
            // Require one released frame after a reset/close before accepting a new
            // press. A mouse press that started in the previous session cannot fire.
            if (uiHidden) clickArmed = false;
            else if (!ImGui.IsMouseDown(ImGuiMouseButton.Left)) clickArmed = true;
        }
    }

    private void OnCommand(string command, string arguments)
    {
        if (arguments.Trim().Equals("changelog", StringComparison.OrdinalIgnoreCase))
            _ = framework.Run(() => { lock (gate) { if (!disposed) changelog.Open(); } });
        else if (arguments.Trim().Equals("stop", StringComparison.OrdinalIgnoreCase))
            _ = framework.Run(() => { lock (gate) { if (!disposed) StopRun(); } });
        else OpenSettings();
    }
    private void OpenSettings() => _ = framework.Run(() =>
    {
        lock (gate)
        {
            if (disposed) return;
            pending = null;
            clickArmed = false;
            settings.OpenManager();
        }
    });

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            if (initialized && !readOnly && (settings.Dirty && revision > 0 || changelogDirty))
            {
                try { pluginInterface.SavePluginConfig(config); }
                catch (Exception exception) { log.Error(exception, "Could not save pending DuckbillDock changes on unload"); }
            }
            disposed = true;
            pluginInterface.UiBuilder.Draw -= Draw;
            pluginInterface.UiBuilder.OpenMainUi -= OpenSettings;
            pluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
            framework.Update -= Update;
            client.Login -= OnLogin;
            client.Logout -= OnLogout;
            client.TerritoryChanged -= OnTerritoryChanged;
            client.MapIdChanged -= OnTerritoryChanged;
            client.InstanceChanged -= OnTerritoryChanged;
            foreach (var (command, info) in registeredCommands)
                if (commands.Commands.TryGetValue(command, out var current) && ReferenceEquals(current, info))
                    commands.RemoveHandler(command);
            registeredCommands.Clear();
            ResetSession(); icons.Clear(); saveRequested = false;
            settings.IsOpen = false;
            windows.RemoveAllWindows();
        }
    }
}
