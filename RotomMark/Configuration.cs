using Dalamud.Configuration;
using Dalamud.Plugin;

namespace RotomMark;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 5;

    public bool Enabled { get; set; } = true;
    public bool OnlyInDuty { get; set; } = true;
    public bool ShowOnEnemies { get; set; } = true;
    public bool ShowOnFriendlies { get; set; } = true;
    public bool ShowOnSelf { get; set; } = false;
    public bool ShowTeamGlow { get; set; } = true;

    public float IconSize { get; set; } = 56f;
    public float HeightOffset { get; set; } = 0.35f;

    // 0..5 accent color preset for the UI sidebar
    public int AccentIndex { get; set; } = 0;

    // Legacy field kept for seamless config migration from v0.1.x
    public HashSet<uint>? EnabledJobs { get; set; }

    // Separate job sets for Enemies vs Friendlies (default: DRK 32 & DNC 38)
    public HashSet<uint> EnemyJobs { get; set; } = [32, 38];
    public HashSet<uint> FriendlyJobs { get; set; } = [32, 38];

    [NonSerialized]
    private IDalamudPluginInterface? _pluginInterface;

    public void Initialize(IDalamudPluginInterface pluginInterface)
    {
        _pluginInterface = pluginInterface;

        if (Version < 5)
        {
            if (EnabledJobs != null)
            {
                EnemyJobs = [.. EnabledJobs];
                FriendlyJobs = [.. EnabledJobs];
                EnabledJobs = null;
            }
            Version = 5;
            Save();
        }

        EnemyJobs ??= [32, 38];
        FriendlyJobs ??= [32, 38];
    }

    public void Save()
    {
        _pluginInterface?.SavePluginConfig(this);
    }
}
