using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Tests.Support;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Block E of DOSBox session 7 (lightning with its whole history; spur abgleich-s7, docs/analyse/bildvergleich-s7.md
/// section 5): the saved game s7-6-blitz-vorlauf loaded (Player 1 and 2 keyboard, six Mr. Stupid), the computers' shop
/// (ComputerShopping, no Random), then the round from RandSeed 53F1D9E8 (stars of s7_112). Records in field order Player
/// 4, 6, 5, 7, 1, 2, 3, 8 (colours DAC 20..27 of s7_112), wind 17 ←, record 3 (Player 5) moves first. The humans fire the
/// Lead Ball at 90° with power 200 (header and weapon bar of the video, #318). Pictures and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldLightningS7SessionTests(ITestOutputHelper output)
{
    private static SaveImage Save() => S7Saves.Load("s7-6-blitz-vorlauf.TWS");

    /// <summary>The records after the computers' visits to the shop (records in rating order, O3:0F1C).</summary>
    internal static BattleRecords Shopped()
    {
        var records = Save().Records;
        foreach (var number in records.ShopVisits(ItemCatalog.Original, computersCanBuy: true).ToList())
        {
            var p = records[number];
            if (p.Control == PlayerControl.Computer)
                ComputerShopping.Visit(new Shop(p.Account, ItemCatalog.Original), p.Computer!.Decision);
        }

        return records;
    }

    internal static S5Round Round() =>
        S7Saves.Round(Shopped(), S7Saves.Options(Save().Globals), 0x53F1D9E8, [4, 6, 5, 7, 1, 2, 3, 8], -17, 3);

    /// <summary>
    /// s7_112: the first turn of a human (Player 1, record 5) after the shots of the computers Player 5 and Player 7
    /// (records 3 and 4; Mr. Stupid with Random aim, U129:0578) is pixel-identical (whole screen, DAC).
    /// </summary>
    [GameDataFact]
    public void First_human_turn_after_two_computer_shots_matches_s7_112()
    {
        var session = new S5Session(Round());
        session.TurnComputer();
        session.ToNextTurn();
        session.TurnComputer();
        session.ToNextTurn();
        Assert.Equal(5, session.ToMove);
        S7Pictures.AssertScreen("s7_112_e-erster-menschenzug.png", session, output);
    }

    /// <summary>
    /// #318: the humans fire the Lead Ball (weapon 0), not the Incinerator chosen in s7_112. The weapon bar shows the chosen
    /// weapon in red (WeaponBar, O4:0000: DAC 100 + w red, others white with stock): s7_112 has DAC 101 (Incinerator) red;
    /// in s7_113 the turn of Player 1 changes the choice over the Hand Grenade (weapon 11: DAC 101 white and DAC 111 red in
    /// frames 834..882, then DAC 100 red and DAC 111 white from frame 883, the fade of O4:0000), the turn of Player 2 likewise
    /// (frames 1142..1194 and 1195; #325). The header stays at 90°, 200 meanwhile.
    /// </summary>
    [GameDataFact]
    public void The_humans_choose_the_Lead_Ball_in_s7_113()
    {
        var (_, picture) = S7Pictures.Read("s7_112_e-erster-menschenzug.png");
        Assert.Equal((White, Red), (Rgb(picture, 100), Rgb(picture, 101)));
        var video = S5Video.Read(PlayfieldSession.PicturePath("s7_113_e-blitz-t1.avi"));
        Assert.Equal((White, Red, White), Bar(833));
        Assert.Equal((White, White, Red), Bar(834));
        Assert.Equal((White, White, Red), Bar(882));
        Assert.Equal((Red, White, White), Bar(883));
        Assert.Equal((Red, White, White), Bar(1001));
        Assert.Equal((White, Red, White), Bar(1141));
        Assert.Equal((White, White, Red), Bar(1142));
        Assert.Equal((White, White, Red), Bar(1194));
        Assert.Equal((Red, White, White), Bar(1195));
        Assert.Equal((Red, White, White), Bar(1258));

        // DAC 100 (Lead Ball), 101 (Incinerator) and 111 (Hand Grenade) of a frame.
        ((int, int, int), (int, int, int), (int, int, int)) Bar(int frame) =>
            (Rgb(video[frame].Palette, 100), Rgb(video[frame].Palette, 101), Rgb(video[frame].Palette, 111));
    }

    /// <summary>
    /// s7_113..s7_116 and s7_119 (#318): the whole round from the status after loading to the status 2 of 20. The computers
    /// play with Random, the humans (Player 1 and 2, records 5 and 6) fire the Lead Ball at 90° with power 200 in each of
    /// their turns. Every video ends on a remake screen of the round in order (the frames without partner are drawn between
    /// two screens: flights, death explosions, the bolt of the lightning in s7_119, ZMBV frames 965..975, between the
    /// screens before and after it), Mr. Stupid Player 3 (record 7) wins after the second lightning; the last frame of
    /// s7_119 is the status, the pictures s7_117 and s7_118 too.
    /// </summary>
    [GameDataFact]
    public void Round_matches_s7_113_to_s7_116_and_s7_119()
    {
        var (session, screens, points) = PlayRound();
        var lightning = points.Where(p => p.Point.Kind == RoundPointKind.Lightning).Select(p => p.Screen).ToList();
        Assert.Equal(2, lightning.Count);
        Assert.Equal(RoundPointKind.End, points[^1].Point.Kind);

        var expected = new (string Name, int Matches, int LastFieldFrame)[]
        {
            ("s7_113_e-blitz-t1.avi", 775, 1341), ("s7_114_e-blitz-t2.avi", 812, 1121), ("s7_115_e-blitz-t3.avi", 855, 1105),
            ("s7_116_e-blitz-t4.avi", 1020, 2000), ("s7_119_e-blitz-t5.avi", 868, 1581),
        };
        var from = 0;
        S7Pictures.VideoResult? v = null;
        foreach (var (name, count, last) in expected)
        {
            v = S7Pictures.Video(name, screens, output);
            Assert.True(v.Matches[0].Remake >= from, $"{name} starts before the end of the video before");
            Assert.Equal(count, v.Matches.Count);
            Assert.Equal(last, v.Matches[^1].Video);
            from = v.Matches[^1].Remake;
        }

        Assert.Equal((365, 0), S7Pictures.Video(expected[0].Name, screens).Matches[0]);
        Assert.Contains(v!.Matches, m => m.Remake < lightning[0] && m.Video < 965);
        Assert.Contains(v.Matches, m => m.Remake >= lightning[0] && m.Video > 975);
        var records = session.FinishRound();
        Assert.Equal(3, records.InOrder[0].Account.Number);
        S7Pictures.AssertStatusFrame(v, records.InOrder.Select(r => r.Account), 2, 20, output);
        S7Pictures.AssertStatus("s7_117_e-status-2-a.png", records.InOrder.Select(r => r.Account), 2, 20, null, output);
        S7Pictures.AssertStatus("s7_118_e-status-2-b.png", records.InOrder.Select(r => r.Account), 2, 20, (160, 100), output);
    }

    /// <summary>
    /// #325: the bolts of both lightnings of s7_119. In the remake the screens with bolt pixels (DAC 200/201, Lightning.Run
    /// draws one screen per bolt) lie between the round point before the lightning and the lightning point: 3 bolts for the
    /// first, 1 for the second (Random(8) + 1). The video catches each bolt while it is drawn (ZMBV frames are part
    /// pictures, so they have no partner of their own): frames 965–967 build bolt 1, 969–972 bolt 2, 973–976 bolt 3,
    /// 1566–1569 the bolt of the second lightning, and no other frame of the video has a pixel of DAC 200/201. Every bolt
    /// pixel of these frames lies on the path of the bolt screen it belongs to, in the same colour (bolt or edge).
    /// </summary>
    [GameDataFact]
    public void Bolts_of_both_lightnings_lie_on_the_remake_paths_in_s7_119()
    {
        var (_, screens, points) = PlayRound();
        var bolts = new List<List<int>>();
        foreach (var at in points.Where(p => p.Point.Kind == RoundPointKind.Lightning).Select(p => p.Screen))
        {
            var before = points.Where(p => p.Screen < at).Max(p => p.Screen);
            bolts.Add([.. Enumerable.Range(before + 1, at - before - 1).Where(i => screens[i].Any(IsBolt))]);
        }

        Assert.Equal([3, 1], bolts.Select(b => b.Count));

        var video = S5Video.Read(PlayfieldSession.PicturePath("s7_119_e-blitz-t5.avi"));
        var frames = new (int First, int Last, int Screen)[]
        {
            (965, 967, bolts[0][0]), (969, 972, bolts[0][1]), (973, 976, bolts[0][2]), (1566, 1569, bolts[1][0]),
        };
        var withBolt = Enumerable.Range(0, video.Count).Where(f => video[f].Pixels.Any(IsBolt)).ToList();
        Assert.Equal(frames.SelectMany(r => Enumerable.Range(r.First, r.Last - r.First + 1)), withBolt);
        foreach (var (first, last, screen) in frames)
        {
            for (var f = first; f <= last; f++)
            {
                var pixels = video[f].Pixels;
                var off = Enumerable.Range(0, pixels.Length).Count(i => IsBolt(pixels[i]) && pixels[i] != screens[screen][i]);
                Assert.True(off == 0, $"frame {f}: {off} bolt pixels not on the path of remake screen {screen}");
            }
        }
    }

    private static bool IsBolt(byte color) => color is Lightning.BoltColor or Lightning.EdgeColor;

    /// <summary>
    /// The round of block E to its end: computers by <see cref="S5Session.TurnComputer"/>, humans the Lead Ball 90°/200;
    /// the field at every frame point and every point of the round loop (consecutive equal screens once).
    /// </summary>
    internal (S5Session Session, List<byte[]> Screens, List<(int Screen, RoundPoint Point)> Points) PlayRound()
    {
        var round = Round();
        var session = new S5Session(round);
        var screens = new List<byte[]> { session.Field.Screen.Pixels.ToArray() };
        var points = new List<(int Screen, RoundPoint Point)>();
        void Add()
        {
            var now = session.Field.Screen.Pixels;
            if (!now.AsSpan().SequenceEqual(screens[^1]))
                screens.Add(now.ToArray());
        }

        bool Point(RoundPoint p)
        {
            Add();
            points.Add((screens.Count - 1, p));
            return p.Kind is RoundPointKind.TurnStart or RoundPointKind.End;
        }

        void Frame(Core.Shot.ShotFrame _) => Add();
        for (var turn = 0; turn < 100 && points.LastOrDefault().Point.Kind != RoundPointKind.End; turn++)
        {
            var record = session.ToMove;
            if (round.Loaded!.InOrder[record - 1].Control == PlayerControl.Computer)
            {
                session.TurnComputer();
                session.Continue(Point, Frame);
                continue;
            }

            Assert.Contains(record, new[] { 5, 6 });
            var shot = new S4Shot(record, 90, session.Players[record - 1].Tank.Direction, 200, LeadBall);
            session.Aim(shot);
            session.FireUntil(shot, Point, Frame);
        }

        output.WriteLine($"{screens.Count} screens, {points.Count(p => p.Point.Kind == RoundPointKind.TurnStart)} turn starts");
        return (session, screens, points);
    }

    private const int LeadBall = 0;
    private static readonly (int, int, int) Red = (255, 0, 0), White = (255, 255, 255);

    private static (int, int, int) Rgb(byte[] palette, int index) => (palette[3 * index], palette[3 * index + 1], palette[3 * index + 2]);
}
