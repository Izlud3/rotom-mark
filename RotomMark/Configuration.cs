using Dalamud.Configuration;
using Dalamud.Plugin;

namespace RotomMark;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 4;

    public bool Enabled { get; set; } = true;
    public bool ShowOnEnemies { get; set; } = true;
    public bool ShowOnFriendlies { get; set; } = true;
    public bool HideDead { get; set; } = true;
    public bool ShowOnSelf { get; set; } = false;

    public float IconSize { get; set; } = 56f;
    public float HeightOffset { get; set; } = 0.35f;

    // Default to DRK (32) and DNC (38).
    public HashSet<uint> EnabledJobs { get; set; } = [32, 38];

    [NonSerialized]
    private IDalamudPluginInterface? _pluginInterface;

    public void Initialize(IDalamudPluginInterface pluginInterface)
    {
        _pluginInterface = pluginInterface;
        EnabledJobs ??= [32, 38];
    }

    public void Save()
    {
        _pluginInterface?.SavePluginConfig(this);
    }
}
