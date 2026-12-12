using BombRedone.Core.Battle;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The saved games of DOSBox session 7, blocks B–E (reference repository <c>original/spielstaende/s7-*-vorlauf.TWS</c>, never in
/// this repository; spur abgleich-s7, docs/analyse/bildvergleich-s7.md): each block saved its game at the status screen
/// after the lead-in and loaded it before the recorded rounds (R5-D4 = A). The rounds are built from the loaded records
/// (stocks, score, counters, selected weapon) instead of guessed values; RandSeed before the field comes from the stars.
/// </summary>
internal static class S7Saves
{
    public static string PathOf(string name)
    {
        var gamedata = new DirectoryInfo(TestGameData.Load().RootDirectory);
        var resolved = gamedata.ResolveLinkTarget(returnFinalTarget: true) as DirectoryInfo ?? gamedata;
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("BOMB_SPIELSTAENDE"),
            resolved.Parent is { } parent ? Path.Combine(parent.FullName, "spielstaende") : null,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "referenz", "original", "spielstaende"),
        };
        foreach (var dir in candidates.Where(d => !string.IsNullOrEmpty(d)))
        {
            var path = Path.Combine(dir!, name);
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException($"{name} not found (BOMB_SPIELSTAENDE, spielstaende next to gamedata, " +
            "~/referenz/original/spielstaende). Load it with tools/claude/fetch-reference.sh original.");
    }

    /// <summary>The saved game loaded into new records (O3:3FE4; the RandSeed of the loader does not matter for humans).</summary>
    public static SaveImage Load(string name) => SaveImage.Load(SavedGame.Load(PathOf(name)), new TurboPascalRandom(0));

    /// <summary>The options of the saved game: standard.CFG with the values the file stores (DS:E8A6.., T7d).</summary>
    public static GameConfig Options(SaveGlobals g) => GameConfig.BombCfgDefaults with
    {
        Wind = (WindSetting)g.Wind,
        Wall = (WallSetting)g.Wall,
        Background = g.Background,
        UserBackgroundMask = (ushort)g.BackgroundMask,
        CrumblePercent = g.CrumblePercent,
        FlySound = g.FlySound,
        SoundEffects = g.SoundEffects,
        InvisibleShot = g.InvisibleShot,
        ShotTrail = g.ShotTrail,
        TanksFall = g.TanksFall,
        ComputersBuy = g.ComputersBuy,
        TeamPlay = g.TeamPlay,
        GamesToPlay = g.GamesToPlay,
    };

    /// <summary>
    /// The records put into the order of <paramref name="accounts"/> by swaps (the shuffle before the round, O3:2417, set by
    /// hand; O3:0000 gives each intelligence its new record number).
    /// </summary>
    public static BattleRecords InFieldOrder(BattleRecords records, int[] accounts)
    {
        for (var i = 1; i <= accounts.Length; i++)
        {
            var at = records.InOrder.ToList().FindIndex(r => r.Account.Number == accounts[i - 1]) + 1;
            if (at != i)
                records.Swap(i, at);
        }

        return records;
    }

    /// <summary>
    /// A round of the loaded game (or of the records after an earlier round): records in field order, the start counters
    /// and weapons of the records, RandSeed before O8:0984.
    /// </summary>
    public static S5Round Round(BattleRecords records, GameConfig options, uint seed, int[] accounts, int wind, int start)
    {
        var ordered = InFieldOrder(records, accounts);
        return new S5Round(seed, accounts, [.. ordered.InOrder.Select(r => r.Weapon)],
            [.. ordered.InOrder.Select(r => r.RoundsStarted)], wind, start, [], options, Loaded: ordered);
    }
}
