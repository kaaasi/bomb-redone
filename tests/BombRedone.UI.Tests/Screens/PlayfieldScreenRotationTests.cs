using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Palette rotation on the playfield (spur bilder-s4-feld, #39; docs/analyse/feld.md section 10). Before the spur the
/// playfield had no rotation at all (the entries 30..59 stood still with PT and PV).
/// </summary>
public sealed class PlayfieldScreenRotationTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    /// <summary>RandSeed 9E3779B9 with Bars and 4 players: no turn of the direction (probe case feld-b2).</summary>
    private static (PlayfieldScreen Screen, PaletteRotation Rotation) Create(uint seed = 0x9E3779B9, int background = 2,
        int players = 4, bool retrace = false, int speed = 0)
    {
        var rotation = new PaletteRotation();
        rotation.Install(retrace);
        var random = new TurboPascalRandom(seed);
        var field = Playfield.Build(new PlayfieldOptions(players, 0, background, 0xFFFF, 2), random);
        var names = Enumerable.Range(1, players).Select(n => "Player " + n).ToArray();
        return (new PlayfieldScreen(Fonts, field, Wind.Choose(2, random), names, rotation: rotation, paletteSpeed: speed),
            rotation);
    }

    private static byte[] Entry(PlayfieldScreen screen, int i) => screen.Dac.Slice(3 * i, 3).ToArray();

    [Fact]
    public void The_round_starts_the_rotation_over_the_colours_of_the_background()
    {
        var (screen, rotation) = Create();
        var start = screen.Dac.Slice(90, 90).ToArray();

        Assert.Equal((30, 29, 1, 0), (rotation.First, rotation.Span, rotation.Enabled, rotation.Position));
        screen.Update(PaletteRotation.TimerTick, ScreenInput.None);
        Assert.Equal(start, screen.Dac.Slice(90, 90).ToArray());
        screen.Update(PaletteRotation.TimerTick, ScreenInput.None);
        Assert.Equal(start.AsSpan(3, 3).ToArray(), Entry(screen, 30));
        Assert.Equal(start.AsSpan(0, 3).ToArray(), Entry(screen, 59));
    }

    [Fact]
    public void With_PV_the_playfield_rotates_on_the_retrace_tick()
    {
        // R3-D4 = A: unlike DOSBox 0.74-3 the remake rotates with "Video Retrace Interrupt".
        var (screen, _) = Create(retrace: true);
        var start = screen.Dac.Slice(90, 90).ToArray();

        screen.Update(PaletteRotation.RetraceTick * 2, ScreenInput.None);
        Assert.Equal(start.AsSpan(3, 3).ToArray(), Entry(screen, 30));
    }

    [Fact]
    public void A_set_up_with_Random_Real_below_one_half_turns_the_direction()
    {
        // Probe case feld-b4: Spread with 6 players turns the direction (handler 0C79:0195).
        var (screen, rotation) = Create(0x0BADF00D, 4, 6);
        var start = screen.Dac.Slice(90, 90).ToArray();

        Assert.False(rotation.Forward);
        screen.Update(PaletteRotation.TimerTick * 2, ScreenInput.None);
        Assert.Equal(start.AsSpan(87, 3).ToArray(), Entry(screen, 30));
    }

    [Fact]
    public void None_and_Sky_switch_the_rotation_off()
    {
        foreach (var background in new[] { 0, 5 })
        {
            var (screen, rotation) = Create(background: background);
            var dac = screen.Dac.ToArray();

            screen.Update(TimeSpan.FromSeconds(5), ScreenInput.None);
            Assert.Equal(0, rotation.Enabled);
            Assert.Equal(dac, screen.Dac.ToArray());
        }
    }

    [Fact]
    public void Refreshing_the_field_keeps_the_rotated_colours()
    {
        var (screen, _) = Create();
        screen.Update(PaletteRotation.TimerTick * 6, ScreenInput.None);
        var rotated = screen.Dac.Slice(90, 90).ToArray();

        screen.RefreshField();
        Assert.Equal(rotated, screen.Dac.Slice(90, 90).ToArray());
    }

    [Fact]
    public void Recorded_frames_take_the_current_rotation()
    {
        var (screen, _) = Create();
        var frame = screen.Dac.ToArray();
        screen.Update(PaletteRotation.TimerTick * 4, ScreenInput.None);

        screen.OverlayRotation(frame);
        Assert.Equal(screen.Dac.ToArray(), frame);
    }

    [Fact]
    public void Stars_rotate_twenty_entries_every_third_tick()
    {
        // Probe case feld-b1-pt-1 (Palette Speed 1): ticks (1 + 1) · 3 = 6.
        var (screen, rotation) = Create(0x2468ACE0, 1, 2, speed: 1);
        var start = screen.Dac.Slice(90, 90).ToArray();

        Assert.Equal((19, 6), (rotation.Span, rotation.Speed));
        screen.Update(PaletteRotation.TimerTick * 12, ScreenInput.None);
        Assert.Equal(start.AsSpan(3, 3).ToArray(), Entry(screen, 30));
        Assert.Equal(start.AsSpan(0, 3).ToArray(), Entry(screen, 49));
        Assert.Equal(start.AsSpan(60, 30).ToArray(), screen.Dac.Slice(150, 30).ToArray());
    }
}
