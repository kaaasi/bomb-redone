using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Block D of DOSBox session 7 (mouse; spur abgleich-s7, docs/analyse/bildvergleich-s7.md section 4): the saved game
/// s7-5-maus-vorlauf loaded (Player 1 mouse with Herb's Guide 5, Player 2 keyboard), one round. The mouse cursor of the
/// recording (11 × 16, black and white, top left = hot spot) is not part of the screen; the clicks go to its top left
/// pixel in the picture before. Pictures and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldMouseS7SessionTests(ITestOutputHelper output)
{
    private static SaveImage Save() => S7Saves.Load("s7-5-maus-vorlauf.TWS");

    /// <summary>Game 12: RandSeed A9BBFF56 (s7_87), Player 1 left, Player 2 right, wind 60 ←, Player 1 first.</summary>
    internal static S5Round Round(SaveImage save) =>
        S7Saves.Round(save.Records, S7Saves.Options(save.Globals), 0xA9BBFF56, [1, 2], -60, 1);

    private static readonly S4Shot P2LeadBall = new(2, 75, -1, 200, 0);

    /// <summary>
    /// Player 1 before shot 1: a left click on field 2 of the weapon bar (previous weapon: Incinerator → Lead Ball) and on
    /// the H field (Herb on), as s7_88 shows (Lead Ball, Herb on). The clicks themselves were not recorded.
    /// </summary>
    private static void ChooseLeadBallAndHerb(S5Session session)
    {
        session.Click(WeaponBar.FieldLeft(1) + 2, 22);
        session.Click(WeaponBar.FieldLeft(18) + 2, 22);
        Assert.Equal((0, 1), (session.Players[0].Tank.Weapon, session.Players[0].Tank.Guidance));
    }

    /// <summary>
    /// s7_86..s7_96 (shot 1): status 11 of 20 after loading, the round start, Lead Ball and Herb chosen, the click on the
    /// name in the header (158, 3; colour 20 = record 1) opens the tank info of Player 1 (R3-G2, s7_90 pixel-identical), a
    /// click closes it, both buttons fire, the bar "Please click on target" (s7_91), the click on Player 2 (280, 94;
    /// colour 21) sets target 2 (s7_93 shows a screen of the flight), s7_96 after the shot. All pixel-identical outside
    /// the cursor.
    /// </summary>
    [GameDataFact]
    public void Shot_1_with_the_mouse_matches_s7_86_to_s7_96()
    {
        var save = Save();
        S7Pictures.AssertStatus("s7_86_d-laden-wertung.png", save.Records.InOrder.Select(r => r.Account), 11, 20, (160, 100), output);
        var session = new S5Session(Round(save));
        AssertWithCursor("s7_87_d-runde-start.png", session, (160, 100));
        ChooseLeadBallAndHerb(session);
        AssertWithCursor("s7_88_d-vor-schuss1.png", session, (100, 21));
        AssertWithCursor("s7_89_d-zeiger-auf-name.png", session, (158, 3));
        session.Click(158, 3);
        AssertWithCursor("s7_90_d-panel-nach-namensklick.png", session, null);
        session.CloseTankInfoByClick();
        var flight = new List<byte[]>();
        session.TurnMouse(280, 94, () =>
        {
            AssertWithCursor("s7_91_d-zielabfrage-1.png", session, (97, 0));
            AssertWithCursor("s7_92_d-zeiger-auf-panzer.png", session, (280, 94));
        });
        Assert.Equal(2, session.Players[0].Tank.GuidanceTarget);
        session.Continue(p => p.Kind == RoundPointKind.TurnStart, _ => flight.Add(session.Field.Screen.Pixels.ToArray()));
        AssertOneOf("s7_93_d-nach-panzerklick.png", flight, (280, 94));
        AssertWithCursor("s7_96_d-nach-schuss1.png", session, null);
    }

    /// <summary>
    /// s7_97..s7_106 (shots 2 and 3): Player 2 fires the Lead Ball 75° ← 200; Player 1's second click on the header name
    /// (161, 3; colour 20) shows no tank info in s7_101 (#317 "unsicher"): the remake opens it as well, but s7_101 equals
    /// the screen after the window is closed again – the press lasted over the next poll of O9:0875, which closes the
    /// window at once (O9:0040 waits for any button). The click on "Player 1" in the mouse bar (61, 4; colour 20 of the
    /// text) sets target 1, the shooter itself (#317 "Ziel nicht ablesbar"; O9:0CE4 takes any live player's colour, the own
    /// included); s7_104 is a screen of that flight and s7_106 the turn of Player 2 after it.
    /// </summary>
    [GameDataFact]
    public void Shots_2_and_3_match_s7_97_to_s7_106()
    {
        var session = ShotOne();
        session.Aim(P2LeadBall);
        AssertWithCursor("s7_97_d-vor-schuss2.png", session, null);
        session.Fire(P2LeadBall);
        AssertWithCursor("s7_99_d-vor-schuss3.png", session, (280, 94));
        AssertWithCursor("s7_100_d-s3-zeiger-auf-name.png", session, (161, 3));
        session.Click(161, 3);
        Assert.True(session.View.WindowOpen);
        session.CloseTankInfoByClick();
        AssertWithCursor("s7_101_d-s3-nach-namensklick.png", session, (161, 3));
        var flight = new List<byte[]>();
        session.TurnMouse(61, 4, () =>
        {
            AssertWithCursor("s7_102_d-zielabfrage-3.png", session, (159, 99));
            AssertWithCursor("s7_103_d-zeiger-auf-leistenname.png", session, (61, 4));
        });
        Assert.Equal(1, session.Players[0].Tank.GuidanceTarget);
        session.Continue(p => p.Kind == RoundPointKind.TurnStart, _ => flight.Add(session.Field.Screen.Pixels.ToArray()));
        AssertOneOf("s7_104_d-nach-leistenklick.png", flight, (61, 4));
        AssertWithCursor("s7_106_d-nach-schuss3.png", session, null);
    }

    /// <summary>
    /// The videos: s7_94/s7_95 (shot 1 with the click on the name, the tank info, the target bar and the flight towards
    /// Player 2), s7_98 (Lead Ball of Player 2; the ball flies above the field, only its marks move), s7_105 (shot 3,
    /// target the shooter). Frames equal remake screens of the round loop in order; the clicks, the tank info and the bar
    /// before the shot have no remake screen here (s7_94 frames 0..1169) and the cursor that stays at (280, 94) after the
    /// click on Player 2 is left out.
    /// </summary>
    [GameDataFact]
    public void Videos_of_the_round()
    {
        var session = new S5Session(Round(Save()));
        ChooseLeadBallAndHerb(session);
        session.Click(158, 3);
        session.CloseTankInfoByClick();
        session.TurnMouse(280, 94);
        var (screens, points) = Recorded(session);
        var t1 = S7Pictures.Video("s7_94_d-schuss1-maus-t1.avi", screens, output, (280, 94));
        var t2 = S7Pictures.Video("s7_95_d-schuss1-maus-t2.avi", screens, output, (280, 94));
        Assert.Equal(0, t1.Matches[0].Remake);
        Assert.True(t1.Matches.Count >= 704, $"{t1.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(t1.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        Assert.Equal(t2.Frames, t2.Matches.Count);
        Assert.Equal(S5VideoMatch.FirstEqual(screens, PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.AfterShot) - 1), t2.Matches[^1].Remake);

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, P2LeadBall);
        var v = S7Pictures.Video("s7_98_d-schuss2.avi", screens, output, (280, 94));
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
        Assert.InRange(v.Matches[^1].Remake, PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.AfterShot) - 1, screens.Count - 1);
        Assert.True(v.Matches.Count >= 240, $"{v.Matches.Count} matches");

        session.Click(161, 3);
        session.CloseTankInfoByClick();
        session.TurnMouse(61, 4);
        (screens, points) = Recorded(session);
        v = S7Pictures.Video("s7_105_d-schuss3-maus-name.avi", screens, output);
        Assert.Equal(0, v.Matches[0].Remake);
        Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
        Assert.True(v.Matches.Count >= 872, $"{v.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
    }

    /// <summary>
    /// #317 "Ziel des Leistenklicks nicht ablesbar": the flight of s7_105 tells it. With target 1 (the shooter, colour 20
    /// of "Player 1" in the bar) the video ends on the last remake screen; with target 2 (Player 2) the Herb flight bends
    /// elsewhere and the frames after the bend have no partner.
    /// </summary>
    [GameDataFact]
    public void The_bar_click_of_shot_3_targets_the_shooter()
    {
        var session = ShotOne();
        session.Fire(P2LeadBall);
        session.Click(161, 3);
        session.CloseTankInfoByClick();
        session.TurnMouse(280, 94);
        Assert.Equal(2, session.Players[0].Tank.GuidanceTarget);
        var (screens, _) = Recorded(session);
        var v = S7Pictures.Video("s7_105_d-schuss3-maus-name.avi", screens, output);
        Assert.NotEqual(v.Frames - 1, v.Matches[^1].Video);
        Assert.True(v.Matches.Count < 872, $"{v.Matches.Count} matches");
    }

    private static S5Session ShotOne()
    {
        var session = new S5Session(Round(Save()));
        ChooseLeadBallAndHerb(session);
        session.Click(158, 3);
        session.CloseTankInfoByClick();
        session.TurnMouse(280, 94);
        session.ToNextTurn();
        return session;
    }

    /// <summary>The round loop after a turn with the screens at every frame point and point of the loop (0 = before).</summary>
    private static (List<byte[]> Screens, List<(int Screen, RoundPoint Point)> Points) Recorded(S5Session session)
    {
        var screens = new List<byte[]> { session.Field.Screen.Pixels.ToArray() };
        var points = new List<(int, RoundPoint)>();
        session.Continue(p =>
        {
            screens.Add(session.Field.Screen.Pixels.ToArray());
            points.Add((screens.Count - 1, p));
            return p.Kind is RoundPointKind.TurnStart or RoundPointKind.End;
        }, _ => screens.Add(session.Field.Screen.Pixels.ToArray()));
        return (screens, points);
    }

    /// <summary>The screen of the turn now equals the picture outside the cursor box (11 × 16 at <paramref name="cursor"/>).</summary>
    private void AssertWithCursor(string name, S5Session session, (int X, int Y)? cursor)
    {
        session.StartTurn();
        var (pixels, palette) = S7Pictures.Read(name);
        AssertOutsideCursor(name, pixels, session.Picture(), cursor);
        Assert.Empty(S5Session.DacDifferencesStars(pixels, palette, session.Screen.Dac));
    }

    /// <summary>
    /// The picture was taken during the flight: it equals a screen of the flight outside the cursor box except the moving
    /// shot itself – the picture caught it between two frame points of Core (point colour 19, trail 99, marks 13 on the
    /// frame, background 0), at most 12 pixels.
    /// </summary>
    private void AssertOneOf(string name, List<byte[]> screens, (int X, int Y)? cursor)
    {
        var (pixels, _) = S7Pictures.Read(name);
        var counts = screens.Select(s => Outside(pixels, s, cursor).Count).ToList();
        var best = counts.IndexOf(counts.Min());
        var diff = Outside(pixels, screens[best], cursor);
        output.WriteLine($"{name}: best of {screens.Count} flight screens {counts.Min()} pixels at screen {best}: " +
            string.Join(" ", diff.Select(d => $"{d} {pixels[d.Y * 320 + d.X]}/{screens[best][d.Y * 320 + d.X]}")));
        Assert.InRange(diff.Count, 0, 12);
        Assert.All(diff, d => Assert.Contains(pixels[d.Y * 320 + d.X], new byte[] { 0, 13, 19, 99 }));
        Assert.All(diff, d => Assert.Contains(screens[best][d.Y * 320 + d.X], new byte[] { 0, 13, 19, 99 }));
    }

    private void AssertOutsideCursor(string name, byte[] pixels, byte[] ours, (int X, int Y)? cursor)
    {
        var diff = Outside(pixels, ours, cursor);
        output.WriteLine($"{name}: {diff.Count} pixels outside the cursor " + string.Join(" ", diff.Take(10)));
        Assert.Empty(diff);
    }

    private static List<(int X, int Y)> Outside(byte[] pixels, byte[] ours, (int X, int Y)? cursor)
    {
        var (cx, cy) = cursor ?? (-100, -100);
        return [.. Enumerable.Range(0, pixels.Length)
            .Where(i => pixels[i] != ours[i] && !(i % 320 - cx is >= 0 and < 11 && i / 320 - cy is >= 0 and < 16))
            .Select(i => (i % 320, i / 320))];
    }
}
