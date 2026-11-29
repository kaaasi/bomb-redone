using System.Security.Cryptography;
using BombRedone.Core.Graphics;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Palette rotation of the main menu against the original unit 0C79 run in the probe (docs/analyse/feld.md section 10,
/// <c>feld_rotation.py hashes</c>, cases "menu-…"): DAC 30..59 after O2:3B96(0) and after every interrupt tick, position
/// and counter after the last one. "menu-pv-ohne-bit7" (handler on IRQ2 without the retrace flag: no step) is the
/// DOSBox case and is not modelled (R3-D4 = A: the remake rotates with PV).
/// </summary>
public sealed class MenuScreenRotationProbeTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private const string Dac0 = "5d3ba7bb2f02735671b4f4061a73513e9cf94c61d5b6329d7bb128e403ea8127";

    [Theory]
    [InlineData(false, 0, 70, "118e317e22a69f9b83790257dace3bf2e8b4d9493f7d8fac809325a2ab9d5c39", 10, 0)]
    [InlineData(false, 3, 130, "8d7b8201ee1a016b32a8af49a3b5784002bfaa41a38b90f4decc921bc9ccfbd7", 13, 1)]
    [InlineData(true, 0, 70, "118e317e22a69f9b83790257dace3bf2e8b4d9493f7d8fac809325a2ab9d5c39", 10, 0)]
    public void Every_tick_writes_the_DAC_like_the_original(bool retrace, int speed, int ticks, string expected,
        int position, int counter)
    {
        var rotation = new PaletteRotation();
        var menu = new MenuScreen(Fonts, new MenuSettings(PaletteSpeed: speed, PaletteUsesRetrace: retrace), _ => 0,
            (_, m) => m, rotation);

        Assert.Equal(Dac0, Sha(menu.Dac.Slice(90, 90)));
        Assert.Equal((30, 29, 1, 0, speed, true), (rotation.First, rotation.Span, rotation.Enabled, rotation.Position,
            rotation.Speed, rotation.Forward));
        var rows = new List<byte>();
        for (var t = 0; t < ticks; t++)
        {
            menu.RunPaletteRotation(rotation.Tick);
            rows.AddRange(menu.Dac.Slice(90, 90).ToArray());
        }

        Assert.Equal(expected, Sha(rows.ToArray()));
        Assert.Equal((position, counter), (rotation.Position, rotation.Counter));
    }

    [Fact]
    public void The_menu_after_a_battle_rotates_its_own_entries_again_in_the_direction_of_the_last_round()
    {
        var rotation = new PaletteRotation();
        var menu = new MenuScreen(Fonts, new MenuSettings(), _ => 0, (_, m) => m, rotation);
        menu.RunPaletteRotation(rotation.Tick * 3);

        // A round turned the direction and set its own record; the battle ends with the rotation off (O3:787B).
        rotation.TurnDirection();
        rotation.Set(RotationSetting.Over(new byte[768], 30, 49, 3));
        rotation.Set(RotationSetting.Off);

        menu.ResumeRotation();
        Assert.Equal((30, 29, 1, 0), (rotation.First, rotation.Span, rotation.Enabled, rotation.Position));
        menu.RunPaletteRotation(rotation.Tick * 2);
        Assert.False(rotation.Forward);
        Assert.Equal(new byte[] { 59, 0, 59 }, menu.Dac.Slice(90, 3).ToArray());
    }

    private static string Sha(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));
}
