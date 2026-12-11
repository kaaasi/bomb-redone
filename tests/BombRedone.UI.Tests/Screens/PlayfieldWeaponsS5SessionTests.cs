using BombRedone.Core.Round;
using BombRedone.Core.Turn;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// C8 weapons 2–18 of DOSBox session 5, blocks C and D (spur bilder-s5, docs/analyse/bildvergleich-s5.md section 4):
/// game A, round 1 (s5_36..s5_50 with the CRI videos s5_42, s5_44, s5_46, s5_48). Record 1 is "Player 2" (left, green),
/// record 2 "Player 1" (right, red). Pictures and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldWeaponsS5SessionTests
{
    /// <summary>
    /// RandSeed before O8:0984 from the gradient of s5_37 (background RND → Random(9) = 7, Rectangles); a new game: both
    /// records hold the Standard Incinerator, no start counters, no cheat yet. Player 1 begins; wind 21 →.
    /// </summary>
    internal static S5Round RoundA1() => new(0xA248AF77, [2, 1], [1, 1], [0, 0], 21, 2, []);

    /// <summary>The cheat with W, G and D in the turn of the player to move (s5_36: all weapons 999).</summary>
    internal static void Cheat(S5Session session) => session.Cheat(Scancode.W, Scancode.G, Scancode.D);

    /// <summary>The shots of round 1 in order (field n of the weapon bar = index n − 1), with the picture after each.</summary>
    internal static readonly (S4Shot Shot, string Picture)[] ShotsA1 =
    [
        (new S4Shot(2, 75, -1, 200, 1), "s5_37_c8-incinerator.png"),
        (new S4Shot(1, 75, 1, 200, 2), "s5_38_c8-mark-ii.png"),
        (new S4Shot(2, 75, -1, 300, 3), "s5_39_c8-20k-nuke.png"),
        (new S4Shot(1, 75, 1, 300, 4), "s5_41_c8-5m-nuke.png"),
        (new S4Shot(2, 75, -1, 300, 6), "s5_43_c8-cri-4d-danach.png"),
        (new S4Shot(1, 75, 1, 300, 8), "s5_45_c8-cri-8d-danach.png"),
        (new S4Shot(2, 75, -1, 300, 9), "s5_47_c8-cri-20nd-danach.png"),
        (new S4Shot(1, 75, 1, 300, 10), "s5_49_c8-cri-20d-danach.png"),
        (new S4Shot(2, 75, -1, 300, 11), "s5_50_c8-hand-grenade-unsicher.png"),
    ];

    /// <summary>
    /// s5_36..s5_50 in order: Player 1 cheats (W, G, D) and opens its tank info with key 2 (s5_36, the list is longer
    /// than the screen); then the shots of <see cref="ShotsA1"/>, Player 2 cheats in its first turn (the weapon bar of
    /// s5_37 still shows its stock without the cheat); the tank info of Player 1 after its 20 Kiloton Nuke (s5_40: 998).
    /// The hand grenade of s5_50 (README: impact not seen) is 75° ← 300 like the shots before.
    /// </summary>
    [GameDataFact]
    public void Shots_match_s5_36_to_s5_50()
    {
        var session = new S5Session(RoundA1());
        Cheat(session);
        session.OpenTankInfo(2);
        AssertScreen("s5_36_c-panzerinfo-nach-schummeln.png", session);
        session.CloseTankInfo();

        foreach (var (shot, picture) in ShotsA1)
        {
            if (shot is { Record: 1, Weapon: 2 })
                Cheat(session);
            session.Fire(shot);
            AssertScreen(picture, session);
            Assert.Equal([100, 100], session.Players.Select(p => p.Tank.Energy));
            if (shot.Weapon == 3)
            {
                Assert.Equal(998, session.Players[1].Tank.Stock[3]);
                session.OpenTankInfo(2);
                AssertScreen("s5_40_c8-panzerinfo-20k-998.png", session);
                session.CloseTankInfo();
            }
        }
    }

    /// <summary>
    /// s5_51 after the shots of round 1: Player 2 (record 1, CRI 20/D chosen) presses Ctrl+M; the Mass Kill query
    /// (U431:0A6F) over the turn screen. With Y and the next shot the round ends without a winner (s5_52: both 0 wins,
    /// score 0); the shot of the recording is not known, any does.
    /// </summary>
    [GameDataFact]
    public void Mass_kill_query_matches_s5_51_and_ends_the_round_after_the_next_shot()
    {
        var session = new S5Session(RoundA1());
        Cheat(session);
        foreach (var (shot, _) in ShotsA1)
        {
            if (shot is { Record: 1, Weapon: 2 })
                Cheat(session);
            session.Fire(shot);
        }

        Assert.Equal(1, session.ToMove);
        session.MassKill(() => AssertScreen("s5_51_d-mass-kill-abfrage.png", session));
        Assert.All(session.Players, p => Assert.False(p.Tank.Active));
        var points = session.FireToEnd(new S4Shot(1, 75, 1, 300, 10));
        Assert.Equal(RoundPointKind.End, points[^1]);
        Assert.DoesNotContain(RoundPointKind.DeathStart, points);
        Assert.Equal([100, 100], session.Players.Select(p => p.Tank.Energy));
    }

    /// <summary>
    /// The videos of the four Chain Reaction Inducers (s5_42, s5_44, s5_46, s5_48): each starts with the picture before
    /// the shot and its frames equal the screens of the remake in order, the last one included.
    /// </summary>
    [GameDataTheory]
    [InlineData(4, "s5_42_c8-cri-4d.avi")]
    [InlineData(5, "s5_44_c8-cri-8d.avi")]
    [InlineData(6, "s5_46_c8-cri-20nd.avi")]
    [InlineData(7, "s5_48_c8-cri-20d.avi")]
    public void Cri_videos_show_the_screens_of_the_remake(int index, string name)
    {
        var session = new S5Session(RoundA1());
        Cheat(session);
        for (var i = 0; i < index; i++)
        {
            if (ShotsA1[i].Shot is { Record: 1, Weapon: 2 })
                Cheat(session);
            session.Fire(ShotsA1[i].Shot);
        }

        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, ShotsA1[index].Shot);
        var video = S5Video.Read(PlayfieldSession.PicturePath(name));
        var matches = S5VideoMatch.Matches(screens, video);

        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(video.Count - 1, matches[^1].Video);
        PlayfieldVideoS5SessionTests.AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        Assert.True(matches.Count * 2 >= video.Count, $"{matches.Count} of {video.Count}");
    }

    /// <summary>
    /// Game A, round 3 (s5_62): RandSeed before O8:0984 from the gradient (Random(9) = 3, Circles); now Player 1 is
    /// record 1 (left, red DAC 20) and moves first; each record holds the weapon it fired last in round 2 (Player 1 the
    /// 20 Kiloton Nuke, red field 4 in s5_62; Player 2 the Hand Grenade); both cheated in round 1. The 20 Kiloton Nuke
    /// used up the shield of Player 1 in round 2; the rest of Player 2 is unknown (taken as 1000: no shot of round 3
    /// hits a tank, so the pictures do not bound it). Start counters: each player began one round.
    /// </summary>
    internal static S5Round RoundA3(int shieldOfPlayer2 = 797) =>
        new(0xFE2353D8, [1, 2], [3, 11], [1, 1], -44, 1, [1, 2], Shields: new Dictionary<int, int> { [1] = 0, [2] = shieldOfPlayer2 });

    /// <summary>The shots of round 3 up to the Explosive Dirt (all 75° with 200), with the picture after each.</summary>
    internal static readonly (S4Shot Shot, string Picture)[] ShotsA3 =
    [
        (new S4Shot(1, 75, 1, 200, 12), "s5_64_c8-sonic-danach.png"),
        (new S4Shot(2, 75, -1, 200, 13), "s5_65_c8-ball-o-dirt.png"),
        (new S4Shot(1, 75, 1, 200, 14), "s5_66_c8-ball-o-dirt-ii.png"),
        (new S4Shot(2, 75, -1, 200, 15), "s5_67_c8-compressed-dirt.png"),
        (new S4Shot(1, 75, 1, 200, 16), "s5_68_c8-super-compressed.png"),
        (new S4Shot(2, 75, -1, 200, 17), "s5_70_c8-explosive-dirt.png"),
    ];

    /// <summary>
    /// s5_62..s5_70 in order: round start; Sonic Blaster, Ball o Dirt, Ball o Dirt Mark II, Ball o Compressed Dirt, Ball
    /// o Super-Compressed Dirt; Player 2 chooses the Explosive Dirt (s5_69) and fires it (s5_70).
    /// </summary>
    [GameDataFact]
    public void Shots_match_s5_62_to_s5_70()
    {
        var session = new S5Session(RoundA3());
        AssertScreen("s5_62_c-r3-spielfeld.png", session);
        foreach (var (shot, picture) in ShotsA3)
        {
            if (shot.Weapon == 17)
            {
                session.Aim(shot);
                AssertScreen("s5_69_c8-explosive-dirt-vor.png", session);
            }

            session.Fire(shot);
            AssertScreen(picture, session);
            Assert.Equal([100, 100], session.Players.Select(p => p.Tank.Energy));
        }
    }

    /// <summary>The video of the Sonic Blaster (s5_63): frames equal the screens of the remake in order, the last included.</summary>
    [GameDataFact]
    public void Sonic_video_shows_the_screens_of_the_remake()
    {
        var session = new S5Session(RoundA3());
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, ShotsA3[0].Shot);
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_63_c8-sonic.avi"));
        var matches = S5VideoMatch.Matches(screens, video);

        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(video.Count - 1, matches[^1].Video);
        PlayfieldVideoS5SessionTests.AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        Assert.True(matches.Count * 2 >= video.Count, $"{matches.Count} of {video.Count}");
    }

    private static void AssertScreen(string name, S5Session session)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));
        session.StartTurn();
        var ours = session.Picture();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        var buffer = session.Field.Rotation(0).Buffer ?? throw new InvalidOperationException("Gradient without rotation.");
        Assert.Empty(S5Session.DacDifferencesGradient(pixels, palette, session.Screen.Dac, buffer));
    }
}
