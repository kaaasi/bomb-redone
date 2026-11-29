using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Header while aiming and tank info of DOSBox session 4 (point 5, pictures s4_49..s4_55; spur bilder-s4-zug,
/// docs/analyse/zug.md section 8.2): whole screen and DAC after each step of the turns as the player made them.
/// </summary>
public sealed class PlayfieldTurnS4SessionTests
{
    /// <summary>
    /// bombtool seed --players 2 --cfg &lt;standard.CFG, background 0&gt; --time-from 14:00:00.00 --time-to 15:59:59.99 --wind 22
    /// --terrain 20:176,60:176,250:101,300:100 → 14:20:02.77, k 1 (k 9 gives the same RandSeed but the names swapped; the
    /// header of s4_49 shows "Player 1" in colour 20). No wall label: wall 0 (NO).
    /// </summary>
    internal static readonly S4Round Round = new(WallSetting.None, 0xD7639665, 22, 1, ["Player 1", "Player 2"]);

    /// <summary>
    /// The shots of record 2 leave the field at once to the right (no trail, no crater; wall 0, wind &gt; 0: y := 300,
    /// runde.md 5.4); only its barrel is seen. Angles 30..38 to the right give the same pictures, 30 is taken.
    /// </summary>
    private static readonly S4Shot Record2 = new(2, 30, 1, 200);

    /// <summary>
    /// s4_49..s4_55 in order: record 1 turns the barrel from 75 → over the vertical to 62 ← (the angle counts down after
    /// 90°, the direction flips), back to 55 →, opens its tank info (key 1), aims at 72 and fires; record 2 fires; record
    /// 1 aims at 48/217 (s4_53), fires, record 2 fires, record 1 aims at 25/233 (s4_54), fires, record 2 fires, record 1
    /// opens its tank info (s4_55): Incinerator 30 → 27, Men 100, Maximum Power 1000.
    /// </summary>
    [GameDataFact]
    public void Turns_and_tank_info_match_s4_49_to_s4_55()
    {
        var session = new S4Session(Round);
        session.StartTurn();
        var tank = session.Players[0].Tank;
        Assert.Equal((75, 1, 200, 1), (tank.Angle, tank.Direction, tank.Power, tank.Weapon));
        Assert.NotEqual(Picture("s4_49_kopfzeile-winkel-62.png").Pixels, session.Picture());

        session.Turn(Scancode.Left, 62, -1);
        AssertScreen("s4_49_kopfzeile-winkel-62.png", session);
        session.Turn(Scancode.Right, 55, 1);
        AssertScreen("s4_50_kopfzeile-winkel-55.png", session);

        session.OpenTankInfo(1);
        Assert.Equal(30, tank.Stock[1]);
        AssertScreen("s4_51_panzerinfo-vor-schuessen.png", session);
        session.CloseTankInfo();
        AssertScreen("s4_50_kopfzeile-winkel-55.png", session);

        session.Turn(Scancode.Left, 72, 1);
        AssertScreen("s4_52_zielen-winkel-72.png", session);
        session.Fire(new S4Shot(1, 72, 1, 200));
        session.Fire(Record2);

        session.Aim(new S4Shot(1, 48, 1, 217));
        AssertScreen("s4_53_nach-schuss-1.png", session);
        session.Fire(new S4Shot(1, 48, 1, 217));
        session.Fire(Record2);

        session.Aim(new S4Shot(1, 25, 1, 233));
        AssertScreen("s4_54_nach-schuss-2.png", session);
        session.Fire(new S4Shot(1, 25, 1, 233));
        session.Fire(Record2);

        session.StartTurn();
        session.OpenTankInfo(1);
        Assert.Equal((27, 100), (tank.Stock[1], tank.Energy));
        AssertScreen("s4_55_panzerinfo-nach-schuessen.png", session);
    }

    /// <summary>The barrel of record 2 in s4_53 bounds its angle: 29 and 39 to the right do not match.</summary>
    [GameDataTheory]
    [InlineData(29, false)]
    [InlineData(30, true)]
    [InlineData(38, true)]
    [InlineData(39, false)]
    public void The_barrel_of_record_2_bounds_its_angle(int angle, bool match)
    {
        var session = new S4Session(Round);
        session.Fire(new S4Shot(1, 72, 1, 200));
        session.Fire(Record2 with { Angle = angle });
        session.Aim(new S4Shot(1, 48, 1, 217));

        Assert.Equal(match, Picture("s4_53_nach-schuss-1.png").Pixels.AsSpan().SequenceEqual(session.Picture()));
    }

    private static (byte[] Pixels, byte[] Palette) Picture(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    private static void AssertScreen(string name, S4Session session)
    {
        var (pixels, palette) = Picture(name);
        var ours = session.Picture();
        Assert.Equal(0, Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]));
        Assert.Empty(PlayfieldShotWallSessionTests.DacDifferences(pixels, palette, session.Screen.Dac));
    }
}
