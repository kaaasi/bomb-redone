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
/// 4, 6, 5, 7, 1, 2, 3, 8 (colours DAC 20..27 of s7_112), wind 17 ←, record 3 (Player 5) moves first. The humans fire 90°
/// with power 200 (header of the video). Pictures and videos are never committed (AGENTS.md 2.1).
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
    /// s7_113 (part 1): after the status and the shop (frames 0..364, no remake screens here) the round start, both
    /// computer shots and the flight of Player 1's Incinerator (90°, 200) equal remake screens in order up to frame 1001.
    /// From frame 1020 on the field differs (#318: crater and earth near Player 1 after the impact); the later parts
    /// s7_114..s7_116 and s7_119 with the lightning are not reached.
    /// </summary>
    [GameDataFact]
    public void Video_s7_113_matches_up_to_the_impact_of_player_1()
    {
        var session = new S5Session(Round());
        var screens = new List<byte[]> { session.Field.Screen.Pixels.ToArray() };
        var points = new List<(int Screen, RoundPoint Point)>();
        bool Point(RoundPoint p)
        {
            screens.Add(session.Field.Screen.Pixels.ToArray());
            points.Add((screens.Count - 1, p));
            return p.Kind is RoundPointKind.TurnStart or RoundPointKind.End;
        }

        void Frame(Core.Shot.ShotFrame _) => screens.Add(session.Field.Screen.Pixels.ToArray());
        session.TurnComputer();
        session.Continue(Point, Frame);
        session.TurnComputer();
        session.Continue(Point, Frame);
        var shot = new S4Shot(5, 90, session.Players[4].Tank.Direction, 200, session.Players[4].Tank.Weapon);
        session.Aim(shot);
        session.FireUntil(shot, Point, Frame);

        var v = S7Pictures.Video("s7_113_e-blitz-t1.avi", screens, output);
        Assert.Equal((365, 0), v.Matches[0]);
        Assert.True(v.Matches.Count >= 467, $"{v.Matches.Count} matches");
        var afterShot = points.Where(p => p.Point.Kind == RoundPointKind.AfterShot).Select(p => p.Screen).ToList();
        Assert.Equal(3, afterShot.Count);
        Assert.Contains(v.Matches, m => m.Remake > afterShot[0] && m.Remake < afterShot[1]);
        Assert.Contains(v.Matches, m => m.Remake > afterShot[1] && m.Remake < afterShot[2]);
        Assert.Equal(1001, v.Matches[^1].Video);
        Assert.True(v.Matches[^1].Remake < afterShot[2]);
    }
}
