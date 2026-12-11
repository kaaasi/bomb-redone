using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// C9 laser without shield of DOSBox session 5, blocks C and D: game B, round 3 (after the two rounds ended with Mass
/// Kill; pictures s5_119..s5_124, video s5_122; spur bilder-s5, docs/analyse/bildvergleich-s5.md section 5). Pictures
/// and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldLaserB3S5SessionTests
{
    /// <summary>RandSeed before O8:0984, from the gradient of s5_121 (background RND → Random(9) = 4, Spreading).</summary>
    private const uint Seed = 0xED8D14C0;

    private const int TurnLaser = 5;

    /// <summary>Options of game B (s5_102): standard.CFG with Crumble 100 %.</summary>
    private static readonly GameConfig Options = GameConfig.BombCfgDefaults with { CrumblePercent = 100 };

    /// <summary>Records left to right, from the colours DAC 20..29 of s5_121 (19 + n = 63 div divisor of the player).</summary>
    private static readonly int[] Accounts = [10, 2, 5, 4, 3, 8, 7, 1, 6, 9];

    /// <summary>Player 5 (record 3) fires the laser 49° → 900 (s5_121).</summary>
    private static readonly S4Shot Laser = new(3, 49, 1, 900, TurnLaser);

    /// <summary>
    /// Round 3 of game B. Rounds 1 (C7, s5_113) and 2 (s5_116) leave: the scores of s5_118 (nothing spent: Cash = Score in
    /// s5_119/s5_120); every record keeps the Incinerator chosen (red field 2); 29 of it for those who fired (Player 2, 4,
    /// 5, 9 in round 1, Player 3 in round 2; s5_119, s5_120); start counters Player 6 (record before Player 4, who began
    /// round 1) and Player 9 (record before Player 3, who began round 2) = 1. What Player 9 bought (s5_115) is not shown
    /// in these pictures. No cheat before the round; Player 5 cheats W in its turn (README: laser only from the cheat).
    /// Wind 18 →, Player 5 begins.
    /// </summary>
    internal static S5Round RoundB3(int starterOfRound2 = 9) =>
        new(Seed, Accounts, [1, 1, 1, 1, 1, 1, 1, 1, 1, 1],
            [.. Accounts.Select(a => (a == 6 ? 1 : 0) + (a == starterOfRound2 ? 1 : 0))], 18, 3, [], Options,
            Scores: new Dictionary<int, int> { [9] = 4500, [3] = 1000, [5] = 500, [4] = -1000 },
            WeaponStocks: new Dictionary<(int, int), int>
            {
                [(2, 1)] = 29, [(3, 1)] = 29, [(4, 1)] = 29, [(5, 1)] = 29, [(9, 1)] = 29,
            });

    /// <summary>
    /// The nine support values of the gradient (DAC 30..59 of s5_121) give the seed one step before U431:000C; of all
    /// candidates exactly this one builds the field of s5_121 (only the barrel of Player 5, aimed at 49°, differs).
    /// </summary>
    [GameDataFact]
    public void The_seed_is_given_by_the_gradient_of_s5_121()
    {
        var (pixels, palette) = Picture("s5_121_c9-laser-ohne-schild-vor.png");
        var random = new TurboPascalRandom(Seed);
        Assert.Equal(4, random.Next(9));
        Assert.Contains(PlayfieldBackgroundPictureTests.SupportCandidates(PlayfieldBackgroundPictureTests.Entries(palette)),
            p => SeedSearch.GradientSeeds(p).Contains(random.Seed));

        var field = Playfield.Build(PlayfieldOptions.FromConfig(Options, 10), new TurboPascalRandom(Seed));
        Assert.InRange(PlayfieldBackgroundPictureTests.Differences(pixels, field).Count, 1, 10);
    }

    /// <summary>
    /// The round does not depend on who began round 2 (Player 3 in s5_116, counter of Player 9): for every record but
    /// Player 5 the start of round 3 is the same (Player 5 with a second counter would not be drawn by O4:46FF).
    /// </summary>
    [GameDataTheory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void The_start_does_not_depend_on_the_starter_of_round_2(int starter)
    {
        var session = new S5Session(RoundB3(starter));
        Assert.Equal(3, session.ToMove);
    }

    /// <summary>
    /// s5_119..s5_124 in order: tank info of Player 5 with key 3 (s5_119) and of Player 4 with key 4 (s5_120: no shield);
    /// Player 5 cheats W, chooses the laser and aims 49° → 900 (s5_121); the beam kills Player 4 and the left slope
    /// slides (s5_123, turn of Player 3); tank info of Player 4 with key 4 (s5_124: Men XXX).
    /// </summary>
    [GameDataFact]
    public void Laser_without_shield_matches_s5_119_to_s5_124()
    {
        var session = new S5Session(RoundB3());
        session.OpenTankInfo(3);
        AssertScreen("s5_119_c9-panzerinfo-taste-3.png", session);
        session.CloseTankInfo();
        session.OpenTankInfo(4);
        AssertScreen("s5_120_c9-ziel-ohne-schild-vor.png", session);
        session.CloseTankInfo();

        session.Cheat(Scancode.W);
        session.Aim(Laser);
        AssertScreen("s5_121_c9-laser-ohne-schild-vor.png", session);

        session.Fire(Laser);
        Assert.Equal(5, session.ToMove);
        Assert.True(session.Players[3].Tank.Energy <= 0);
        AssertScreen("s5_123_c9-laser-ohne-schild-danach.png", session);
        session.OpenTankInfo(4);
        AssertScreen("s5_124_c9-ziel-ohne-schild-nachher.png", session);
    }

    /// <summary>
    /// s5_122: starts with s5_121 and ends with s5_123; 502 of 700 video frames equal remake screens in order, through
    /// beam, landslide and the death picture of Player 4 to its end.
    /// </summary>
    [GameDataFact]
    public void Video_s5_122_shows_the_screens_of_the_remake()
    {
        var session = new S5Session(RoundB3());
        session.Cheat(Scancode.W);
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Laser);
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_122_c9-laser-ohne-schild.avi"));
        Assert.Equal(Picture("s5_121_c9-laser-ohne-schild-vor.png").Pixels, video[0].Pixels);
        Assert.Equal(Picture("s5_123_c9-laser-ohne-schild-danach.png").Pixels, video[^1].Pixels);

        var matches = S5VideoMatch.Matches(screens, video);
        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(video.Count - 1, matches[^1].Video);
        Assert.True(matches.Count >= 502, $"{matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        PlayfieldVideoS5SessionTests.AssertDeathShown(matches, points, 4);
    }

    private static (byte[] Pixels, byte[] Palette) Picture(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    private static void AssertScreen(string name, S5Session session)
    {
        var (pixels, palette) = Picture(name);
        session.StartTurn();
        var ours = session.Picture();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        var buffer = session.Field.Rotation(0).Buffer ?? throw new InvalidOperationException("Gradient without rotation.");
        Assert.Empty(S5Session.DacDifferencesGradient(pixels, palette, session.Screen.Dac, buffer));
    }
}
