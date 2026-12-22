using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Block B of DOSBox session 7 (shield known, the s5_60 case; spur abgleich-s7, docs/analyse/bildvergleich-s7.md section 2):
/// the saved game s7-2-schild-vorlauf loaded (Player 1: Lead Ball 89, Incinerator 30, 20 Kiloton Nuke 2, shield 1000,
/// repulser 1), then two rounds. Records in field order: Player 2 left (green), Player 1 right (red). Pictures and videos are
/// never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldShieldS7SessionTests(ITestOutputHelper output)
{
    private static SaveImage Save() => S7Saves.Load("s7-2-schild-vorlauf.TWS");

    /// <summary>Round 1 (game 23): RandSeed 162C4428 (stars of s7_23), wind 200 →, Player 2 moves first.</summary>
    internal static S5Round Round1(SaveImage save) =>
        S7Saves.Round(save.Records, S7Saves.Options(save.Globals), 0x162C4428, [2, 1], 200, 1);

    /// <summary>Round 2 (game 24) from the records after round 1: RandSeed 99B78F56 (s7_35), wind 512 →, Player 1 first.</summary>
    internal static S5Round Round2(BattleRecords records) =>
        S7Saves.Round(records, S7Saves.Options(Save().Globals), 0x99B78F56, [2, 1], 512, 2);

    internal static readonly S4Shot LeadBall1 = new(1, 75, 1, 200, 0);
    internal static readonly S4Shot Incinerator1 = new(2, 75, -1, 0, 1);
    internal static readonly S4Shot Incinerator2 = new(1, 75, 1, 0, 1);
    internal static readonly S4Shot Nuke = new(2, 75, -1, 0, 3);
    internal static readonly S4Shot LeadBall2 = new(1, 75, 1, 200, 0);

    /// <summary>
    /// s7_23..s7_31: the round start after loading, Lead Ball of Player 2 (trail ends near Player 1), the tank info of
    /// Player 1 (key 2) before and after its Incinerator beside itself (Men 96, shield 762 = 76 %), the aim of Player 2.
    /// All pixel-identical (whole screen, DAC).
    /// </summary>
    [GameDataFact]
    public void Round_1_matches_s7_23_to_s7_31()
    {
        var session = new S5Session(Round1(Save()));
        S7Pictures.AssertScreen("s7_23_b-runde1-start.png", session, output);
        session.Fire(LeadBall1);
        session.OpenTankInfo(2);
        S7Pictures.AssertScreen("s7_27_b-panel-r1-vor.png", session, output);
        session.CloseTankInfo();
        session.Aim(Incinerator1);
        S7Pictures.AssertScreen("s7_28_b-r1-schuss2-vor.png", session, output);
        session.Fire(Incinerator1);
        Assert.Equal((96, 762), (session.Players[1].Tank.Energy, session.Players[1].Tank.Defense[Damage.Shield]));
        session.OpenTankInfo(2);
        S7Pictures.AssertScreen("s7_30_b-panel-r1-nach.png", session, output);
        session.CloseTankInfo();
        session.Aim(Incinerator2);
        S7Pictures.AssertScreen("s7_31_b-r1-schuss3-vor.png", session, output);
    }

    /// <summary>
    /// s7_33, s7_34: Player 2 kills itself (Incinerator, power 0); status 23 of 35 (Player 1 46000, cursor at its place
    /// 160, 100) and the shop of Player 1 (4000 Dollar, shield 76 %, nothing bought) pixel-identical.
    /// </summary>
    [GameDataFact]
    public void Status_and_shop_after_round_1_match_s7_33_and_s7_34()
    {
        var records = PlayRound1();
        Assert.Equal([(1, 46000, 23), (2, -23000, 0)],
            records.InOrder.Select(r => (r.Account.Number, r.Account.Score, r.Account.Wins)));
        var rating = S7Pictures.AssertStatus("s7_33_b-status-23.png", records.InOrder.Select(r => r.Account), 23, 35, (160, 100),
            output);
        var shop = new ShopScreen(S7Pictures.Fonts(), rating.Background, rating.Dac, new Shop(records[1].Account, ItemCatalog.Original),
            ShopControl.Keyboard, S7Pictures.Color(1), () => null, 1);
        var surface = new Surface();
        shop.Draw(surface);
        S7Pictures.AssertMenu("s7_34_b-einkauf-nach-r1.png", surface.Pixels, shop.Dac.ToArray(), null, output);
    }

    /// <summary>
    /// s7_35..s7_47 (#317 "Schild 25 % statt 600–800"): round 2 with the records of round 1. The first 20 Kiloton Nuke
    /// beside Player 1 with shield 762 leaves Men 50 and shield 258 (25 %) in the remake as well (s7_39 pixel-identical); the
    /// second kills it (s7_46), Player 2 wins (status 24 of 35, s7_47). No finding: the recording only did not reach the
    /// 601..808 of s5_60 because the first nuke took the shield down to 25 %.
    /// </summary>
    [GameDataFact]
    public void Round_2_matches_s7_35_to_s7_47()
    {
        var session = new S5Session(Round2(PlayRound1()));
        S7Pictures.AssertScreen("s7_35_b-runde2-start.png", session, output);
        session.OpenTankInfo(2);
        S7Pictures.AssertScreen("s7_36_b-panel-r2-vor.png", session, output);
        session.CloseTankInfo();
        session.Aim(Nuke);
        S7Pictures.AssertScreen("s7_37_b-r2-schuss1-vor.png", session, output);
        session.Fire(Nuke);
        Assert.Equal((50, 258), (session.Players[1].Tank.Energy, session.Players[1].Tank.Defense[Damage.Shield]));
        session.OpenTankInfo(2);
        S7Pictures.AssertScreen("s7_39_b-panel-nach-nuke1.png", session, output);
        session.CloseTankInfo();
        session.Aim(LeadBall2);
        S7Pictures.AssertScreen("s7_40_b-r2-schuss2-vor.png", session, output);
        session.Fire(LeadBall2);
        session.OpenTankInfo(2);
        S7Pictures.AssertScreen("s7_44_b-panel-r2-schuss3.png", session, output);
        session.CloseTankInfo();
        session.Aim(Nuke);
        S7Pictures.AssertScreen("s7_45_b-r2-schuss3-vor.png", session, output);
        Assert.Equal(RoundPointKind.End, session.FireToEnd(Nuke)[^1]);
        var records = session.FinishRound();
        Assert.Equal([(1, 45000, 23), (2, -21000, 1)],
            records.InOrder.Select(r => (r.Account.Number, r.Account.Score, r.Account.Wins)));
        S7Pictures.AssertStatus("s7_47_b-status-24.png", records.InOrder.Select(r => r.Account), 24, 35, (160, 100), output);
    }

    /// <summary>
    /// s7_24..s7_26 (Lead Ball of Player 2, three parts): the frames equal remake screens in order; the gaps are the
    /// steps of the flight above the field between two frame points of Core (only the marks on the frame move), t2 and t3
    /// show the screen after the shot while Player 1 waits.
    /// </summary>
    [GameDataFact]
    public void Videos_of_the_lead_ball_s7_24_to_s7_26()
    {
        var session = new S5Session(Round1(Save()));
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, LeadBall1);
        var t1 = S7Pictures.Video("s7_24_b-r1-schuss1-t1.avi", screens, output);
        Assert.Equal((0, 0), t1.Matches[0]);
        Assert.Equal((t1.Frames - 1, S5VideoMatch.FirstEqual(screens, PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.AfterShot) - 1)), t1.Matches[^1]);
        Assert.True(t1.Matches.Count >= 1844, $"{t1.Matches.Count} matches");
        foreach (var part in new[] { "s7_25_b-r1-schuss1-t2.avi", "s7_26_b-r1-schuss1-t3.avi" })
        {
            var t = S7Pictures.Video(part, [screens[^1]], output);
            Assert.Equal(t.Frames, t.Matches.Count);
        }
    }

    /// <summary>
    /// s7_29 (Incinerator of Player 1 beside itself) and s7_32 (Incinerator of Player 2, death picture, status): frames
    /// equal remake screens in order from the picture before to the end of the death picture; s7_32 ends with the status
    /// screen s7_33.
    /// </summary>
    [GameDataFact]
    public void Videos_of_round_1_s7_29_and_s7_32()
    {
        var session = new S5Session(Round1(Save()));
        session.Fire(LeadBall1);
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Incinerator1);
        var v = S7Pictures.Video("s7_29_b-r1-schuss2.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
        Assert.True(v.Matches.Count >= 273, $"{v.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Incinerator2);
        v = S7Pictures.Video("s7_32_b-r1-schuss3-tod.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.True(v.Matches.Count >= 229, $"{v.Matches.Count} matches");
        Assert.Equal(S5VideoMatch.FirstEqual(screens, PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.Death, 1) - 1), v.Matches[^1].Remake);
        PlayfieldVideoS5SessionTests.AssertDeathShown(v.Matches, points, 1);
        S7Pictures.AssertLastFrameIsMenu(v, "s7_33_b-status-23.png", output);
    }

    /// <summary>
    /// s7_38 (first nuke, Player 1 survives), s7_41..s7_43 (Lead Ball of Player 2, then waiting), s7_46 (second nuke,
    /// death picture of Player 1 and the field after it, status s7_47): frames equal remake screens in order.
    /// </summary>
    [GameDataFact]
    public void Videos_of_round_2_s7_38_to_s7_46()
    {
        var session = new S5Session(Round2(PlayRound1()));
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Nuke);
        var v = S7Pictures.Video("s7_38_b-r2-schuss1.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
        Assert.True(v.Matches.Count >= 317, $"{v.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, LeadBall2);
        v = S7Pictures.Video("s7_41_b-r2-schuss2-t1.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.Equal((v.Frames - 1, S5VideoMatch.FirstEqual(screens, PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.AfterShot) - 1)), v.Matches[^1]);
        Assert.True(v.Matches.Count >= 1895, $"{v.Matches.Count} matches");
        foreach (var part in new[] { "s7_42_b-r2-schuss2-t2.avi", "s7_43_b-r2-schuss2-t3.avi" })
        {
            var t = S7Pictures.Video(part, [screens[^1]], output);
            Assert.Equal(t.Frames, t.Matches.Count);
        }

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Nuke);
        v = S7Pictures.Video("s7_46_b-r2-schuss3-tod.avi", screens, output);
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.True(v.Matches.Count >= 284, $"{v.Matches.Count} matches");
        Assert.Equal(PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.Death, 2), v.Matches[^1].Remake);
        PlayfieldVideoS5SessionTests.AssertDeathShown(v.Matches, points, 2);
        S7Pictures.AssertLastFrameIsMenu(v, "s7_47_b-status-24.png", output);
    }

    /// <summary>Round 1 played to its end; the records after the round end, the bonus and the sort of the rating.</summary>
    internal static BattleRecords PlayRound1()
    {
        var session = new S5Session(Round1(Save()));
        session.Fire(LeadBall1);
        session.Fire(Incinerator1);
        Assert.Equal(RoundPointKind.End, session.FireToEnd(Incinerator2)[^1]);
        return session.FinishRound();
    }
}
