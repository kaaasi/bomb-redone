using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.Formats.Tests;

/// <summary>
/// Reader of saved games against the files of DOSBox sessions 5 and 6 (reference repository, <c>original/spielstaende/</c>,
/// never in this repository; spur <c>tws-abgleich</c>, round 4). Settings and course of each recording: README of that
/// folder and <c>bilder/runde-1/README.md</c>. Numbers 1–7 refer to the list "Benötigte Originalstände" in
/// <c>docs/formate/spielstand.md</c>.
/// </summary>
public class SavedGameSessionTests
{
    /// <summary>
    /// File, players, computers and team play as noted in the README of the recording: s5-1 (no. 1), s5-2 autosave and
    /// dialog (no. 2), s5-3 and its replacement s6-3 (no. 3, 2 humans and 8 computers), s5-4 and its replacement s6-4
    /// (no. 4, 3 humans and 3 computers, team play), s5-5 (no. 5, against Mr. Stupid), s5-6 (no. 6), s5-7 (no. 7, BOSS.TWS).
    /// </summary>
    public static TheoryData<string, int, int, bool> Files() => new()
    {
        { "s5-1-grundfall.TWS", 2, 0, false },
        { "s5-2-autosave.TWS", 2, 0, false },
        { "s5-2-dialog.TWS", 2, 0, false },
        { "s5-3-computer.TWS", 10, 8, false },
        { "s5-4-teams.TWS", 6, 3, true },
        { "s5-5-einkauf.TWS", 2, 1, false },
        { "s5-6-optionen.TWS", 2, 0, false },
        { "s5-7-boss.TWS", 2, 0, false },
        { "s6-3-computer.TWS", 10, 8, false },
        { "s6-4-teams.TWS", 6, 3, true },
    };

    internal static string PathOf(string name) => SavedGameOriginalTests.PathOf(name);

    /// <summary>
    /// Part 1 of the spur: every file has the length of the formula (no bytes after the team table), reads with the
    /// noted player and computer count and writes back byte for byte. Humans have control 1 (keyboard, the recordings
    /// use no mouse), computers 3 with an intelligence block.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(Files))]
    public void ReadsAndRoundTrips(string name, int players, int computers, bool teamPlay)
    {
        var bytes = File.ReadAllBytes(PathOf(name));

        var game = SavedGame.Read(bytes);

        Assert.Equal(SavedGame.SizeFor(players, computers), bytes.Length);
        Assert.Equal(players, game.Globals.PlayerCount);
        Assert.Equal(players, game.Players.Count);
        Assert.Equal(computers, game.Players.Count(p => p.IsComputer));
        Assert.All(game.Players, p => Assert.Equal(p.IsComputer ? SavedGamePlayer.ComputerControl : 1, p.Control));
        Assert.All(game.Players, p => Assert.Equal(p.IsComputer, p.Intelligence is not null));
        Assert.Equal(teamPlay, game.Globals.TeamPlay);
        Assert.True(game.TrailingBytes.IsEmpty);
        Assert.Equal(bytes, game.ToBytes());
    }

    // ---- Part 2: values against the screenshots of session 5 (bilder/runde-1/s5_*) and the README of the recording ----

    private static (string Name, int Wins, int Score)[] Standings(SavedGame game) =>
        game.Players.Select(p => (p.Record.Name, (int)p.Record.GamesWon, p.Record.Score)).ToArray();

    private static void AssertBombCfgDefaults(SavedGameGlobals g)
    {
        var d = GameConfig.BombCfgDefaults;
        Assert.Equal(
            (d.CrumblePercent, d.GamesToPlay, d.Wind, d.Wall, d.Background, d.UserBackgroundMask),
            (g.CrumblePercent, g.GamesToPlay, g.Wind, g.Wall, g.Background, g.UserBackgroundMask));
        Assert.Equal(
            (d.FlySound, d.SoundEffects, d.InvisibleShot, d.ShotTrail, d.TanksFall, d.ComputersBuy, d.TeamPlay),
            (g.FlySound, g.SoundEffects, g.InvisibleShot, g.ShotTrail, g.TanksFall, g.ComputersBuy, g.TeamPlay));
    }

    /// <summary>
    /// No. 1 (s5-1): status after game 1 (s5_02): "1 Game Played out of 10", Player 1 1 win 4500, Player 2 0 / 0, in this
    /// order. Round 1 (s5_01) had "Wind: 37 →" and Player 1 "Direction (←)"; README: Player 1 hit with shot 11 at angle 44,
    /// power 271. Options are the defaults (BOMB.CFG of the recording is standard.CFG).
    /// </summary>
    [GameDataFact]
    public void No1MatchesStatusAndRound()
    {
        var game = SavedGame.Load(PathOf("s5-1-grundfall.TWS"));
        var g = game.Globals;

        Assert.Equal((1, 10), ((int)g.CurrentGame, (int)g.GamesToPlay));
        Assert.Equal(37, g.WindValue);
        Assert.Equal([("Player 1", 1, 4500), ("Player 2", 0, 0)], Standings(game));
        var winner = game.Players[0].Record;
        Assert.Equal(-1, winner.TurretDirection);
        Assert.Equal(1, game.Players[1].Record.TurretDirection);
        Assert.Equal(44, winner.TurretAngle);
        // Observation, not typed: record +1Bh holds the power of the last shot (README: 271).
        Assert.Equal(271, BitConverter.ToInt16(winner.Raw.Span[0x1B..]));
        Assert.Equal(WindSetting.Normal, g.RoundWind);
        Assert.Equal(WallSetting.None, g.RoundWall);
        AssertBombCfgDefaults(g);
    }

    /// <summary>
    /// No. 2 (s5-2): the same game saved twice after game 2, by autosave before the status screen and by the dialog
    /// after it. Status (s5_07, after loading the dialog file s5_09): "2 Games Played out of 10", Player 1 1 / 4490,
    /// Player 2 0 / 0. Round 2 (s5_06) had "Wind: 45 →"; README: Player 1 hit with shot 8 at angle 45, power 239.
    /// Only the dialog file lists the records in the order of the status screen; the autosave file has Player 2 first.
    /// </summary>
    [GameDataTheory]
    [InlineData("s5-2-dialog.TWS", new[] { "Player 1", "Player 2" })]
    [InlineData("s5-2-autosave.TWS", new[] { "Player 2", "Player 1" })]
    public void No2MatchesStatus(string name, string[] order)
    {
        var game = SavedGame.Load(PathOf(name));
        var g = game.Globals;

        Assert.Equal((2, 10), ((int)g.CurrentGame, (int)g.GamesToPlay));
        Assert.Equal(45, g.WindValue);
        Assert.Equal(order, game.Players.Select(p => p.Record.Name));
        Assert.Equal([1, 2], game.Players.Select(p => (int)p.Record.Number));
        var p1 = game.Players.Single(p => p.Record.Name == "Player 1").Record;
        var p2 = game.Players.Single(p => p.Record.Name == "Player 2").Record;
        Assert.Equal((1, 4490), ((int)p1.GamesWon, p1.Score));
        Assert.Equal((0, 0), ((int)p2.GamesWon, p2.Score));
        Assert.Equal(45, p1.TurretAngle);
        Assert.Equal(239, BitConverter.ToInt16(p1.Raw.Span[0x1B..]));
        AssertBombCfgDefaults(g);
    }

    /// <summary>
    /// No. 5 (s5-5): against Mr. Stupid, 5 games added (15), saved at the status after game 14. After loading (s5_21):
    /// "14 Games Played out of 15", Player 1 10 / 37480, Mr. Stupid 1 / 1500 (also s5_16 after game 13; the README of the
    /// recording says 1900 there, the picture shows 1500). Shop after loading (s5_22, as after the purchase s5_19):
    /// 3480 dollars, Incinerator without stock, Mark II Incin. 10, Herb's Guide 5, Inertia Damp. 100%.
    /// </summary>
    [GameDataFact]
    public void No5MatchesStatusAndShop()
    {
        var game = SavedGame.Load(PathOf("s5-5-einkauf.TWS"));
        var g = game.Globals;

        Assert.Equal((14, 15), ((int)g.CurrentGame, (int)g.GamesToPlay));
        Assert.Equal([("Player 1", 10, 37480), ("Mr. Stupid", 1, 1500)], Standings(game));
        var p1 = game.Players[0].Record;
        Assert.Equal(3480, p1.Money);
        Assert.Equal(34000, p1.Spent);
        Assert.Equal(0, p1.Weapon(1)); // Incinerator
        Assert.Equal(10, p1.Weapon(2)); // Mark II Incinerator
        Assert.Equal(5, p1.Guidance(0)); // Herb's Guidance System
        Assert.Equal(0, p1.Guidance(1));
        Assert.Equal(100, p1.Defense(1)); // Inertia Dampener, percent
        Assert.Equal([0, 0], new[] { p1.Defense(0), p1.Defense(2) });
        Assert.False(game.Players[0].IsComputer);
        Assert.Equal(1, game.Players[1].Intelligence!.Kind);
    }

    /// <summary>
    /// No. 6 (s5-6): options changed in the game (s5_11): Crumble 30%, Walls RND, Trail NO, Ball NO, Tanks Fall YES,
    /// Computer Can Buy YES, Background None, Wind RND, Team Play NO; BOMB.CFG stayed standard. Round 1 (s5_12): wall
    /// ELASTIC, "Wind: 45 →", Player 2 to move with "Direction (←)". After loading (s5_15): "1 Game Played out of 10",
    /// both 0 / 0.
    /// </summary>
    [GameDataFact]
    public void No6MatchesOptionsAndRound()
    {
        var game = SavedGame.Load(PathOf("s5-6-optionen.TWS"));
        var g = game.Globals;

        Assert.Equal(30, g.CrumblePercent);
        Assert.Equal(WallSetting.Random, g.Wall);
        Assert.False(g.ShotTrail);
        Assert.True(g.InvisibleShot); // "Ball Visible: NO"
        Assert.True(g.TanksFall);
        Assert.True(g.ComputersBuy);
        Assert.Equal(0, g.Background); // None
        Assert.Equal(WindSetting.Random, g.Wind);
        Assert.False(g.TeamPlay);
        Assert.Equal(WallSetting.Elastic, g.RoundWall);
        Assert.True(g.RoundWallStopsOrBounces);
        Assert.False(g.RoundWallWarps);
        Assert.Equal(45, g.WindValue);
        Assert.NotEqual(WindSetting.None, g.RoundWind);
        Assert.Equal((1, 10), ((int)g.CurrentGame, (int)g.GamesToPlay));
        Assert.All(Standings(game), s => Assert.Equal((0, 0), (s.Wins, s.Score)));
        var toMove = game.Players[g.PlayerToMove - 1].Record;
        Assert.Equal("Player 2", toMove.Name);
        Assert.Equal(-1, toMove.TurretDirection);
    }

    /// <summary>
    /// No. 7 (s5-7, BOSS.TWS): F10 + ESC in game 2 of the battle of no. 6. After loading (s5_14): "2 Games Played out of
    /// 10", Player 2 before Player 1, both 0 / 0. Options as in no. 6; saved during the round, so both players still take
    /// turns (+23h ≠ 0, T7c).
    /// </summary>
    [GameDataFact]
    public void No7MatchesStatusAfterLoading()
    {
        var boss = SavedGame.Load(PathOf("s5-7-boss.TWS"));
        var options = SavedGame.Load(PathOf("s5-6-optionen.TWS")).Globals;
        var g = boss.Globals;

        Assert.Equal((2, 10), ((int)g.CurrentGame, (int)g.GamesToPlay));
        Assert.Equal([("Player 2", 0, 0), ("Player 1", 0, 0)], Standings(boss));
        Assert.Equal(options.Raw.Span[22..].ToArray(), g.Raw.Span[22..].ToArray()); // DS:E8A4 .. DS:E8BC
        Assert.All(boss.Players, p => Assert.NotEqual(0, p.Record.TakesTurns));
    }
}
