using BombRedone.Core.Shot;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// C9 laser and C10 MIRV of DOSBox session 5, blocks C and D, in game A round 3 after the shots of C8 (s5_71..s5_80; spur
/// bilder-s5, docs/analyse/bildvergleich-s5.md section 5). Record 1 is "Player 1" (left), record 2 "Player 2" (right).
/// Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldLaserMirvS5SessionTests
{
    private const int TurnLaser = 5;
    private static readonly S4Shot LaserLow = new(1, 15, 1, 200, TurnLaser);
    private static readonly S4Shot LaserRest = new(1, 15, 1, 799, TurnLaser);
    private static readonly S4Shot Mirv = new(2, 75, -1, 200, 7);

    /// <summary>
    /// s5_71..s5_80 in the order they were taken: Player 1 aims the laser 15° → 200 (s5_71); during its charge picture the
    /// beam colour 254 passes (63, 45, 0) (s5_72: only the spark at the barrel); the ball of dirt slides (s5_73, turn of
    /// Player 2). Player 2 fires the MIRV 75° ← 200 with Random and Impact (dialog pages s5_76, s5_77; s5_78). Player 1 fires
    /// the rest of the laser (799) through the terrain onto Player 2 (s5_74 during the landslide after the beam, s5_75:
    /// Men 54). Player 2 fires the MIRV Horizontal (s5_79, s5_80).
    /// </summary>
    [GameDataFact]
    public void Laser_and_mirv_match_s5_71_to_s5_80()
    {
        var session = new S5Session(PlayfieldWeaponsS5SessionTests.RoundA3());
        foreach (var (shot, _) in PlayfieldWeaponsS5SessionTests.ShotsA3)
            session.Fire(shot);

        session.Aim(LaserLow);
        AssertScreen("s5_71_c9-laser-vor.png", session);
        var spark = Picture("s5_72_c9-laser-funke.png");
        var sparkShown = false;
        session.Fire(LaserLow, _ => sparkShown |= Equal(spark, session));
        Assert.True(sparkShown);
        AssertScreen("s5_73_c9-erdkugel-rutscht.png", session);
        Assert.Equal(799, session.Players[0].Tank.Stock[TurnLaser]);

        session.NextMirv = (0, 0, page =>
            AssertScreen(page == 1 ? "s5_76_c10-mirv-setup.png" : "s5_77_c10-mirv-detonations.png", session, false));
        session.Fire(Mirv);
        AssertScreen("s5_78_c10-mirv-random-impact.png", session);

        // s5_74: the beam has gone; the landslide after it (Crumble 75 %) is under way. Every column the landslide does not
        // touch equals the remake, the others lie between before and after.
        var beam = Picture("s5_74_c9-laser-durch-gelaende.png");
        byte[]? crater = null, landslide = null;
        session.Aim(LaserRest);
        session.Fire(LaserRest, frame =>
        {
            if (frame == ShotFrame.Crater)
                crater = session.Picture();
            else if (frame == ShotFrame.Landslide && landslide is null)
            {
                landslide = session.Picture();
                Assert.Empty(S5Session.DacDifferencesGradient(beam.Pixels, beam.Palette, session.Screen.Dac, Buffer(session)));
            }
        });
        Assert.NotNull(crater);
        Assert.NotNull(landslide);
        var columns = Enumerable.Range(0, 320)
            .Where(x => Enumerable.Range(0, 200).Any(y => crater[y * 320 + x] != landslide[y * 320 + x])).ToHashSet();
        Assert.NotEmpty(columns);
        Assert.DoesNotContain(Enumerable.Range(0, 64000), i => !columns.Contains(i % 320) && beam.Pixels[i] != landslide[i]);
        AssertScreen("s5_75_c9-laser-treffer-mit-schild.png", session);
        Assert.Equal((100, 54), (session.Players[0].Tank.Energy, session.Players[1].Tank.Energy));

        session.NextMirv = (1, 0, page =>
        {
            if (page == 1)
                AssertScreen("s5_79_c10-mirv-auswahl-horizontal.png", session, false);
        });
        session.Fire(Mirv);

        // s5_80: one pixel of "Direction" in the header (227, 3) is black in the original: a part of the MIRV that ends
        // above the field is taken back from the background buffer (O4:2D0D–2E3A); Core writes it into its buffer, the UI
        // takes only the field from Core (report section 5, open finding, decision pending).
        var (pixels, palette) = Picture("s5_80_c10-mirv-horizontal-impact.png");
        session.StartTurn();
        var ours = session.Picture();
        Assert.Equal([3 * 320 + 227], Enumerable.Range(0, 64000).Where(i => pixels[i] != ours[i]));
        Assert.Equal((0, PlayfieldScreen.HeaderColor), (pixels[3 * 320 + 227], ours[3 * 320 + 227]));
        Assert.Empty(S5Session.DacDifferencesGradient(pixels, palette, session.Screen.Dac, Buffer(session)));
    }

    /// <summary>
    /// The shield Player 2 kept from rounds 1 and 2 is unknown; the laser of s5_75 fixes it: 281 steps of the beam at the
    /// tank take 3 each, Men 100 → 54 leaves 843 − 46 = 797.
    /// </summary>
    [GameDataTheory]
    [InlineData(796, 53)]
    [InlineData(797, 54)]
    [InlineData(798, 55)]
    public void The_laser_of_s5_75_fixes_the_shield_of_Player_2(int shield, int men)
    {
        var session = new S5Session(PlayfieldWeaponsS5SessionTests.RoundA3(shield));
        foreach (var (shot, _) in PlayfieldWeaponsS5SessionTests.ShotsA3)
            session.Fire(shot);
        session.Fire(LaserLow);
        session.NextMirv = (0, 0, null);
        session.Fire(Mirv);
        session.Fire(LaserRest);
        Assert.Equal(men, session.Players[1].Tank.Energy);
    }

    /// <summary>
    /// s5_81..s5_90 follow shots that were not recorded (README: bomb_088–094, two CRI 8/D fired by mistake instead of the
    /// MIRV); the field is not reproducible. The dialog itself is: its box (100..220 × 65..135) with the chosen pattern or
    /// detonation marked equals the pictures.
    /// </summary>
    [GameDataTheory]
    [InlineData("s5_81_c10-mirv-auswahl-vertical.png", 2, 0, 1)]
    [InlineData("s5_83_c10-mirv-auswahl-4way-plus.png", 3, 0, 1)]
    [InlineData("s5_85_c10-mirv-auswahl-4way-x.png", 4, 0, 1)]
    [InlineData("s5_87_c10-mirv-simultaneous.png", 0, 1, 2)]
    [InlineData("s5_89_c10-mirv-none.png", 0, 2, 2)]
    public void Mirv_dialog_matches_the_box_of_the_picture(string name, int pattern, int detonation, int shownPage)
    {
        var session = new S5Session(PlayfieldWeaponsS5SessionTests.RoundA3());
        foreach (var (shot, _) in PlayfieldWeaponsS5SessionTests.ShotsA3)
            session.Fire(shot);
        session.Fire(LaserLow);

        var (pixels, palette) = Picture(name);
        var checkedPage = false;
        session.NextMirv = (pattern, detonation, page =>
        {
            if (page != shownPage)
                return;
            checkedPage = true;
            var ours = session.Picture();
            for (var y = 65; y <= 135; y++)
            {
                for (var x = 100; x <= 220; x++)
                    Assert.True(pixels[y * 320 + x] == ours[y * 320 + x], $"({x}, {y})");
            }

            for (var c = 130; c <= 134; c++)
                Assert.Equal(palette.AsSpan(3 * c, 3).ToArray(), PlayfieldSession.Rgb8(session.Screen.Dac.Slice(3 * c, 3)));
        });
        session.Fire(Mirv);
        Assert.True(checkedPage);
    }

    private static bool Equal((byte[] Pixels, byte[] Palette) picture, S5Session session) =>
        picture.Pixels.AsSpan().SequenceEqual(session.Picture())
        && S5Session.DacDifferencesGradient(picture.Pixels, picture.Palette, session.Screen.Dac, Buffer(session)).Count == 0;

    private static byte[] Buffer(S5Session session) =>
        session.Field.Rotation(0).Buffer ?? throw new InvalidOperationException("Gradient without rotation.");

    private static (byte[] Pixels, byte[] Palette) Picture(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    /// <param name="turnStart">Start the turn first (false inside the MIRV dialog, which runs after the turn).</param>
    private static void AssertScreen(string name, S5Session session, bool turnStart = true)
    {
        var (pixels, palette) = Picture(name);
        if (turnStart)
            session.StartTurn();
        var ours = session.Picture();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        Assert.Empty(S5Session.DacDifferencesGradient(pixels, palette, session.Screen.Dac, Buffer(session)));
    }
}
