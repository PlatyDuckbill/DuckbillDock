using System.Globalization;
using System.Resources;

namespace DuckbillDock.Plugin.Localization;

internal enum TextKey
{
    SettingsTitle,
    ScaffoldDescription,
    PlannedFeatures,
    Language,
    Theme,
    Smoke,
    Pearl,
    UnsupportedConfig,
    SaveFailed,
}

internal static class UiText
{
    private static readonly ResourceManager Resources = new("DuckbillDock.Plugin.Localization.Strings", typeof(UiText).Assembly);
    public static bool English { get; set; }
    public static string Get(TextKey key, params object[] args)
    {
        var culture = CultureInfo.GetCultureInfo(English ? "en" : "ko");
        var text = Resources.GetString(key.ToString(), culture) ?? key.ToString();
        return args.Length == 0 ? text : string.Format(culture, text, args);
    }
}
