namespace BombRedone.Core.Tests.Save;

/// <summary>
/// Generated from analyse/speichern/cases.json (<c>python3 -I tools/reverse-engineering/speichern.py cases</c>, then
/// <c>speichern.py csharp</c>); the cases are listed in CASES of that script (docs/analyse/speichern.md).
/// </summary>
internal static class SaveProbeData
{
    /// <summary>Load in the original code: saved game, RandSeed before and after, Random calls, saved again equal.</summary>
    public static readonly (int Case, string File, uint SeedBefore, uint SeedAfter, int RandomCalls, bool SavedEqual)[] Loads =
    [
        (0, "ablauf1-GAME1", 0x12345678, 0x12345678, 0, true),
        (1, "ablauf1-GAME2", 0x12345678, 0x12345678, 0, true),
        (2, "frisch-GAME1", 0x12345678, 0x12345678, 0, true),
        (3, "frisch-GAME2", 0x12345678, 0x12345678, 0, true),
        (4, "s5-1-grundfall", 0x12345678, 0x12345678, 0, true),
        (5, "s5-2-autosave", 0x12345678, 0x12345678, 0, true),
        (6, "s5-2-dialog", 0x12345678, 0x12345678, 0, true),
        (7, "s5-3-computer", 0x12345678, 0xCA4744F0, 8, true),
        (8, "s5-4-teams", 0x12345678, 0xD9A484B7, 3, true),
        (9, "s5-5-einkauf", 0x12345678, 0xCB5B9059, 1, true),
        (10, "s5-6-optionen", 0x12345678, 0x12345678, 0, true),
        (11, "s5-7-boss", 0x12345678, 0x12345678, 0, true),
        (12, "s6-3-computer", 0x12345678, 0xCA4744F0, 8, true),
        (13, "s6-4-teams", 0x12345678, 0xD9A484B7, 3, true),
        (14, "s6-3-computer", 0x00000000, 0x5F4B0359, 9, true),
        (15, "s6-3-computer", 0xDEADBEEF, 0xEBBF9A0A, 11, true),
        (16, "s6-3-computer", 0x9E3779B9, 0x7A92DE6C, 11, true),
        (17, "s6-4-teams", 0xDEADBEEF, 0x921CAE1B, 4, true),
    ];

    /// <summary>Main menu "L" up to the entry of O3:7847: RandSeed at the boot point, at the entry, Random calls, DS:4822.</summary>
    public static readonly (int Case, string File, uint Seed, uint EntrySeed, int RandomCalls, string Name)[] MenuLoads =
    [
        (35, "s5-5-einkauf", 0x12345678, 0x79FFB5BE, 2, "GAME4"),
        (36, "s5-1-grundfall", 0x12345678, 0xCB5B9059, 1, "GAME1"),
        (37, "s5-7-boss", 0x12345678, 0xCB5B9059, 1, "GAME1"),
        (38, "s6-3-computer", 0x12345678, 0x5A7018B1, 9, "GAME1"),
        (39, "s6-4-teams", 0x12345678, 0xF25CF394, 4, "GAME1"),
    ];
}
