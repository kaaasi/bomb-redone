using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// C7 landslide of DOSBox session 5, blocks C and D (game B, round 1, ten keyboard players, Crumble 100 %, Tanks Fall YES;
/// pictures s5_104..s5_112; spur bilder-s5, docs/analyse/bildvergleich-s5.md section 3): whole screen and DAC after each
/// step of the turns as the players made them. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldLandslideS5SessionTests
{
    /// <summary>RandSeed before O8:0984, found from the gradient of s5_104 (report section 3).</summary>
    private const uint Seed = 0x518A395D;

    /// <summary>Options of s5_102: standard.CFG with Crumble 100 % (Tanks Fall YES is the default).</summary>
    private static readonly GameConfig Options = GameConfig.BombCfgDefaults with { CrumblePercent = 100 };

    /// <summary>
    /// A new game: the records in the order of the round (from the colours DAC 20..29 of s5_104: 19 + n = (63 div r, …)
    /// of the player), each with the Standard Incinerator chosen (RoundGame.InitializeRecords, red field 2 in s5_104),
    /// no start counters, no cheat. Player 4 begins; wind 35 ←.
    /// </summary>
    internal static S5Round Round() =>
        new(Seed, [4, 5, 10, 9, 3, 8, 7, 2, 1, 6], [1, 1, 1, 1, 1, 1, 1, 1, 1, 1], new int[10], -35, 1, [], Options);

    /// <summary>
    /// Round 2 of game B (D12, videos s5_116, s5_117): seed from the gradient of the first video frame (Random(9) = 2),
    /// records from its colours DAC 20..29. Round 1 leaves the scores of s5_114, the Incinerator chosen by all and 29 of it
    /// for those who fired (Player 4, 5, 9 and Player 2 with the shot after the Mass Kill), start counter Player 6 = 1
    /// (record before Player 4, who began round 1). Player 3 begins; wind 38 →.
    /// </summary>
    internal static S5Round Round2()
    {
        int[] accounts = [7, 1, 4, 2, 9, 3, 10, 8, 5, 6];
        return new S5Round(0x9499A0CD, accounts, [1, 1, 1, 1, 1, 1, 1, 1, 1, 1], [.. accounts.Select(a => a == 6 ? 1 : 0)], 38, 6,
            [], Options,
            Scores: new Dictionary<int, int> { [9] = 4500, [5] = 500, [4] = -1000 },
            WeaponStocks: new Dictionary<(int, int), int> { [(2, 1)] = 29, [(4, 1)] = 29, [(5, 1)] = 29, [(9, 1)] = 29 });
    }

    /// <summary>The shot of Player 3 after the Mass Kill in round 2 (first frame of s5_116: 90° → 200).</summary>
    internal static readonly S4Shot ShotB2 = new(6, 90, 1, 200, 1);

    /// <summary>
    /// The seed comes from the nine support values of the gradient (DAC 30..59 of s5_104,
    /// <see cref="SeedSearch.GradientSeeds"/>) one step before U431:000C (Random(9) = 2 of background RND); of the
    /// candidates exactly this one builds the field of s5_104 with its margin height and tanks.
    /// </summary>
    [GameDataFact]
    public void The_seed_is_given_by_the_gradient_of_s5_104()
    {
        var (pixels, palette) = Picture("s5_104_c7-spielfeld-10.png");
        var random = new TurboPascalRandom(Seed);
        Assert.Equal(2, random.Next(9));
        Assert.Contains(PlayfieldBackgroundPictureTests.SupportCandidates(PlayfieldBackgroundPictureTests.Entries(palette)),
            p => SeedSearch.GradientSeeds(p).Contains(random.Seed));

        var field = Playfield.Build(PlayfieldOptions.FromConfig(Options, 10), new TurboPascalRandom(Seed));
        Assert.Empty(PlayfieldBackgroundPictureTests.Differences(pixels, field));
    }

    /// <summary>
    /// s5_104..s5_110 in order: Player 4 aims 88° → 100 (s5_105) and fires the Incinerator under itself (s5_106, video:
    /// it dies); Player 5 aims the same (s5_107) and fires (s5_108, video: the slope slides, Player 5 and Player 10
    /// die, Player 9 falls to Men 92; s5_109 is the turn start of Player 9); Player 9 aims 10° → 920 (s5_110, the highest
    /// power at Men 92).
    /// </summary>
    [GameDataFact]
    public void Turns_match_s5_104_to_s5_110()
    {
        var session = new S5Session(Round());
        AssertScreen("s5_104_c7-spielfeld-10.png", session);
        Assert.Equal((75, 200), (session.Players[0].Tank.Angle, session.Players[0].Tank.Power));

        session.Aim(new S4Shot(1, 88, 1, 100, 1));
        AssertScreen("s5_105_c7-p4-vor.png", session);
        session.Fire(new S4Shot(1, 88, 1, 100, 1));

        session.Aim(new S4Shot(2, 88, 1, 100, 1));
        AssertScreen("s5_107_c7-p5-vor.png", session);
        session.Fire(new S4Shot(2, 88, 1, 100, 1));
        AssertScreen("s5_109_c7-p5-danach.png", session);
        Assert.Equal(4, session.ToMove);
        Assert.Equal([0, 0, 0, 92], session.Players.Take(4).Select(p => Math.Max(0, p.Tank.Energy)));

        session.Aim(new S4Shot(4, 10, 1, 920, 1));
        AssertScreen("s5_110_c7-hoechste-kraft-vor.png", session);
    }

    /// <summary>
    /// s5_112 (taken when the video s5_111 ends): the shot of Player 9 with the highest power into the hill; the plateau
    /// slides and Player 3, Player 8 and Player 7 (records 5, 6, 7) die in record order, each with its name in the header
    /// (O4:4BB8). The picture is the screen after the death of Player 7; Player 9 (record 4, fallen to the bottom) dies
    /// only in the second pass of the death loop, after the video.
    /// </summary>
    [GameDataFact]
    public void The_landslide_of_the_highest_power_matches_s5_112()
    {
        var session = new S5Session(Round());
        session.Fire(new S4Shot(1, 88, 1, 100, 1));
        session.Fire(new S4Shot(2, 88, 1, 100, 1));
        var points = session.FireUntil(new S4Shot(4, 10, 1, 920, 1), p => p is { Kind: RoundPointKind.Death, Player: 7 });
        Assert.Equal([5, 6, 7], points.Where(p => p.Kind == RoundPointKind.DeathStart).Select(p => p.Player));
        session.View.DeathStarted(session.Players[6]);

        var (pixels, palette) = Picture("s5_112_c7-hoechste-kraft-danach.png");
        var ours = session.ScreenNow();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        Assert.Empty(S5Session.DacDifferencesGradient(pixels, palette, session.Screen.Dac, Buffer(session)));

        var rest = session.Continue();
        Assert.Equal([4], rest.Where(p => p.Kind == RoundPointKind.DeathStart).Select(p => p.Player));
        Assert.Equal(RoundPointKind.TurnStart, rest[^1].Kind);
        Assert.Equal(8, session.ToMove);
    }

    private static byte[] Buffer(S5Session session) =>
        session.Field.Rotation(0).Buffer ?? throw new InvalidOperationException("Gradient without rotation.");

    private static (byte[] Pixels, byte[] Palette) Picture(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    private static void AssertScreen(string name, S5Session session)
    {
        var (pixels, palette) = Picture(name);
        session.StartTurn();
        var ours = session.Picture();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        Assert.Empty(S5Session.DacDifferencesGradient(pixels, palette, session.Screen.Dac, Buffer(session)));
    }
}
