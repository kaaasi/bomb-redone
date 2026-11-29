using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Round start of DOSBox session 4, point 3 (s4_30 with 2, s4_31 with 10 players, background None, walls NO; spur
/// bilder-s4-feld, docs/analyse/feld.md section 12, runde.md section 7 no. 3). RandSeed before O8:0984 was found once by
/// trying all 2^32 values against the margin height Random(150), the first tank and the whole field; here it is checked.
/// </summary>
public sealed class PlayfieldRoundStartPictureTests
{
    [GameDataTheory]
    [InlineData("s4_30_runde-2-spieler.png", 2, 0xF5A3FB9Eu, 75, 60)]
    [InlineData("s4_31_runde-10-spieler.png", 10, 0xB8101667u, 15, 4)]
    public void The_round_start_is_pixel_equal_with_its_seed(string name, int players, uint seed, int height, int margin)
    {
        var (pixels, _) = PlayfieldBackgroundPictureTests.Read(name);
        var options = new PlayfieldOptions(players, 0, 0, 0xFFFF, 2);

        Assert.True(new PlayfieldPrefilter(Background: 0, MarginHeight: height).Passes(seed, options, 2));
        var field = Playfield.Build(options, new TurboPascalRandom(seed));
        Assert.Equal(players, field.Tanks.Count);
        Assert.Empty(PlayfieldBackgroundPictureTests.Differences(pixels, field));

        // [ORIGINAL] O8:0BEC: margin 60 − (N − 2) · 7 columns at the left and right stay at the height Random(150).
        Assert.Equal(60 - (players - 2) * 7, margin);
        for (var x = 11; x < 11 + margin; x++)
        {
            Assert.Equal(2, pixels[(190 - height) * 320 + x]);
            Assert.NotEqual(2, pixels[(189 - height) * 320 + x]);
        }
    }

    /// <summary>
    /// #195: with None the round sets no DAC entry 30..59 and the rotor is off (O8:0984 record DS:3706), so the original
    /// shows there what earlier screens left: in s4_30/s4_31 the ramp of the main menu (O2:3B96), rotated by whole steps.
    /// No pixel of the screen uses these entries, so the picture is the same; the remake keeps them at 0
    /// (<see cref="PlayfieldScreen"/>, [APPROX]).
    /// </summary>
    [GameDataTheory]
    [InlineData("s4_30_runde-2-spieler.png", 2, 0xF5A3FB9Eu)]
    [InlineData("s4_31_runde-10-spieler.png", 10, 0xB8101667u)]
    public void With_None_DAC_30_to_59_keeps_the_ramp_of_the_menu(string name, int players, uint seed)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));
        Assert.DoesNotContain(pixels, v => v is >= MenuScreen.BackgroundFirstColor
            and < MenuScreen.BackgroundFirstColor + MenuScreen.BackgroundColorCount);
        Assert.InRange(PlayfieldRotationPictureTests.Step(PlayfieldRotationPictureTests.MenuRamp(),
            PlayfieldRotationPictureTests.Entries(palette)), 0, MenuScreen.BackgroundColorCount - 1);

        var field = Playfield.Build(new PlayfieldOptions(players, 0, 0, 0xFFFF, 2), new TurboPascalRandom(seed));
        var rotation = new PaletteRotation();
        rotation.Install(retrace: false);
        var screen = new PlayfieldScreen(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), field, new Wind(0, 0),
            Enumerable.Range(1, players).Select(i => $"Player {i}").ToArray(), rotation: rotation);
        Assert.Equal(0, rotation.Enabled);
        Assert.All(screen.Dac.Slice(3 * MenuScreen.BackgroundFirstColor, 3 * MenuScreen.BackgroundColorCount).ToArray(),
            v => Assert.Equal(0, v));
    }
}
