using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using DuckbillDock.Plugin.Localization;

namespace DuckbillDock.Plugin.UI;

internal sealed class SettingsWindow(Configuration config, Action<Action<Configuration>> change, bool readOnly)
    : Window("DuckbillDock###DuckbillDock.Settings")
{
    public bool SaveFailed { get; set; }

    public override void PreDraw()
    {
        WindowName = "DuckbillDock · " + UiText.Get(TextKey.SettingsTitle) + "###DuckbillDock.Settings";
        SizeConstraints = new() { MinimumSize = new(380, 260), MaximumSize = new(float.MaxValue) };
        ImGui.SetNextWindowSize(new(460, 320), ImGuiCond.FirstUseEver);
        BgAlpha = GameThemeScope.Current?.Surface.W ?? .95f;
    }

    public override void Draw()
    {
        using var content = GameThemeChrome.Content();
        GameThemeChrome.WindowSurface();
        ImGui.TextWrapped(UiText.Get(TextKey.ScaffoldDescription));
        ImGui.Spacing();
        ImGui.TextWrapped(UiText.Get(TextKey.PlannedFeatures));
        ImGui.Spacing(); ImGui.Separator(); ImGui.Spacing();
        ImGui.BeginDisabled(readOnly);
        if (GameThemeChrome.BeginSettingsFields(2))
        {
            GameThemeChrome.SettingsField(UiText.Get(TextKey.Language));
            var language = config.UiLanguage == "en" ? 1 : 0;
            if (GameThemeChrome.Combo("###Language", ref language, ["한국어", "English"], 2))
            { var value = language == 1 ? "en" : "ko"; change(c => c.UiLanguage = value); }
            GameThemeChrome.SettingsField(UiText.Get(TextKey.Theme));
            var theme = ThemeScope.IsLight(config.Theme) ? 1 : 0;
            if (GameThemeChrome.Combo("###Theme", ref theme,
                [UiText.Get(TextKey.Smoke), UiText.Get(TextKey.Pearl)], 2))
            { var value = theme == 1 ? "pearl" : "smoke"; change(c => c.Theme = value); }
            ImGui.EndTable();
        }
        ImGui.EndDisabled();
        if (readOnly) ImGui.TextWrapped(UiText.Get(TextKey.UnsupportedConfig, config.Version));
        if (SaveFailed) ImGui.TextWrapped(UiText.Get(TextKey.SaveFailed));
        ImGui.Spacing();
        ImGui.TextDisabled("0.1.0.0 · /dbdock · API 15");
    }
}
