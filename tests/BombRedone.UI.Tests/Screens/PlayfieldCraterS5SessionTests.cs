using BombRedone.Core.Round;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// C6 craters of DOSBox session 5, blocks C and D (round 2 of game A, pictures s5_53..s5_59; spur bilder-s5,
/// docs/analyse/bildvergleich-s5.md section 2): whole screen and DAC after each step of the turns as the players made them.
/// Record 1 is "Player 2" (left, green), record 2 "Player 1" (right, red).
/// </summary>
public sealed class PlayfieldCraterS5SessionTests
{
    /// <summary>
    /// RandSeed before O8:0984 from the stars of s5_53 (background RND → Random(9) = 1, Stars with 701 stars) and the field;
    /// both players used the cheat W, G, D in round 1 (all weapons 999, Player 2 shot all of them). Player 2 still holds
    /// CRI 20/D (index 10) from round 1, Player 1 the Incinerator. Start counters: Player 1 began round 1.
    /// </summary>
    internal static S5Round Round(int shieldOfPlayer1 = 700) =>
        new(0x9809F9FE, [2, 1], [10, 1], [0, 1], 12, 1, [1, 2], Shields: new Dictionary<int, int> { [1] = shieldOfPlayer1 });

    /// <summary>The five shots up to s5_54: Player 2 Incinerator 45° → with 200, 300, 400; Player 1 45° and 60° ← with 300.</summary>
    private static void ShotsUpToS5_54(S5Session session, int secondPower = 300, int thirdPower = 400)
    {
        session.Fire(new S4Shot(1, 45, 1, 200, 1));
        session.Fire(new S4Shot(2, 45, -1, 300, 1));
        session.Fire(new S4Shot(1, 45, 1, secondPower, 1));
        session.Fire(new S4Shot(2, 60, -1, 300, 1));
        session.Fire(new S4Shot(1, 45, 1, thirdPower, 1));
    }

    /// <summary>All shots before the 20 Kiloton Nuke of Player 1 (s5_59), as in <see cref="Shots_match_s5_54_to_s5_59"/>.</summary>
    internal static void ShotsUpToS5_59(S5Session session)
    {
        ShotsUpToS5_54(session);
        session.Fire(new S4Shot(2, 70, -1, 300, 1));
        session.Fire(new S4Shot(1, 70, 1, 300, 1));
        session.Fire(new S4Shot(2, 88, -1, 100, 1));
        session.Fire(new S4Shot(1, 88, 1, 100, 11));
    }

    [GameDataFact]
    public void Round_start_matches_s5_53()
    {
        var session = new S5Session(Round());
        session.StartTurn();
        AssertScreen("s5_53_c6-r2-spielfeld.png", session);
    }

    /// <summary>
    /// s5_54..s5_59 in order: the shots of <see cref="ShotsUpToS5_54"/>; Player 1 70° ← 300, Player 2 70° → 300 (crater
    /// beside itself, s5_55); Player 1 aims 88° ← 100 (s5_56) and fires the Incinerator beside itself (s5_57: Men 100, the
    /// shield takes it); Player 2 fires the Hand Grenade 88° → 100 beside itself (s5_58); Player 1 aims the 20 Kiloton Nuke
    /// (s5_59). The angles and powers were found by matching the trails of all 2002 settings per shot (report section 2).
    /// </summary>
    [GameDataFact]
    public void Shots_match_s5_54_to_s5_59()
    {
        var session = new S5Session(Round());
        ShotsUpToS5_54(session);
        AssertScreen("s5_54_c6-zielversuch-p2-45-200.png", session);

        session.Fire(new S4Shot(2, 70, -1, 300, 1));
        session.Fire(new S4Shot(1, 70, 1, 300, 1));
        AssertScreen("s5_55_c6-p2-krater-neben-sich.png", session);

        session.Aim(new S4Shot(2, 88, -1, 100, 1));
        AssertScreen("s5_56_c6-incinerator-vor.png", session);
        session.Fire(new S4Shot(2, 88, -1, 100, 1));
        AssertScreen("s5_57_c6-incinerator-neben-p1.png", session);
        Assert.Equal((100, 100), (session.Players[0].Tank.Energy, session.Players[1].Tank.Energy));

        session.Fire(new S4Shot(1, 88, 1, 100, 11));
        AssertScreen("s5_58_c8-hand-grenade.png", session);

        session.Aim(new S4Shot(2, 88, -1, 100, 3));
        AssertScreen("s5_59_c6-20k-nuke-vor.png", session);
    }

    /// <summary>
    /// The two shots of Player 2 that leave the field (45° with 300 and 400): the order is fixed by s5_54, where the later
    /// trail covers the earlier one (Player 1's trail of 45° ← lies between them); 400 before 300 does not match.
    /// </summary>
    [GameDataFact]
    public void The_order_of_the_shots_leaving_the_field_is_fixed()
    {
        var session = new S5Session(Round());
        ShotsUpToS5_54(session, 400, 300);
        session.Aim(new S4Shot(2, 60, -1, 300, 1));
        var (pixels, _) = Picture("s5_54_c6-zielversuch-p2-45-200.png");
        Assert.NotEqual(pixels, session.Picture());
    }

    /// <summary>
    /// The shield Player 1 kept from round 1 is unknown (the cheat gave 1000, round 1 took a part). The pictures bound it:
    /// at least 401 so that the Incinerator beside the tank leaves Men 100 (s5_57), at most 808 so that the 20 Kiloton Nuke
    /// kills it (s5_60, s5_61).
    /// </summary>
    [GameDataTheory]
    [InlineData(400, false, true)]
    [InlineData(401, true, true)]
    [InlineData(808, true, true)]
    [InlineData(809, true, false)]
    public void The_shield_of_Player_1_is_bounded_by_the_pictures(int shield, bool men100AfterIncinerator, bool dies)
    {
        var session = new S5Session(Round(shield));
        ShotsUpToS5_54(session);
        session.Fire(new S4Shot(2, 70, -1, 300, 1));
        session.Fire(new S4Shot(1, 70, 1, 300, 1));
        session.Fire(new S4Shot(2, 88, -1, 100, 1));
        Assert.Equal(men100AfterIncinerator, session.Players[1].Tank.Energy == 100);
        session.Fire(new S4Shot(1, 88, 1, 100, 11));

        var points = session.FireToEnd(new S4Shot(2, 88, -1, 100, 3));
        Assert.Equal(dies, points.Contains(RoundPointKind.Death));
        Assert.Equal(dies ? RoundPointKind.End : RoundPointKind.TurnStart, points[^1]);
    }

    private static (byte[] Pixels, byte[] Palette) Picture(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    internal static void AssertScreen(string name, S5Session session)
    {
        var (pixels, palette) = Picture(name);
        session.StartTurn();
        var ours = session.Picture();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        Assert.Empty(S5Session.DacDifferencesStars(pixels, palette, session.Screen.Dac));
    }
}
