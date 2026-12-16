namespace RotomMark.Services;

public enum JobRole
{
    Tank,
    Healer,
    Melee,
    PhysRanged,
    MagicRanged,
}

public readonly record struct PvpJobInfo(uint Id, string Abbr, JobRole Role)
{
    public uint IconId => 62100u + Id;
}

public static class PvpJobs
{
    public static readonly PvpJobInfo[] All =
    [
        // Tanks
        new(19, "PLD", JobRole.Tank),
        new(21, "WAR", JobRole.Tank),
        new(32, "DRK", JobRole.Tank),
        new(37, "GNB", JobRole.Tank),

        // Healers
        new(24, "WHM", JobRole.Healer),
        new(28, "SCH", JobRole.Healer),
        new(33, "AST", JobRole.Healer),
        new(40, "SGE", JobRole.Healer),

        // Melee DPS
        new(20, "MNK", JobRole.Melee),
        new(22, "DRG", JobRole.Melee),
        new(30, "NIN", JobRole.Melee),
        new(34, "SAM", JobRole.Melee),
        new(39, "RPR", JobRole.Melee),
        new(41, "VPR", JobRole.Melee),

        // Physical Ranged DPS
        new(23, "BRD", JobRole.PhysRanged),
        new(31, "MCH", JobRole.PhysRanged),
        new(38, "DNC", JobRole.PhysRanged),

        // Magical Ranged DPS
        new(25, "BLM", JobRole.MagicRanged),
        new(27, "SMN", JobRole.MagicRanged),
        new(35, "RDM", JobRole.MagicRanged),
        new(42, "PCT", JobRole.MagicRanged),
    ];

    private static readonly Dictionary<uint, PvpJobInfo> ById = All.ToDictionary(j => j.Id);

    public static bool TryGet(uint classJobId, out PvpJobInfo info) => ById.TryGetValue(classJobId, out info);
}
