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

    /// <summary>
    /// Main menu load, then the battle on with the round test double: RandSeed and record order at the round of the next
    /// game, SHA-256 of the records 1..N (116 bytes each) there.
    /// </summary>
    public static readonly (int Case, string File, uint Seed, uint RoundSeed, string Order, string RecordsSha)[] Resumes =
    [
        (35, "s5-5-einkauf", 0x12345678, 0xDF26FB3B, "Player 1,Mr. Stupid", "eb16de6ac0a34cfecc80faaa0b8564152881f32753c335c6e974dd6ab450d91d"),
    ];

    /// <summary>File operations of the dialog, sequence and boss cases: op:NAME[:sha-256 of the bytes written], joined by '|'.</summary>
    public static readonly (int Case, string Kind, string Files, string Name, bool Autosave, int? Halt)[] FileCases =
    [
        (18, "load_dialog", "open:BOSS.TWS", "BOSS", false, null),
        (19, "load_dialog", "open:GAME1.TWS", "GAME1", false, null),
        (20, "load_dialog", "open:GAME2.TWS", "GAME2", false, null),
        (21, "load_dialog", "open:BOSS.TWS", "BOSS", false, null),
        (22, "load_dialog", "open:GAME1.TWS", "GAME1", false, null),
        (23, "load_dialog", "", "QWERTYUI", false, 0),
        (24, "load_dialog", "open:GAME1.TWS", "GAME1", false, 0),
        (25, "dialog", "write:GAME2.TWS:0a8c5a1ad64fb70ad191dbcc2e7566864ea3617f83760cbdf2faf691fd08e407", "GAME2", false, null),
        (26, "dialog", "write:GAME1.TWS:0a8c5a1ad64fb70ad191dbcc2e7566864ea3617f83760cbdf2faf691fd08e407", "GAME1", false, null),
        (27, "dialog", "", "GAME1", true, null),
        (28, "dialog", "write:GAME1.TWS:0a8c5a1ad64fb70ad191dbcc2e7566864ea3617f83760cbdf2faf691fd08e407", "GAME1", false, null),
        (29, "dialog", "write:XYZ.TWS:0a8c5a1ad64fb70ad191dbcc2e7566864ea3617f83760cbdf2faf691fd08e407", "XYZ", false, null),
        (30, "dialog", "write:GAME3.TWS:332052a952a5eb3d557186e1ef26193e4cf87a8dec6722912102a099318e5eac", "GAME3", false, 0),
        (31, "boss", "write:BOSS.TWS:e9b820ee3eacb4cbb4cb786ca170ff242f2353c976765dccb20be86274c08bf6", "QWERTYUI", false, 0),
        (32, "boss", "", "QWERTYUI", false, null),
        (33, "boss", "write:BOSS.TWS:e9b820ee3eacb4cbb4cb786ca170ff242f2353c976765dccb20be86274c08bf6", "QWERTYUI", false, 0),
        (34, "boss", "write:BOSS.TWS:de97f34d9d340a31d8dc4aa5b0ae72bccdbf2b2407443a06bbc64b49ea4d246b", "QWERTYUI", false, 0),
        (40, "sequence", "write:GAME2.TWS:647bce537cb82a022c3a2b47ef0bf9203155323aa3fc4100b2a10b9d9b32c7c2|write:GAME2.TWS:9aa5d74665a3a01681784b96a22cc5ad5bdb0b92b77f7ef81d0774b8b7ee069e|delete:GAME2.TWS", "GAME2", true, null),
        (41, "sequence", "write:GAME1.TWS:647bce537cb82a022c3a2b47ef0bf9203155323aa3fc4100b2a10b9d9b32c7c2|delete:GAME1.TWS", "GAME1", false, null),
        (42, "sequence", "write:GAME2.TWS:5ad8b08b6614cf2d334c443917269c4ecf57445686a712e287689bf54c68680d|write:GAME2.TWS:177c3f07773a71904ce065b8e0d8bafba9468758b2bb3d2e94a940ad3ec7033a|delete:GAME2.TWS", "GAME2", true, null),
    ];
}
