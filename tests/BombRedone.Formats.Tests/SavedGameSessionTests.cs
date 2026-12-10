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

    // ---- Part 3: computers and teams (no. 3, 4; session 6) and the round values of BOSS.TWS (no. 7) ----

    /// <summary>
    /// Shop decisions a kind accepts for Self+0Eh: kinds 3 and 6 {1..4}, all others {1, 2, 4}. [ORIGINAL] T5c
    /// (U129:0000, BOMB.EXE 0x02930), as <c>Core/Computer/Intelligence</c>.
    /// </summary>
    private static bool AllowedChoice(int kind, int choice) =>
        kind is 3 or 6 ? choice is >= 1 and <= 4 : choice is 1 or 2 or 4;

    /// <summary>
    /// Every computer of no. 3 and 4 (and the replaced recordings of session 5): the intelligence belongs to the record
    /// it is stored with: its kind names the record (the setup names a computer after its kind, O2:0078), its player
    /// number (Self+10h) is the position in the file like record +00h, +0Bh is 0 and +0Eh lies in the set of the kind.
    /// So control word and intelligence moved with the records when they were swapped (O3:0000 swaps record, control,
    /// intelligence pointer and sets +00h and Self+10h, analyse/runde.md "Satzreihenfolge").
    /// </summary>
    [GameDataTheory]
    [InlineData("s6-3-computer.TWS")]
    [InlineData("s6-4-teams.TWS")]
    [InlineData("s5-3-computer.TWS")]
    [InlineData("s5-4-teams.TWS")]
    [InlineData("s5-5-einkauf.TWS")]
    public void IntelligenceBelongsToItsRecord(string name)
    {
        var game = SavedGame.Load(PathOf(name));

        Assert.All(game.Players, p => Assert.Equal(p.Index, p.Record.Number));
        foreach (var computer in game.Players.Where(p => p.IsComputer))
        {
            var ai = computer.Intelligence!;
            Assert.Equal(computer.Record.Name, ai.KindName);
            Assert.Equal(computer.Index, ai.PlayerNumber);
            Assert.Equal(0, ai.Unknown0B);
            Assert.True(AllowedChoice(ai.Kind, ai.Choice), $"{computer.Record.Name}: +0Eh = {ai.Choice}");
        }

        Assert.All(game.Players.Where(p => !p.IsComputer), p => Assert.StartsWith("Player ", p.Record.Name));
    }

    /// <summary>
    /// No. 3 (s6-3): ten players, Player 1–2 keyboard and the seven kinds plus Random (s6_01). Status after game 1
    /// (s6_05, after loading s6_08): "1 Game Played out of 10", in this order Player 1 1 / 10100, Rifleman 5830, Wind
    /// Master 5790, Windless Wit 2870, Player 2 2280, Lob &amp; Shoot 370, then Lob &amp; Shoot, Lobber, Mr. Stupid, Twanger
    /// with 0 (README of the recording: Player 2 2200; the picture shows 2280). Random became a second Lob &amp; Shoot.
    /// Round: "Wind: 38 ←" (s6_02).
    /// </summary>
    [GameDataFact]
    public void No3MatchesStatus()
    {
        var game = SavedGame.Load(PathOf("s6-3-computer.TWS"));
        var g = game.Globals;

        Assert.Equal((1, 10), ((int)g.CurrentGame, (int)g.GamesToPlay));
        Assert.Equal(-38, g.WindValue);
        Assert.Equal(
            [
                ("Player 1", 1, 10100), ("Rifleman", 0, 5830), ("Wind Master", 0, 5790), ("Windless Wit", 0, 2870),
                ("Player 2", 0, 2280), ("Lob & Shoot", 0, 370), ("Lob & Shoot", 0, 0), ("Lobber", 0, 0),
                ("Mr. Stupid", 0, 0), ("Twanger", 0, 0),
            ],
            Standings(game));
        var kinds = game.Players.Where(p => p.IsComputer).Select(p => (int)p.Intelligence!.Kind).ToArray();
        Assert.Equal(8, kinds.Length);
        Assert.Equal(Enumerable.Range(1, 7), kinds.Distinct().Order());
        Assert.False(g.TeamPlay);
        AssertBombCfgDefaults(g);
    }

    /// <summary>
    /// No. 4 (s6-4): six players, team play; Team 1 = Player 1 + Mr. Stupid, Team 2 = Player 2 + Lobber, Team 3 =
    /// Player 3 + Rifleman (s6_11), names "Team 1" … "Team 3" kept (s6_12–s6_14). Single standings (s6_17, after
    /// loading s6_21): Player 2 1 / 9410, Lobber 0 / 3000, Player 3 2470, Player 1 2290, Rifleman 30, Mr. Stupid 0
    /// (README: "Lobber 1 Win"; the picture shows 0). Team standings (s6_19): Team 2 0.50 / 12410, Team 3 0.00 / 2500,
    /// Team 1 0.00 / 2290 – the sums of the members. Round: "Wind: 46 ←" (s6_15).
    /// </summary>
    [GameDataFact]
    public void No4MatchesTeamsAndStandings()
    {
        var game = SavedGame.Load(PathOf("s6-4-teams.TWS"));
        var g = game.Globals;

        Assert.True(g.TeamPlay);
        Assert.Equal(-46, g.WindValue);
        Assert.Equal(
            [
                ("Player 2", 1, 9410), ("Lobber", 0, 3000), ("Player 3", 0, 2470), ("Player 1", 0, 2290),
                ("Rifleman", 0, 30), ("Mr. Stupid", 0, 0),
            ],
            Standings(game));
        var team = game.Players.ToDictionary(p => p.Record.Name, p => (int)p.Record.Team);
        Assert.Equal((1, 1), (team["Player 1"], team["Mr. Stupid"]));
        Assert.Equal((2, 2), (team["Player 2"], team["Lobber"]));
        Assert.Equal((3, 3), (team["Player 3"], team["Rifleman"]));

        var teams = game.Teams.Teams;
        for (var t = 1; t <= 3; t++)
        {
            Assert.Equal(($"Team {t}", false, 2), (teams[t].Name, teams[t].AllComputers, (int)teams[t].MemberCount));
            var members = game.Players.Where(p => p.Record.Team == t).Select(p => p.Record).ToArray();
            Assert.Equal(teams[t].MemberCount, members.Length);
        }

        int TeamScore(int t) => game.Players.Where(p => p.Record.Team == t).Sum(p => p.Record.Score);
        int TeamWins(int t) => game.Players.Where(p => p.Record.Team == t).Sum(p => p.Record.GamesWon);
        Assert.Equal([12410, 2500, 2290], new[] { TeamScore(2), TeamScore(3), TeamScore(1) });
        Assert.Equal([0.5, 0.0, 0.0], new[] { 2, 3, 1 }.Select(t => (double)TeamWins(t) / teams[t].MemberCount));
    }

    /// <summary>
    /// Team table of no. 4 (and of the replaced s5-4) as the team setup builds it (O2:35D6–374C, spielerauswahl.md §8,
    /// <c>Core/Setup/TeamPlay.CreateTeams</c>): cleared, then for t = 1..player count members counted, "all computers"
    /// from the controls and the name "Team " + number of teams with members so far. Teams 4..6 have no member, so they
    /// keep "all computers" = 1 and the last name "Team 3"; team 0 and teams 7..10 stay zero.
    /// </summary>
    [GameDataTheory]
    [InlineData("s6-4-teams.TWS")]
    [InlineData("s5-4-teams.TWS")]
    public void TeamTableIsBuiltByTheTeamSetup(string name)
    {
        var game = SavedGame.Load(PathOf(name));
        var teams = game.Teams.Teams;
        var count = game.Globals.PlayerCount;

        Assert.All(teams[0].Raw.ToArray(), b => Assert.Equal(0, b));
        var named = 0;
        for (var t = 1; t <= count; t++)
        {
            var members = game.Players.Where(p => p.Record.Team == t).ToArray();
            if (members.Length != 0)
                named++;
            Assert.Equal(members.Length, teams[t].MemberCount);
            Assert.Equal(members.All(p => p.IsComputer), teams[t].AllComputers);
            Assert.Equal(members.Length == 1 ? members[0].Record.Name : $"Team {named}", teams[t].Name);
            Assert.All(teams[t].Raw.Span[0x11..].ToArray(), b => Assert.Equal(0, b));
        }

        for (var t = count + 1; t < SavedGameTeamTable.Count; t++)
            Assert.All(teams[t].Raw.ToArray(), b => Assert.Equal(0, b));
    }

    /// <summary>
    /// No. 7 (BOSS.TWS) saved during round 2, and the autosave of no. 2 saved before the status screen: both keep the
    /// order of the field, Player 1 left … N right (analyse/runde.md §3.6: shuffle O3:2417 before every round). Round 2
    /// of no. 2 had Player 2 left (s5_06); BOSS.TWS lists Player 2 first as well (s5_14 after loading). The dialog file of
    /// no. 2 has the order of the status screen instead (sorted by wins and score, O3:5AEF).
    /// </summary>
    [GameDataFact]
    public void SavesDuringOrRightAfterTheRoundKeepTheFieldOrder()
    {
        var autosave = SavedGame.Load(PathOf("s5-2-autosave.TWS"));
        var dialog = SavedGame.Load(PathOf("s5-2-dialog.TWS"));
        var boss = SavedGame.Load(PathOf("s5-7-boss.TWS"));

        Assert.Equal(["Player 2", "Player 1"], autosave.Players.Select(p => p.Record.Name));
        Assert.Equal(["Player 2", "Player 1"], boss.Players.Select(p => p.Record.Name));
        Assert.Equal(["Player 1", "Player 2"], dialog.Players.Select(p => p.Record.Name));
        // Consistent with the field order: the first record (left tank) has direction +1, the second (right) −1.
        Assert.Equal([1, -1], autosave.Players.Select(p => (int)p.Record.TurretDirection));
        Assert.Equal([1, -1], boss.Players.Select(p => (int)p.Record.TurretDirection));
    }

    /// <summary>
    /// Round values of BOSS.TWS (no. 7), saved with F10 + ESC during round 2 of the battle of no. 6 (wind and walls
    /// Random): the round values are consistent with T7a/T7b – wind setting of the round None with wind value 0, wall of
    /// the round Elastic with DS:4814 set; pass counter 2 and player 1 to move. Not compared with a picture (the boss
    /// screen hides the field).
    /// </summary>
    [GameDataFact]
    public void BossFileHoldsTheRoundValues()
    {
        var g = SavedGame.Load(PathOf("s5-7-boss.TWS")).Globals;

        Assert.Equal((WindSetting.Random, WallSetting.Random), (g.Wind, g.Wall));
        Assert.Equal((WindSetting.None, 0), (g.RoundWind, (int)g.WindValue));
        Assert.Equal(WallSetting.Elastic, g.RoundWall);
        Assert.True(g.RoundWallStopsOrBounces);
        Assert.False(g.RoundWallWarps);
        Assert.Equal(2, g.RoundPass);
        Assert.Equal(1, g.PlayerToMove);
    }

    // ---- Part 4: fields typed from the analysis of the round (analyse/runde.md), checked against the recordings ----

    /// <summary>
    /// No. 1: README – 11 shots, Player 1 first, Player 1 hits with shot 11 and kills Player 2. So Player 1 took 6 turns,
    /// Player 2 5 (+5Eh this round, +70h in the battle, equal in game 1), Player 1 started the round (+72h) and has one
    /// hit and one kill (+6Ch, +6Eh). Player 1's tank stands where s5_01 shows it before the first shot (middle of the
    /// bottom row x = 292, y = 112, measured in the picture). Round sum +68h: 100 − 99 for Player 1, 100 for the dead
    /// Player 2.
    /// </summary>
    [GameDataFact]
    public void No1RoundCounters()
    {
        var players = SavedGame.Load(PathOf("s5-1-grundfall.TWS")).Players;
        var (p1, p2) = (players[0].Record, players[1].Record);

        Assert.Equal(("Player 1", "Player 2"), (p1.Name, p2.Name));
        Assert.Equal((6, 5), ((int)p1.ShotsThisRound, (int)p2.ShotsThisRound));
        Assert.Equal((6, 5), ((int)p1.Turns, (int)p2.Turns));
        Assert.Equal((1, 0), ((int)p1.RoundsStarted, (int)p2.RoundsStarted));
        Assert.Equal((1, 1), ((int)p1.Hits, (int)p1.Kills));
        Assert.Equal((0, 0), ((int)p2.Hits, (int)p2.Kills));
        Assert.Equal((292, 112), ((int)p1.TankX, (int)p1.TankY));
        Assert.Equal(271, p1.Power);
        Assert.Equal((1, 100), ((int)p1.RoundSum, (int)p2.RoundSum));
    }

    /// <summary>
    /// No. 2: a first game ended with Strg+M (Player 1 took one turn), then game 2 with 8 shots, Player 2 first (s5_06).
    /// Shots this round 4 / 4, turns in the battle Player 1 5, Player 2 4; each started one round. The autosave, written
    /// before the status screen, still has Player 1's energy of the round end (99, round sum 1); the dialog file, written
    /// after the status screen, has 100 for both – observation: something between the two resets the energy (not traced).
    /// </summary>
    [GameDataFact]
    public void No2RoundCountersAndEnergy()
    {
        var autosave = SavedGame.Load(PathOf("s5-2-autosave.TWS")).Players.ToDictionary(p => p.Record.Name, p => p.Record);
        var dialog = SavedGame.Load(PathOf("s5-2-dialog.TWS")).Players.ToDictionary(p => p.Record.Name, p => p.Record);

        foreach (var file in new[] { autosave, dialog })
        {
            Assert.Equal((4, 4), ((int)file["Player 1"].ShotsThisRound, (int)file["Player 2"].ShotsThisRound));
            Assert.Equal((5, 4), ((int)file["Player 1"].Turns, (int)file["Player 2"].Turns));
            Assert.Equal((1, 1), ((int)file["Player 1"].RoundsStarted, (int)file["Player 2"].RoundsStarted));
            Assert.Equal((1, 100), ((int)file["Player 1"].RoundSum, (int)file["Player 2"].RoundSum));
        }

        Assert.Equal(99, autosave["Player 1"].Energy);
        Assert.Equal((100, 100), ((int)dialog["Player 1"].Energy, (int)dialog["Player 2"].Energy));
    }

    /// <summary>
    /// No. 4: README – 26 shots of the three humans in game 1; their turn counters (+70h) and shot counters (+5Eh) add up
    /// to 26 each.
    /// </summary>
    [GameDataFact]
    public void No4HumanTurnsAddUp()
    {
        var humans = SavedGame.Load(PathOf("s6-4-teams.TWS")).Players.Where(p => !p.IsComputer).Select(p => p.Record).ToArray();

        Assert.Equal(3, humans.Length);
        Assert.Equal(26, humans.Sum(r => r.Turns));
        Assert.Equal(26, humans.Sum(r => r.ShotsThisRound));
    }

    /// <summary>
    /// DS:47D8 holds the size parameter of the last impact (O6): 10 is the explosion radius of the Incinerator (weapon 1),
    /// 2 that of the Hand Grenade (weapon 11). In no. 5 both players have the Hand Grenade chosen (+24h = 11) and the value
    /// is 2; in the other recordings every player has weapon 1 chosen and the value is 10.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(Files))]
    public void LastImpactSizeFitsTheChosenWeapon(string name, int players, int computers, bool teamPlay)
    {
        _ = (players, computers, teamPlay);
        var game = SavedGame.Load(PathOf(name));
        var weapons = game.Players.Select(p => (int)p.Record.SelectedWeapon).Distinct().ToArray();

        var expected = name == "s5-5-einkauf.TWS" ? (11, 2) : (1, 10);
        Assert.Equal([expected.Item1], weapons);
        Assert.Equal(expected.Item2, game.Globals.LastImpactSize);
    }
}
