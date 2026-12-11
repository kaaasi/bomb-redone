using BombRedone.Core.Round;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Videos of DOSBox session 5, blocks C and D (ZMBV, <see cref="S5Video"/>) against the screens the remake passes
/// through while it plays the same turn (spur bilder-s5, docs/analyse/bildvergleich-s5.md): C6 s5_60, C7 s5_106, s5_108,
/// s5_111. The remake reports a screen at each frame point of Core (ShotFrame) and at each point of the round loop; a
/// video frame is either equal to one of them (in order) or taken while the original drew between two of them.
/// Videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldVideoS5SessionTests
{
    /// <summary>The first (and last) frames of the videos are the still pictures taken before (and after) them.</summary>
    [GameDataTheory]
    [InlineData("s5_60_c6-20k-nuke-neben-p1.avi", "s5_59_c6-20k-nuke-vor.png", null)]
    [InlineData("s5_106_c7-p4-schuss-unter-sich.avi", "s5_105_c7-p4-vor.png", null)]
    [InlineData("s5_108_c7-p5-erdrutsch.avi", "s5_107_c7-p5-vor.png", "s5_109_c7-p5-danach.png")]
    [InlineData("s5_111_c7-hoechste-kraft-huegel.avi", "s5_110_c7-hoechste-kraft-vor.png", null)]
    public void The_videos_start_with_the_picture_before(string video, string before, string? after)
    {
        var frames = S5Video.Read(PlayfieldSession.PicturePath(video));
        Assert.Equal(Picture(before), frames[0].Pixels);
        if (after is not null)
            Assert.Equal(Picture(after), frames[^1].Pixels);
    }

    /// <summary>
    /// s5_106: Player 4 fires the Incinerator under itself and dies. All 762 video frames but 26 equal remake screens in
    /// order, from the picture before the shot through flight, crater and the death picture of Player 4 to its end.
    /// </summary>
    [GameDataFact]
    public void Video_s5_106_shows_the_screens_of_the_remake()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round());
        var (screens, points) = Record(session, new S4Shot(1, 88, 1, 100, 1));
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_106_c7-p4-schuss-unter-sich.avi"));
        var matches = S5VideoMatch.Matches(screens, video);

        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(video.Count - 1, matches[^1].Video);
        Assert.True(matches.Count >= 736, $"{matches.Count} matches");
        AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        AssertDeathShown(matches, points, 1);
    }

    /// <summary>
    /// s5_108: Player 5 fires under itself, the slope slides, Player 5 and Player 10 die (records 2 and 3); the video
    /// ends with the turn start of Player 9 (s5_109). The death pictures draw between the frame points of Core, so fewer
    /// video frames have a partner; each phase is shown.
    /// </summary>
    [GameDataFact]
    public void Video_s5_108_shows_the_screens_of_the_remake()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round());
        session.Fire(new S4Shot(1, 88, 1, 100, 1));
        var (screens, points) = Record(session, new S4Shot(2, 88, 1, 100, 1));
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_108_c7-p5-erdrutsch.avi"));
        var matches = S5VideoMatch.Matches(screens, video);

        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(video.Count - 1, matches[^1].Video);
        Assert.True(matches.Count >= 465, $"{matches.Count} matches");
        AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        AssertDeathShown(matches, points, 2);
        AssertDeathShown(matches, points, 3);
    }

    /// <summary>
    /// s5_111: Player 9 fires with the highest power into the hill; the plateau slides, Player 3, Player 8 and Player 7
    /// die. The video ends during the death picture of Player 7 (s5_112, see
    /// <see cref="PlayfieldLandslideS5SessionTests.The_landslide_of_the_highest_power_matches_s5_112"/>).
    /// </summary>
    [GameDataFact]
    public void Video_s5_111_shows_the_screens_of_the_remake()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round());
        session.Fire(new S4Shot(1, 88, 1, 100, 1));
        session.Fire(new S4Shot(2, 88, 1, 100, 1));
        var (screens, points) = Record(session, new S4Shot(4, 10, 1, 920, 1));
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_111_c7-hoechste-kraft-huegel.avi"));
        var matches = S5VideoMatch.Matches(screens, video);

        Assert.Equal((0, 0), matches[0]);
        Assert.True(matches.Count >= 348, $"{matches.Count} matches");
        AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        AssertDeathShown(matches, points, 5);
        AssertDeathShown(matches, points, 6);
        var start = Point(points, RoundPointKind.DeathStart, 7);
        Assert.InRange(matches[^1].Remake, start, Point(points, RoundPointKind.Death, 7));
    }

    /// <summary>
    /// s5_60: Player 1 fires the 20 Kiloton Nuke beside itself and dies. Flight, explosion and the death picture equal
    /// the remake only with a shield of at least 601 left from round 1 (below, the Random:Real of the repulser probe
    /// in Damage.Apply shift RandSeed and Random(7) picks another picture); with 808 (the upper bound, s5_61) as well.
    /// The field after the death picture (Crumble, falling; video frame 435) is not reached: residual gap, report
    /// section 2.
    /// </summary>
    [GameDataTheory]
    [InlineData(600, false)]
    [InlineData(601, true)]
    [InlineData(808, true)]
    public void Video_s5_60_shows_the_death_picture_for_a_shield_of_601_to_808(int shield, bool shown)
    {
        var session = new S5Session(PlayfieldCraterS5SessionTests.Round(shield));
        PlayfieldCraterS5SessionTests.ShotsUpToS5_59(session);
        var (screens, points) = Record(session, new S4Shot(2, 88, -1, 100, 3));
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_60_c6-20k-nuke-neben-p1.avi"));
        var matches = S5VideoMatch.Matches(screens, video);

        Assert.Equal((0, 0), matches[0]);
        AssertShown(matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        var death = Point(points, RoundPointKind.Death, 2);
        Assert.Equal(shown, matches[^1].Remake == death - 1);
        if (shown)
            Assert.True(matches.Count >= 343, $"{matches.Count} matches");
    }

    /// <summary>
    /// s5_113 (D12): after the landslide (s5_112) the death loop ends, Player 2 (record 8, Men 89) presses Ctrl+M and Y,
    /// aims 12° ← 200 (first frame) and fires; the shot leaves the field to the left, the round ends without deaths and
    /// the status screen follows (s5_114). Video frames before the status screen equal remake screens in order up to the
    /// end of the round.
    /// </summary>
    [GameDataFact]
    public void Video_s5_113_shows_the_shot_after_the_mass_kill_and_the_status()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round());
        session.Fire(new S4Shot(1, 88, 1, 100, 1));
        session.Fire(new S4Shot(2, 88, 1, 100, 1));
        session.Fire(new S4Shot(4, 10, 1, 920, 1));
        var shot = new S4Shot(8, 12, -1, 200, 1);
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_113_d12-mass-kill-1.avi"));
        session.MassKill();
        session.Aim(shot);
        Assert.Equal(video[0].Pixels, session.Picture());

        var (screens, points) = Record(session, shot);
        Assert.Equal([RoundPointKind.Turn, RoundPointKind.AfterShot, RoundPointKind.End], points.Select(p => p.Point.Kind));
        var status = Enumerable.Range(0, video.Count).First(v => video[v].Pixels[0] != video[0].Pixels[0]);
        var field = video.Take(status).ToList();
        var matches = S5VideoMatch.Matches(screens, field);
        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(status - 1, matches[^1].Video);
        Assert.Single(S5VideoMatch.Matches([screens[^1]], [field[^1]]));
        Assert.Equal(Picture("s5_114_d12-wertung-mit-toten.png"), video[^1].Pixels);
    }

    /// <summary>
    /// s5_116, s5_117 (D12): game B, round 2. The first frame is the turn start of Player 3 (seed from its gradient);
    /// Player 3 presses Ctrl+M and Y and fires 90° → 200, the round ends; frames before the status screen equal remake
    /// screens in order up to the end of the round, s5_117 shows only the status screen (s5_118).
    /// </summary>
    [GameDataFact]
    public void Videos_s5_116_and_s5_117_show_round_2_of_game_B()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round2());
        var video = S5Video.Read(PlayfieldSession.PicturePath("s5_116_d12-mass-kill-2a.avi"));
        session.StartTurn();
        Assert.Equal(video[0].Pixels, session.Picture());
        session.MassKill();

        var (screens, points) = Record(session, PlayfieldLandslideS5SessionTests.ShotB2);
        Assert.Equal([RoundPointKind.Turn, RoundPointKind.AfterShot, RoundPointKind.End], points.Select(p => p.Point.Kind));
        var status = Enumerable.Range(0, video.Count).First(v => video[v].Pixels[0] != video[0].Pixels[0]);
        var matches = S5VideoMatch.Matches(screens, video.Take(status).ToList());
        Assert.Equal((0, 0), matches[0]);
        Assert.Equal(status - 1, matches[^1].Video);
        Assert.Single(S5VideoMatch.Matches([screens[^1]], [video[status - 1]]));
        Assert.True(matches.Count >= 115, $"{matches.Count} matches");

        var statusPicture = Picture("s5_118_d12-status-spiel-2.png");
        var after = S5Video.Read(PlayfieldSession.PicturePath("s5_117_d12-mass-kill-2b.avi"));
        Assert.All(after, f => Assert.Equal(statusPicture.AsSpan(0, 320 * 90).ToArray(), f.Pixels.AsSpan(0, 320 * 90).ToArray()));
        Assert.Equal(statusPicture, after[^1].Pixels);
    }

    /// <summary>
    /// Aims, fires and plays the round loop to the next turn start or the end of the round; the screens at every frame
    /// point and every point of the round loop (screen 0 = before the shot) and the index of each point.
    /// </summary>
    internal static (List<byte[]> Screens, List<(int Screen, RoundPoint Point)> Points) Record(S5Session session, S4Shot shot)
    {
        session.Aim(shot);
        var screens = new List<byte[]> { session.Field.Screen.Pixels.ToArray() };
        var points = new List<(int, RoundPoint)>();
        session.FireUntil(shot, p =>
        {
            screens.Add(session.Field.Screen.Pixels.ToArray());
            points.Add((screens.Count - 1, p));
            return p.Kind is RoundPointKind.TurnStart or RoundPointKind.End;
        }, _ => screens.Add(session.Field.Screen.Pixels.ToArray()));
        return (screens, points);
    }

    internal static int Point(List<(int Screen, RoundPoint Point)> points, RoundPointKind kind, int player = 0) =>
        points.Single(p => p.Point.Kind == kind && p.Point.Player == player).Screen;

    /// <summary>Some video frame equals a remake screen strictly between the two points (e.g. the flight).</summary>
    internal static void AssertShown(List<(int Video, int Remake)> matches, List<(int Screen, RoundPoint Point)> points,
        RoundPointKind from, RoundPointKind to)
    {
        var (a, b) = (Point(points, from), Point(points, to));
        Assert.Contains(matches, m => m.Remake > a && m.Remake < b);
    }

    /// <summary>The death picture of the record is shown: a match between its DeathStart and its Death.</summary>
    internal static void AssertDeathShown(List<(int Video, int Remake)> matches, List<(int Screen, RoundPoint Point)> points,
        int record)
    {
        var (a, b) = (Point(points, RoundPointKind.DeathStart, record), Point(points, RoundPointKind.Death, record));
        Assert.Contains(matches, m => m.Remake > a && m.Remake < b);
    }

    private static byte[] Picture(string name) => PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name)).Pixels;
}
