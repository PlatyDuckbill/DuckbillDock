using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using DuckbillDock.Plugin.Localization;
using DuckbillDock.Plugin.UI;

namespace DuckbillDock.Plugin;

public sealed class Plugin : IDalamudPlugin
{
    private readonly IDalamudPluginInterface pluginInterface;
    private readonly ICommandManager commands;
    private readonly IFramework framework;
    private readonly IPluginLog log;
    private readonly Configuration config;
    private readonly bool readOnly;
    private readonly WindowSystem windows = new("DuckbillDock");
    private readonly List<string> registeredCommands = [];
    private readonly SettingsWindow settings;
    private bool disposed;

    public Plugin(IDalamudPluginInterface pluginInterface, ICommandManager commands, IFramework framework, IPluginLog log)
    {
        this.pluginInterface = pluginInterface;
        this.commands = commands;
        this.framework = framework;
        this.log = log;
        // Never overwrite or downgrade an unrecognized configuration schema.
        config = pluginInterface.GetPluginConfig() as Configuration ?? new();
        readOnly = config.Version != Configuration.CurrentVersion;
        settings = new(config, ChangeSettings, readOnly);
        try
        {
            windows.AddWindow(settings);
            foreach (var command in new[] { "/dbdock", "/duckbilldock" })
            {
                if (!commands.AddHandler(command, new CommandInfo(OnCommand)
                    { HelpMessage = "DuckbillDock settings / 덕빌 독 설정 (development scaffold)." }))
                    throw new InvalidOperationException($"Command already registered: {command}");
                registeredCommands.Add(command);
            }
            pluginInterface.UiBuilder.Draw += Draw;
            pluginInterface.UiBuilder.OpenMainUi += OpenSettings;
            pluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
            if (readOnly) log.Warning("Unsupported configuration schema {Version}; settings are read-only", config.Version);
        }
        catch { Dispose(); throw; }
    }

    private void Draw()
    {
        if (disposed) return;
        UiText.English = config.UiLanguage == "en";
        using var theme = new ThemeScope(ThemeScope.IsLight(config.Theme));
        windows.Draw();
    }

    private void OnCommand(string command, string arguments) => OpenSettings();

    private void OpenSettings() => _ = framework.Run(() =>
    {
        if (!disposed) settings.IsOpen = true;
    });

    private void ChangeSettings(Action<Configuration> change) => _ = framework.Run(() =>
    {
        if (disposed || readOnly) return;
        change(config);
        try { pluginInterface.SavePluginConfig(config); settings.SaveFailed = false; }
        catch (Exception exception)
        {
            settings.SaveFailed = true;
            log.Error(exception, "Could not save DuckbillDock settings");
        }
    });

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        pluginInterface.UiBuilder.Draw -= Draw;
        pluginInterface.UiBuilder.OpenMainUi -= OpenSettings;
        pluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
        foreach (var command in registeredCommands) commands.RemoveHandler(command);
        registeredCommands.Clear();
        settings.IsOpen = false;
        windows.RemoveAllWindows();
    }
}
