using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// D12 status screens and shop of DOSBox session 5, blocks C and D (s5_52, s5_61, s5_114, s5_115, s5_118; spur bilder-s5,
/// docs/analyse/bildvergleich-s5.md section 6): the records after the round played in the session (Mass Kill or a
/// death), rendered by <see cref="ScoreScreen"/>. Only compared (Wertung is not a file of this spur). The mouse cursor
/// of the recording is left out. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class ScoreScreenS5Tests
{
    /// <summary>s5_52: game A, round 1 ended by Mass Kill (s5_51): nobody wins, both 0 wins and score 0.</summary>
    [GameDataFact]
    public void Status_after_the_mass_kill_of_game_A_matches_s5_52()
    {
        var session = new S5Session(PlayfieldWeaponsS5SessionTests.RoundA1());
        PlayfieldWeaponsS5SessionTests.Cheat(session);
        foreach (var (shot, _) in PlayfieldWeaponsS5SessionTests.ShotsA1)
        {
            if (shot is { Record: 1, Weapon: 2 })
                PlayfieldWeaponsS5SessionTests.Cheat(session);
            session.Fire(shot);
        }

        session.MassKill();
        session.FireToEnd(new S4Shot(1, 75, 1, 300, 10));
        var records = session.FinishRound();
        Assert.All(records.InOrder, r => Assert.Equal((0, 0), (r.Account.Wins, r.Account.Score)));
        AssertStatus("s5_52_d-status-spiel-1.png", records.InOrder.Select(r => r.Account), 1, (233, 199));
    }

    /// <summary>
    /// s5_61: game A, round 2 (C6): the 20 Kiloton Nuke beside Player 1 kills it (s5_60); Player 2 wins (1000 · 2 points,
    /// one win), Player 1 loses 1000 (it killed itself). Game 1 left both at 0 (s5_52).
    /// </summary>
    [GameDataFact]
    public void Status_after_the_death_in_game_A_matches_s5_61()
    {
        var session = new S5Session(PlayfieldCraterS5SessionTests.Round());
        PlayfieldCraterS5SessionTests.ShotsUpToS5_59(session);
        var points = session.FireToEnd(new S4Shot(2, 88, -1, 100, 3));
        Assert.Equal(RoundPointKind.End, points[^1]);
        var records = session.FinishRound();
        Assert.Equal([(2, 1, 2000), (1, 0, -1000)],
            records.InOrder.Select(r => (r.Account.Number, r.Account.Wins, r.Account.Score)));
        AssertStatus("s5_61_d-status-spiel-2-tod.png", records.InOrder.Select(r => r.Account), 2, (233, 199));
    }

    /// <summary>
    /// s5_114: game B, round 1 (C7) after s5_112: the death loop ends (Player 9 dies), Player 2 (Men 89, as in the first
    /// frame of s5_113) presses Ctrl+M, Y and fires; the round ends without a winner. Player 9 killed three (4500),
    /// Player 5 one besides itself (500), Player 4 itself (−1000); the ties keep the record order.
    /// </summary>
    [GameDataFact]
    public void Status_after_the_mass_kill_of_game_B_matches_s5_114()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round());
        session.Fire(new S4Shot(1, 88, 1, 100, 1));
        session.Fire(new S4Shot(2, 88, 1, 100, 1));
        session.Fire(new S4Shot(4, 10, 1, 920, 1));
        Assert.Equal(8, session.ToMove);
        Assert.Equal(89, session.Players[7].Tank.Energy);
        session.MassKill();
        session.FireToEnd(new S4Shot(8, 45, 1, 100, 1));
        var records = session.FinishRound();
        var rating = AssertStatus("s5_114_d12-wertung-mit-toten.png", records.InOrder.Select(r => r.Account), 1, (160, 100));

        // s5_115: the shop after it, only Player 9 has money for something (4500; Incinerator 29 after its shot).
        // After the sort for the rating Player 9 is record 1 (colour index 20 of the name).
        var record = records.InOrder.ToList().FindIndex(r => r.Account.Number == 9) + 1;
        Assert.Equal(1, record);
        var player9 = records.InOrder[record - 1].Account;
        Assert.Equal(29, player9.Stock(ItemKind.Weapon, 1));
        var shop = new ShopScreen(Fonts(), rating.Background, rating.Dac, new Shop(player9, ItemCatalog.Original),
            ShopControl.Keyboard, Color(9), () => null, record);
        var surface = new Surface();
        shop.Draw(surface);
        AssertPicture("s5_115_d12-einkauf-player-9.png", surface.Pixels, shop.Dac.ToArray(), null);
    }

    /// <summary>
    /// s5_118: game B after round 2 (videos s5_116, s5_117): Player 3 fires after the Mass Kill and hits only itself
    /// (+1000 as in the recording); scores and the tie order follow from the round.
    /// </summary>
    [GameDataFact]
    public void Status_of_game_B_after_two_games_matches_s5_118()
    {
        var session = new S5Session(PlayfieldLandslideS5SessionTests.Round2());
        session.MassKill();
        session.FireToEnd(PlayfieldLandslideS5SessionTests.ShotB2);
        var records = session.FinishRound();
        AssertStatus("s5_118_d12-status-spiel-2.png", records.InOrder.Select(r => r.Account), 2, (160, 100));
    }

    /// <param name="cursor">Top left of the mouse cursor in the picture (its first pixel), null if none is in the picture.</param>
    private static ScoreScreen AssertStatus(string name, IEnumerable<PlayerAccount> accounts, int gamesPlayed,
        (int X, int Y)? cursor)
    {
        var screen = new ScoreScreen(Fonts(), [.. accounts.Select(a => new ScoreLine(a, Color(a.Number)))], gamesPlayed, 10,
            buttons: true, (_, _, _) => null);
        AssertPicture(name, screen.Screen.Pixels, screen.Dac.ToArray(), cursor);
        return screen;
    }

    private static ShopFonts Fonts()
    {
        var fontPath = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException("Reference font missing (tools/claude/fetch-reference.sh).");
        return ShopFonts.Load(TestGameData.Load(), BitmapFontSource.ReadReference(fontPath));
    }

    private static void AssertPicture(string name, byte[] ours, byte[] dac, (int X, int Y)? cursor)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

        // The mouse cursor of the recording (black and white, 11 × 16 at its hot spot) is not part of the screen.
        var (cx, cy) = cursor ?? (-100, -100);
        Assert.Equal(cursor, Cursor(pixels, ours));
        var diff = Enumerable.Range(0, pixels.Length)
            .Where(i => pixels[i] != ours[i] && !(i % 320 - cx is >= 0 and < 11 && i / 320 - cy is >= 0 and < 16))
            .Select(i => (i % 320, i / 320)).ToList();
        Assert.Empty(diff);

        // DAC of the lines and texts; 0 and the bars 30..59 come from the palette of the round before (DacAfter).
        var colours = pixels.Select(p => (int)p).Distinct().Where(c => c is > 0 and (< 30 or >= 60));
        var differing = colours.Where(c => !palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.AsSpan(3 * c, 3))));
        Assert.Equal([], differing);
    }

    /// <summary>The first differing pixel, or null if the screens are equal.</summary>
    private static (int X, int Y)? Cursor(byte[] picture, byte[] ours)
    {
        var first = Enumerable.Range(0, picture.Length).FirstOrDefault(i => picture[i] != ours[i], -1);
        return first < 0 ? null : (first % 320, first / 320);
    }

    private static (int, int, int) Color(int number)
    {
        var (r, g, b) = Playfield.ColorDivisors[number - 1];
        return (63 / r, 63 / g, 63 / b);
    }
}
