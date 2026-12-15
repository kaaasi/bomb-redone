using BombRedone.Core.Round;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 8, block E (issue #318 no. 2, docs/analyse/bildvergleich-s8.md §6) and the round start of block D2: a new
/// battle of two humans (20 games, background Stars), saved at every status screen (s8-3-vorlauf-a after game 1,
/// s8-4-vorlauf-b after game 2). The rounds are built as in <see cref="S5Session"/> from RandSeed before O8:0984, found from
/// the stars of the first picture of each round (search over all 2^32 values, whole sky equal, ton.md section 10.2); games 2
/// and 3 from the records of the saved game before them. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldVorlaufS8SessionTests(ITestOutputHelper output)
{
    /// <summary>standard.CFG with background Stars (Game Options s8_65).</summary>
    private static GameConfig Options => GameConfig.BombCfgDefaults with { Background = 1 };

    /// <summary>
    /// Game 1 (s8_68): new records (weapon 1 selected, the weapon bar marks field 1 as in the other new battles), Player 2
    /// left, Player 1 right, wind 29 →, Player 2 (record 1) moves first.
    /// </summary>
    private static S5Session Game1() => new(new S5Round(0xFBB3247B, [2, 1], [1, 1], [0, 0], 29, 1, [], Options));

    /// <summary>Game 2 (s8_73): records of s8-3-vorlauf-a, Player 2 left, wind 34 ←, Player 1 (record 2) moves first.</summary>
    private static S5Session Game2() => Loaded("s8-3-vorlauf-a.TWS", 0x16D871F5, [2, 1], -34, 2);

    /// <summary>
    /// Game 3 (s8_83, after the shop): records of s8-4-vorlauf-b (saved before the shop; the purchase of Player 1 does not
    /// show in the first picture of the round), Player 1 left, wind 33 ←, Player 1 (record 1) moves first.
    /// </summary>
    private static S5Session Game3() => Loaded("s8-4-vorlauf-b.TWS", 0x1DF092FD, [1, 2], -33, 1);

    /// <summary>Block D2 (s8_59): records of s7-2-schild-vorlauf, Player 1 left, wind 14 ←, Player 1 moves first.</summary>
    private static S5Session D2() => Loaded("s7-2-schild-vorlauf.TWS", 0xA926DEA5, [1, 2], -14, 1);

    private static S5Session Loaded(string file, uint seed, int[] accounts, int wind, int start)
    {
        var image = S7Saves.Load(file);
        return new S5Session(S7Saves.Round(image.Records, S7Saves.Options(image.Globals), seed, accounts, wind, start));
    }

    /// <summary>Game 1: Player 2 fires the Incinerator 75° → with power 0 on itself.</summary>
    private static readonly S4Shot Game1Shot = new(1, 75, 1, 0, 1);

    /// <summary>Game 2: Player 1 Lead Ball 75° ← with 600 at Player 2, then Player 2 the Incinerator 75° → with 0 on itself.</summary>
    private static readonly S4Shot[] Game2Shots = [new(2, 75, -1, 600, 0), new(1, 75, 1, 0, 1)];

    public static TheoryData<string, string> Starts => new()
    {
        { "s8_68_e-spiel1-start.png", "game 1" },
        { "s8_73_e-spiel2-start.png", "game 2" },
        { "s8_83_e-nach-einkauf.png", "game 3" },
        { "s8_59_d2-rundenbild.png", "D2" },
    };

    private static S5Session Of(string game) => game switch
    {
        "game 1" => Game1(),
        "game 2" => Game2(),
        "game 3" => Game3(),
        _ => D2(),
    };

    /// <summary>The first picture of each round equals the round start in all indices and the DAC of the used colours.</summary>
    [GameDataTheory]
    [MemberData(nameof(Starts))]
    public void Round_start_matches(string picture, string game) =>
        PlayfieldCraterS5SessionTests.AssertScreen(picture, Of(game));

    private void AssertBefore(string picture, S5Session session)
    {
        var (pixels, _) = S7Pictures.Read(picture);
        var diff = S7Pictures.Differences(pixels, session.Picture());
        output.WriteLine($"{picture}: {diff.Count} pixels differ " + string.Join(" ", diff.Take(12)));
        Assert.Empty(diff);
    }

    /// <summary>
    /// Game 1 (s8_69, s8_70): the screen with barrel and power set, the video of the shot up to the death picture of
    /// Player 2; its last frame is the status picture s8_71.
    /// </summary>
    [GameDataFact]
    public void Shot_of_game_1_matches_s8_69_and_s8_70()
    {
        var session = Game1();
        session.StartTurn();
        session.Aim(Game1Shot);
        AssertBefore("s8_69_e-spiel1-schuss1-vor.png", session);
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Game1Shot);
        var v = S7Pictures.Video("s8_70_e-spiel1-schuss1.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.True(v.Matches.Count >= 260, $"{v.Matches.Count} matches");
        Assert.Equal(PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.Death, 1) - 1, v.Matches[^1].Remake);
        PlayfieldVideoS5SessionTests.AssertDeathShown(v.Matches, points, 1);
        S7Pictures.AssertLastFrameIsMenu(v, "s8_71_e-wertung-1.png", output);
    }

    /// <summary>
    /// Game 2 (s8_74 .. s8_77): both shots with the screens before them and their videos; the second ends with the death
    /// picture of Player 2 and the status picture s8_78.
    /// </summary>
    [GameDataFact]
    public void Shots_of_game_2_match_s8_74_to_s8_77()
    {
        var session = Game2();
        session.StartTurn();
        session.Aim(Game2Shots[0]);
        AssertBefore("s8_74_e-spiel2-schuss1-vor.png", session);
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Game2Shots[0]);
        var v = S7Pictures.Video("s8_75_e-spiel2-schuss1.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
        Assert.True(v.Matches.Count >= 369, $"{v.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);

        session.Aim(Game2Shots[1]);
        AssertBefore("s8_76_e-spiel2-schuss2-vor.png", session);
        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Game2Shots[1]);
        v = S7Pictures.Video("s8_77_e-spiel2-schuss2.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.True(v.Matches.Count >= 235, $"{v.Matches.Count} matches");
        Assert.Equal(PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.Death, 1) - 1, v.Matches[^1].Remake);
        PlayfieldVideoS5SessionTests.AssertDeathShown(v.Matches, points, 1);
        S7Pictures.AssertLastFrameIsMenu(v, "s8_78_e-wertung-2.png", output);
    }
}
