using Dalamud.Configuration;
using DuckbillDock.Core;

namespace DuckbillDock.Plugin;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public const int CurrentVersion = 1;
    public int Version { get; set; } = CurrentVersion;
    public string UiLanguage { get; set; } = "ko";
    public string Theme { get; set; } = "smoke";
    // Reserved definitions; no renderer or command execution is connected yet.
    public List<DockDefinition> Docks { get; set; } = [];
}
