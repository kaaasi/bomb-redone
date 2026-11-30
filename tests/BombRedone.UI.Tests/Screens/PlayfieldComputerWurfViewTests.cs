using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// What Windless Wit and Wind Master draw while they plan (docs/analyse/computer.md sections 9.3 and 9.7) on the screen of
/// the playfield: the view replays the drawing calls like <see cref="ComputerCanvas"/> (checked pixel by pixel against the
/// probe in Core's ComputerWurfProbeTests).
/// </summary>
public sealed class PlayfieldComputerWurfViewTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private sealed class Rig
    {
        public readonly Playfield Field;
        public readonly PlayfieldScreen Screen;
        public readonly PlayfieldTurnView View;
        public readonly List<TurnPlayer> Players;

        public Rig()
        {
            var random = new TurboPascalRandom(0x12345678);
            Field = Playfield.Build(new PlayfieldOptions(4, 0, 0, 0xFFFF, 2, false), random);
            var wind = Wind.Choose(2, random);
            Screen = new PlayfieldScreen(Fonts, Field, wind, ["A", "B", "C", "D"]);
            View = new PlayfieldTurnView(Screen, Fonts, wind);
            Players = Field.Tanks.Select(t => new TurnPlayer(t)).ToList();
            foreach (var p in Players)
                p.SetDefaultStocks();
            Screen.RefreshField();
        }

        public List<ComputerDrawing> Plan(ComputerKind kind, int seed)
        {
            var random = new TurboPascalRandom((uint)seed);
            var computer = Intelligence.Create(kind, 1, random);
            var context = new ComputerContext(Field.Tanks, WallKind.None, random) { Wind = 40 };
            computer.NextCommand(context);
            return context.Drawings;
        }
    }

    [Theory]
    [InlineData(ComputerKind.WindlessWit, 1)]
    [InlineData(ComputerKind.WindlessWit, 77)]
    [InlineData(ComputerKind.WindMaster, 1)]
    [InlineData(ComputerKind.WindMaster, 77)]
    public void The_cross_around_the_target_leaves_the_screen_as_before(ComputerKind kind, int seed)
    {
        var rig = new Rig();
        var drawings = rig.Plan(kind, seed);
        Assert.Contains(drawings, d => d.Kind == ComputerDrawingKind.Ellipse);
        Assert.Contains(drawings, d => d.Kind == ComputerDrawingKind.CopyEllipse);
        var before = (byte[])rig.Screen.Screen.Pixels.Clone();

        rig.View.ComputerDrew(rig.Players[0], drawings);

        Assert.Equal(before, rig.Screen.Screen.Pixels);
    }

    [Fact]
    public void The_cross_of_wind_master_at_the_bottom_leaves_points_like_the_original()
    {
        // computer.md section 9.7, plan case 78: UCC8:017D does not clip, UCC8:0687 does; the bottom points wrap into the
        // first rows and stay there (Wind Master does not restore the whole screen).
        var rig = new Rig();
        var target = new { X = 160, Y = 195 };
        var drawings = new List<ComputerDrawing> { ComputerDrawing.SaveScreen(), ComputerDrawing.SetColor(20) };
        for (var c = -15; c <= 15; c++)
        {
            drawings.Add(ComputerDrawing.Ellipse(target.X, target.Y, 15, Math.Abs(c), 20));
            drawings.Add(ComputerDrawing.Ellipse(target.X, target.Y, Math.Abs(c), 15, 20));
            drawings.Add(ComputerDrawing.CopyEllipse(target.X, target.Y, 15, Math.Abs(c)));
            drawings.Add(ComputerDrawing.CopyEllipse(target.X, target.Y, Math.Abs(c), 15));
        }

        var before = (byte[])rig.Screen.Screen.Pixels.Clone();
        var expected = (byte[])before.Clone();
        var canvas = new ComputerCanvas(expected, new byte[before.Length]);
        foreach (var d in drawings)
            canvas.Apply(d);

        rig.View.ComputerDrew(rig.Players[0], drawings);

        Assert.Equal(expected, rig.Screen.Screen.Pixels);
        Assert.NotEqual(before, rig.Screen.Screen.Pixels);
        Assert.Contains(Enumerable.Range(0, 320 * 4), i => rig.Screen.Screen.Pixels[i] == 20 && before[i] != 20);
    }

    [Fact]
    public void A_turn_of_wind_master_through_the_session_leaves_the_points_on_the_screen_of_the_view()
    {
        // #233: the drawing calls of the planning go from TurnSession (O7:158D) to the view; with the targets at the
        // bottom the cross of Wind Master leaves points in the first rows (as in the test above, computer.md section 9.7).
        var rig = new Rig();
        foreach (var t in rig.Field.Tanks.Skip(1))
            typeof(PlayfieldTank).GetProperty(nameof(PlayfieldTank.Y))!.SetValue(t, 195);
        var random = new TurboPascalRandom(0x12345678);
        rig.Players[0].Computer = Intelligence.Create(ComputerKind.WindMaster, 1, random);
        var session = new TurnSession(rig.Field, rig.Players, new TurnInput(), new TurnSettings(), rig.View, random)
        {
            Wind = 40,
        };
        var before = (byte[])rig.Screen.Screen.Pixels.Clone();

        foreach (var _ in session.Play(1, PlayerControl.Computer))
        {
        }

        Assert.Contains(Enumerable.Range(0, 320 * 6), i => rig.Screen.Screen.Pixels[i] == 20 && before[i] != 20);
    }
}
