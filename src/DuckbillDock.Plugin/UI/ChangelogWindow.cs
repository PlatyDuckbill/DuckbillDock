using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Windowing;
using DuckbillDock.Plugin.Localization;

namespace DuckbillDock.Plugin.UI;

internal sealed class ChangelogWindow(Configuration config, Action acknowledge)
    : Window("DuckbillDock###DuckbillDock.Changelog")
{
    private sealed record Release(string Version, string Date, TextKey Title, params TextKey[] Changes);
    private static readonly Release[] Releases =
    [
        new("0.1.0.2", "2026-12-13", TextKey.UpdatesEdgeSlideTitle,
            TextKey.UpdatesEdgeReveal, TextKey.UpdatesSlideAnimation, TextKey.UpdatesCompactSettings,
            TextKey.UpdatesHistoryWindow, TextKey.UpdatesSchema10),
        new("0.1.0.1", "2026-12-11", TextKey.UpdatesPluginTitle,
            TextKey.UpdatesPluginCommands, TextKey.UpdatesPluginMacros, TextKey.UpdatesPluginAvailability),
        new("0.1.0.0", "2026-12-11", TextKey.UpdatesInitialTitle,
            TextKey.UpdatesInitialBars, TextKey.UpdatesInitialIcons, TextKey.UpdatesInitialCommands,
            TextKey.UpdatesInitialEditing),
    ];
    private bool rendered, acknowledged, resetScroll;
    public bool HasUnread => !acknowledged && (!Version.TryParse(config.LastSeenChangelogVersion, out var seen) ||
        seen < Version.Parse(Releases[0].Version));
    public void Open()
    {
        if (IsOpen) return;
        rendered = false; resetScroll = true; IsOpen = true;
    }
    public override void OnClose()
    {
        if (!rendered || !HasUnread) return;
        acknowledged = true;
        acknowledge();
    }
    public static string LatestVersion => Releases[0].Version;
    public override void PreDraw()
    {
        WindowName = "DuckbillDock · " + UiText.Get(TextKey.UpdatesTitle) + "###DuckbillDock.Changelog";
        var f = ImGui.GetFontSize();
        SizeConstraints = new() { MinimumSize = new(360, 280), MaximumSize = new(float.MaxValue) };
        ImGui.SetNextWindowSize(new(f * 35, f * 28), ImGuiCond.FirstUseEver);
        BgAlpha = GameThemeScope.Current?.Surface.W ?? .95f;
    }
    public override void Draw()
    {
        using var content = GameThemeChrome.Content();
        GameThemeChrome.WindowSurface();
        GameThemeChrome.FeatureTitle(UiText.Get(TextKey.UpdatesTitle));
        ImGui.TextWrapped(UiText.Get(TextKey.UpdatesBundled));
        ImGui.Separator();
        if (ImGui.BeginChild("ReleaseHistory", new Vector2(0, -ImGui.GetFrameHeightWithSpacing()), false))
        {
            if (resetScroll) { ImGui.SetScrollY(0); resetScroll = false; }
            foreach (var release in Releases)
            {
                GameThemeChrome.FeatureTitle(release.Version + " · " + UiText.Get(release.Title));
                ImGui.TextDisabled(release.Date);
                foreach (var change in release.Changes)
                {
                    ImGui.Bullet(); ImGui.SameLine();
                    ImGui.TextWrapped(UiText.Get(change));
                }
                ImGui.Spacing(); ImGui.Separator(); ImGui.Spacing();
            }
            rendered = true;
        }
        ImGui.EndChild();
        if (GameThemeChrome.Button(UiText.Get(TextKey.Done) + "###CloseUpdates", new(-1, 0)))
            IsOpen = false;
    }
}
