using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Finding of spur bilder-s5 (docs/analyse/bildvergleich-s5.md section 5, s5_76/s5_77): while a window covers the field
/// (MIRV dialog, tank info) the turn writes DAC entries in Core (O4:13D4 marks the chosen line in DAC 130..134 with
/// (63, 22, 22), the others (0, 0, 44)); the screen must show them although it does not take the field pixels.
/// Synthetic fonts and field, no original data.
/// </summary>
public sealed class PlayfieldWindowDacS5Tests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    [Fact]
    public void Dac_entries_of_the_turn_reach_the_screen_while_the_mirv_dialog_is_open()
    {
        var random = new TurboPascalRandom(0x12345678);
        var field = Playfield.Build(new PlayfieldOptions(2, 0, 0, 0xFFFF, 2, false), random);
        var wind = Wind.Choose(2, random);
        var screen = new PlayfieldScreen(Fonts, field, wind, ["Player 1", "Player 2"]);
        var view = new PlayfieldTurnView(screen, Fonts, wind);

        view.ShowMirvPage(1);
        Assert.True(view.WindowOpen);
        var covered = screen.Screen.Pixels.ToArray();
        field.Palette.Set(130, 63, 22, 22);
        field.Palette.Set(131, 0, 0, 44);
        field.Screen.Pixels[150 * 320 + 160] ^= 0xFF;
        view.Refresh();

        Assert.Equal([63, 22, 22, 0, 0, 44], screen.Dac.Slice(3 * 130, 6).ToArray());
        // One screen memory (decision R4-B3): a pixel Core writes shows over the window as on the VGA.
        covered[150 * 320 + 160] ^= 0xFF;
        Assert.Equal(covered, screen.Screen.Pixels.ToArray());
    }
}
