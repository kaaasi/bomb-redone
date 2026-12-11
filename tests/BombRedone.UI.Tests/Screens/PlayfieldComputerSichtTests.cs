using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Sight lines of the Rifleman, the Twanger and Lob &amp; Shoot (helper Rifleman) on the round screen (spur computer-sicht, docs/analyse/computer.md sections
/// 10.1 and 10.6): the frame of a plan shows the lines Core computed (compared with the original in Core's
/// ComputerSichtProbeTests), a Twanger with wall 1–3 its second drawing in the next frame, then the field of Core again.
/// Synthetic fonts, no original data.
/// </summary>
public sealed class PlayfieldComputerSichtTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    [Fact]
    public void The_frame_of_a_plan_shows_the_sight_lines_and_the_next_frame_the_field_again()
    {
        var random = new TurboPascalRandom(0x12345678);
        var records = new BattleRecords(Enumerable.Range(1, 3).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Computer, 3, i)
            {
                Computer = new Rifleman(i, new TurboPascalRandom(0)),
            }));
        RoundGame.InitializeRecords(records);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(3, Wind: 2), random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var settings = new RoundSettings(10, game.Wind.Value, 0, true);
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, Enumerable.Repeat(PlayerControl.Computer, 3).ToList(),
            game.Start, () => new bool[Scancode.Count], settings, random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(), _ => null);
        var riflemen = game.Players.Select(p => (Rifleman)p.Computer!).ToList();
        var plans = riflemen.Select(r => r.Plans).ToArray();
        var surface = new Surface();
        IScreen? current = screen;
        var shown = 0;
        List<(int Address, byte Color)>? previous = null;
        byte[]? last = null;
        for (var i = 0; i < 100_000 && current is not null && shown < 8; i++)
        {
            current = current.Update(Frame, default);
            if (screen.PlayingBack)
            {
                last = null;
                continue;
            }

            // The screen is Core's buffer (decision R4-B3): in the next frame the lines are gone from the field, unless
            // the next drawing covers them; that Core alone ends the same round: PlayfieldRoundScreenTests.
            var before = last;
            screen.Draw(surface);
            last = [.. surface.Pixels];
            if (previous is not null)
            {
                Assert.Contains(previous, p => InField(p.Address) && surface.Pixels[p.Address] != p.Color);
                previous = null;
            }

            var planned = riflemen.FindIndex(r => r.Plans != plans[riflemen.IndexOf(r)]);
            if (planned < 0)
                continue;
            var r = riflemen[planned];
            plans[planned] = r.Plans;
            Assert.NotEmpty(r.SightLines);
            Assert.All(r.SightLines, p => Assert.Equal(p.Color, surface.Pixels[p.Address]));
            if (before is not null)
                Assert.Contains(r.SightLines, p => InField(p.Address) && before[p.Address] != p.Color);
            previous = r.SightLines.ToList();
            shown++;
        }

        Assert.Equal(8, shown);
    }

    [Fact]
    public void A_twanger_with_a_wall_shows_all_lines_and_then_the_line_to_its_target()
    {
        var random = new TurboPascalRandom(0x9E3779B9);
        var records = new BattleRecords(Enumerable.Range(1, 3).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Computer, 6, i)
            {
                Computer = new Twanger(i, new TurboPascalRandom(0)),
            }));
        RoundGame.InitializeRecords(records);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(3, Wall: 2, Wind: 2), random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var settings = new RoundSettings(10, game.Wind.Value, 0, true);
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, Enumerable.Repeat(PlayerControl.Computer, 3).ToList(),
            game.Start, () => new bool[Scancode.Count], settings, random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(), _ => null);
        var twangers = game.Players.Select(p => (Twanger)p.Computer!).ToList();
        var surface = new Surface();
        IScreen? current = screen;
        Twanger? planned = null;
        for (var i = 0; i < 100_000 && current is not null && planned is null; i++)
        {
            current = current.Update(Frame, default);
            if (screen.PlayingBack)
                continue;
            screen.Draw(surface);
            planned = twangers.FirstOrDefault(t => t.Plans > 0);
        }

        Assert.NotNull(planned);
        Assert.Equal(2, planned.Drawings.Count);
        var (all, target) = (planned.Drawings[0], planned.Drawings[1]);
        Assert.All(all, p => Assert.Equal(p.Color, surface.Pixels[p.Address]));
        Assert.All(target, p => Assert.Equal(planned.Target + 19, p.Color));

        current = current!.Update(Frame, default);
        screen.Draw(surface);
        Assert.All(target, p => Assert.Equal(p.Color, surface.Pixels[p.Address]));
        Assert.Contains(all.Where(p => InField(p.Address)), p => surface.Pixels[p.Address] == game.Field.Screen.Pixels[p.Address]);
    }

    [Fact]
    public void Lob_and_shoot_with_a_wall_shows_the_sight_lines_of_its_helper_rifleman()
    {
        var random = new TurboPascalRandom(0x0BADF00D);
        var records = new BattleRecords(Enumerable.Range(1, 3).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Computer, 4, i)
            {
                Computer = new LobAndShoot(i, new TurboPascalRandom(0)),
            }));
        RoundGame.InitializeRecords(records);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(3, Wall: 1, Wind: 2), random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var settings = new RoundSettings(10, game.Wind.Value, 0, true);
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, Enumerable.Repeat(PlayerControl.Computer, 3).ToList(),
            game.Start, () => new bool[Scancode.Count], settings, random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(), _ => null);
        var owners = game.Players.Select(p => (LobAndShoot)p.Computer!).ToList();
        var surface = new Surface();
        IScreen? current = screen;
        LobAndShoot? planned = null;
        for (var i = 0; i < 100_000 && current is not null && planned is null; i++)
        {
            current = current.Update(Frame, default);
            if (screen.PlayingBack)
                continue;
            screen.Draw(surface);
            planned = owners.FirstOrDefault(o => o.Plans > 0);
        }

        Assert.NotNull(planned);
        var lines = Assert.Single(planned.Drawings);
        Assert.NotEmpty(lines);
        Assert.All(lines, p => Assert.Equal(p.Color, surface.Pixels[p.Address]));

        current = current!.Update(Frame, default);
        screen.Draw(surface);
        Assert.All(lines.Where(p => InField(p.Address)), p =>
            Assert.Equal(game.Field.Screen.Pixels[p.Address], surface.Pixels[p.Address]));
    }

    private static bool InField(int address)
    {
        var (y, x) = Math.DivRem(address, Surface.OriginalWidth);
        return x is >= PlayfieldScreen.FieldLeft and <= PlayfieldScreen.FieldRight
            && y is >= PlayfieldScreen.FieldTop and <= PlayfieldScreen.FieldBottom;
    }
}
