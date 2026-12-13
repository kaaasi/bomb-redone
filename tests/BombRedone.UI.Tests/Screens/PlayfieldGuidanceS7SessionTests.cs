using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Block C of DOSBox session 7 (guidance with the keyboard; spur abgleich-s7, docs/analyse/bildvergleich-s7.md section 3):
/// the saved game s7-4-lenkung-vorlauf loaded (Player 1 Herb's Guide 5, Player 4 Vick's Guide 5), two rounds with four
/// keyboard players. Pictures and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldGuidanceS7SessionTests(ITestOutputHelper output)
{
    private const int Right = 0x4D;

    private static SaveImage Save() => S7Saves.Load("s7-4-lenkung-vorlauf.TWS");

    /// <summary>Round 1 (game 14): RandSeed 72D4E40C (s7_57), field Player 4, 1, 3, 2, wind 25 ←, Player 2 first.</summary>
    internal static S5Round Round1(SaveImage save) =>
        S7Saves.Round(save.Records, S7Saves.Options(save.Globals), 0x72D4E40C, [4, 1, 3, 2], -25, 4);

    /// <summary>Round 2 (game 15): RandSeed B9C04EEF (s7_69), field Player 1, 3, 2, 4, wind 20 ←, Player 1 first.</summary>
    internal static S5Round Round2(BattleRecords records) =>
        S7Saves.Round(records, S7Saves.Options(Save().Globals), 0xB9C04EEF, [1, 3, 2, 4], -20, 1);

    // Round 1.
    private static readonly S4Shot P2Down = new(4, 75, -1, 0, 1);
    private static readonly S4Shot P4Vick = new(1, 46, 1, 400, 1);
    private static readonly S4Shot P1Herb = new(2, 60, 1, 400, 1);
    private static readonly S4Shot P3Down = new(3, 90, 1, 0, 1);
    private static readonly S4Shot P4VickKills = new(1, 46, 1, 200, 1);

    // Round 2.
    private static readonly S4Shot P1Herb2 = new(1, 59, 1, 200, 1);
    private static readonly S4Shot P3Down2 = new(2, 90, 1, 0, 1);
    private static readonly S4Shot P2Down2 = new(3, 90, 1, 0, 1);
    private static readonly S4Shot P4Vick2 = new(4, 75, -1, 0, 1);

    /// <summary>
    /// s7_55..s7_64: status 13 of 20 after loading, the round start, Player 2 kills itself, Player 4 fires with Vick (V; →
    /// at the bar from Player 1 to Player 3), the tank info of Player 1 (key 2), Player 1 fires with Herb (H; → to Player
    /// 3), the aim of Player 3. Pixel-identical (s7_56, the shop of Player 4 after loading: <see cref="Shop_after_loading_matches_s7_56"/>).
    /// </summary>
    [GameDataFact]
    public void Round_1_matches_s7_55_to_s7_64()
    {
        var save = Save();
        S7Pictures.AssertStatus("s7_55_c-laden-wertung.png", save.Records.InOrder.Select(r => r.Account), 13, 20, (160, 100), output);
        var session = new S5Session(Round1(save));
        S7Pictures.AssertScreen("s7_57_c-runde1-start.png", session, output);
        session.Aim(P2Down);
        S7Pictures.AssertScreen("s7_58_c-r1-schuss1-vor.png", session, output);
        session.Fire(P2Down);
        S7Pictures.AssertScreen("s7_60_c-r1-nach-schuss1.png", session, output);
        session.FireGuided(P4Vick, [Scancode.V], () => Assert.Equal(3, session.Players[0].Tank.GuidanceTarget), [Right]);
        session.OpenTankInfo(2);
        S7Pictures.AssertScreen("s7_62_c-panel-p1-r1.png", session, output);
        session.CloseTankInfo();
        session.FireGuided(P1Herb, [Scancode.H], () => Assert.Equal(3, session.Players[1].Tank.GuidanceTarget), [Right]);
        session.Aim(P3Down);
        S7Pictures.AssertScreen("s7_64_c-r1-schuss4-vor.png", session, output);
    }

    /// <summary>s7_56: the shop of Player 4 after loading (7000 Dollar, Vick's Guide 5, nothing bought).</summary>
    [GameDataFact]
    public void Shop_after_loading_matches_s7_56()
    {
        var save = Save();
        var rating = new ScoreScreen(S7Pictures.Fonts(),
            [.. save.Records.InOrder.Select(r => new ScoreLine(r.Account, S7Pictures.Color(r.Account.Number)))], 13, 20, buttons: true,
            (_, _, _) => null);
        AssertShop("s7_56_c-laden-einkauf.png", rating, save.Records, 4);
    }

    /// <summary>
    /// s7_67..s7_80: Player 3 kills itself, Player 4 kills Player 1 with Vick (target Player 1 without a key: the bar
    /// starts at the old target, Player 3 is dead), status 14 of 20, the shop of Player 4 (Vick's Guide 3), round 2:
    /// Player 1 fires with Herb still on (no key, target record 3 = Player 2 kept from round 1), Player 3 and Player 2
    /// kill themselves, Player 4 aims with Vick still on. Pixel-identical.
    /// </summary>
    [GameDataFact]
    public void Status_shop_and_round_2_match_s7_67_to_s7_76()
    {
        var records = PlayRound1();
        Assert.Equal([4, 1, 2, 3], records.InOrder.Select(r => r.Account.Number));
        var rating = S7Pictures.AssertStatus("s7_67_c-status-14.png", records.InOrder.Select(r => r.Account), 14, 20, (160, 100), output);
        AssertShop("s7_68_c-einkauf-nach-r1.png", rating, records, 4);

        var session = new S5Session(Round2(records));
        S7Pictures.AssertScreen("s7_69_c-runde2-start.png", session, output);
        session.OpenTankInfo(1);
        S7Pictures.AssertScreen("s7_70_c-panel-p1-r2.png", session, output);
        session.CloseTankInfo();
        session.FireGuided(P1Herb2, [], () => Assert.Equal(3, session.Players[0].Tank.GuidanceTarget));
        session.Aim(P3Down2);
        S7Pictures.AssertScreen("s7_72_c-r2-schuss2-vor.png", session, output);
        session.Fire(P3Down2);
        session.Aim(P2Down2);
        S7Pictures.AssertScreen("s7_74_c-r2-schuss3-vor.png", session, output);
        session.Fire(P2Down2);
        session.Aim(P4Vick2);
        S7Pictures.AssertScreen("s7_76_c-r2-schuss4-vor.png", session, output);
    }

    /// <summary>
    /// The videos of round 1: s7_59 (death of Player 2), s7_61 (Vick, Player 4), s7_63 (Herb, Player 1), s7_65 (death of
    /// Player 3), s7_66 (Vick kills Player 1, status). The guided flights leave the field upwards, the frames without
    /// partner are the steps above the field between two frame points.
    /// </summary>
    [GameDataFact]
    public void Videos_of_round_1()
    {
        var session = new S5Session(Round1(Save()));
        var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, P2Down);
        var v = S7Pictures.Video("s7_59_c-r1-schuss1-tod.avi", screens, output);
        AssertDeath(v, points, 4, 290);

        (screens, points) = RecordGuided(session, P4Vick, [Scancode.V], [Right]);
        v = S7Pictures.Video("s7_61_c-r1-schuss2-vick.avi", screens, output);
        AssertFlight(v, points, 599);

        (screens, points) = RecordGuided(session, P1Herb, [Scancode.H], [Right]);
        v = S7Pictures.Video("s7_63_c-r1-schuss3-herb.avi", screens, output);
        AssertFlight(v, points, 655);

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, P3Down);
        v = S7Pictures.Video("s7_65_c-r1-schuss4-tod.avi", screens, output);
        AssertDeath(v, points, 3, 323);

        (screens, points) = RecordGuided(session, P4VickKills, [], []);
        v = S7Pictures.Video("s7_66_c-r1-schuss5-vick-tod.avi", screens, output);
        AssertDeath(v, points, 2, 619);
        S7Pictures.AssertLastFrameIsMenu(v, "s7_67_c-status-14.png", output);
    }

    /// <summary>
    /// The videos of round 2: s7_71 (Herb, crater), s7_73 and s7_75 (deaths of Player 3 and Player 2), s7_77..s7_79 (target
    /// bar of Player 4 open, the field does not change), s7_80 (Enter, flight, death of Player 4; its last frame is the
    /// status 15 of 20 of the remake, no still picture of it).
    /// </summary>
    [GameDataFact]
    public void Videos_of_round_2()
    {
        var session = new S5Session(Round2(PlayRound1()));
        var (screens, points) = RecordGuided(session, P1Herb2, [], []);
        var v = S7Pictures.Video("s7_71_c-r2-schuss1-herb.avi", screens, output);
        AssertFlight(v, points, 415);

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, P3Down2);
        v = S7Pictures.Video("s7_73_c-r2-schuss2-tod.avi", screens, output);
        AssertDeath(v, points, 2, 558);

        (screens, points) = PlayfieldVideoS5SessionTests.Record(session, P2Down2);
        v = S7Pictures.Video("s7_75_c-r2-schuss3-tod.avi", screens, output);
        AssertDeath(v, points, 3, 415);

        session.Aim(P4Vick2);
        session.StartTurn();
        var aimed = session.Field.Screen.Pixels.ToArray();
        foreach (var part in new[] { "s7_77_c-r2-schuss4-zielwahl-t1.avi", "s7_78_c-r2-schuss4-zielwahl-t2.avi", "s7_79_c-r2-schuss4-zielwahl-t3.avi" })
        {
            var t = S7Pictures.Video(part, [aimed], output);
            Assert.Equal(t.Frames, t.Matches.Count);
        }

        (screens, points) = RecordGuided(session, P4Vick2, [], []);
        v = S7Pictures.Video("s7_80_c-r2-schuss4-tod.avi", screens, output);
        AssertDeath(v, points, 4, 276);
        var records = session.FinishRound();
        S7Pictures.AssertStatusFrame(v, records.InOrder.Select(r => r.Account), 15, 20, output);
    }

    /// <summary>Round 1 played to its end; the records after the round end, the bonus and the sort of the rating.</summary>
    internal static BattleRecords PlayRound1()
    {
        var session = new S5Session(Round1(Save()));
        session.Fire(P2Down);
        session.FireGuided(P4Vick, [Scancode.V], arrows: [Right]);
        session.FireGuided(P1Herb, [Scancode.H], arrows: [Right]);
        session.Fire(P3Down);
        session.TurnGuided(P4VickKills, []);
        Assert.Equal(RoundPointKind.End, session.Continue(p => p.Kind is RoundPointKind.End or RoundPointKind.TurnStart)[^1].Kind);
        return session.FinishRound();
    }

    /// <summary>
    /// A guided shot like <see cref="PlayfieldVideoS5SessionTests.Record"/>: the turn with the target bar, then the screens
    /// at every frame point and every point of the round loop (screen 0 = the field before the shot).
    /// </summary>
    internal static (List<byte[]> Screens, List<(int Screen, RoundPoint Point)> Points) RecordGuided(S5Session session, S4Shot shot,
        int[] guidance, int[] arrows)
    {
        session.TurnGuided(shot, guidance, arrows: arrows);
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

    /// <summary>
    /// A guided flight: the video starts while the player still aims (barrel and power change, frames without partner),
    /// the first match is the field at the shot, the last frame the field after it.
    /// </summary>
    private static void AssertFlight(S7Pictures.VideoResult v, List<(int Screen, RoundPoint Point)> points, int minMatches)
    {
        Assert.Equal(0, v.Matches[0].Remake);
        Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
        Assert.True(v.Matches.Count >= minMatches, $"{v.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
    }

    private static void AssertDeath(S7Pictures.VideoResult v, List<(int Screen, RoundPoint Point)> points, int record, int minMatches)
    {
        Assert.Equal((0, 0), v.Matches[0]);
        Assert.True(v.Matches.Count >= minMatches, $"{v.Matches.Count} matches");
        PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
        PlayfieldVideoS5SessionTests.AssertDeathShown(v.Matches, points, record);
    }

    private void AssertShop(string name, ScoreScreen rating, BattleRecords records, int account)
    {
        var record = records.InOrder.ToList().FindIndex(r => r.Account.Number == account) + 1;
        var shop = new ShopScreen(S7Pictures.Fonts(), rating.Background, rating.Dac, new Shop(records.InOrder[record - 1].Account,
            ItemCatalog.Original), ShopControl.Keyboard, S7Pictures.Color(account), () => null, record);
        var surface = new Surface();
        shop.Draw(surface);
        S7Pictures.AssertMenu(name, surface.Pixels, shop.Dac.ToArray(), null, output);
    }
}
