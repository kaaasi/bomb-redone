using BombRedone.Core.Graphics;
using BombRedone.Core.Playfield;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Palette rotation in the pictures of DOSBox session 4 with <c>BOMB PT</c> (spur bilder-s4-feld, #39, docs/analyse/feld.md
/// section 10): the main menu s4_08–s4_10 and the playfield s4_11/s4_12 differ only in DAC 30..59, and each DAC is a window
/// of the doubled buffer the rotor 0C79:00E3 steps through (menu: the ramp (i, 0, i) of O2:3B96; playfield: the gradients of
/// U431:000C, background Spread). Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldRotationPictureTests
{
    private static readonly string[] MenuPictures =
        ["s4_08_pt-hauptmenue-1.png", "s4_09_pt-hauptmenue-2.png", "s4_10_pt-hauptmenue-3.png"];

    private static readonly string[] FieldPictures = ["s4_11_pt-spiel-1.png", "s4_12_pt-spiel-2.png"];

    [GameDataFact]
    public void The_menu_pictures_with_PT_show_the_ramp_of_the_menu_rotated_by_whole_steps()
    {
        var ramp = MenuRamp();
        var pictures = MenuPictures.Select(Read).ToArray();
        Assert.All(pictures, p => Assert.Equal(pictures[0].Pixels, p.Pixels));
        Assert.Equal([10, 5, 26], pictures.Select(p => Step(ramp, Entries(p.Palette))));
    }

    [GameDataFact]
    public void The_playfield_pictures_with_PT_show_the_gradients_of_U431_000C_rotated_by_whole_steps()
    {
        var pictures = FieldPictures.Select(Read).ToArray();
        Assert.Equal(pictures[0].Pixels, pictures[1].Pixels);

        // Spread (4) draws only the even entries (k mod 15) · 2 + 30 (feld.md section 3a).
        Assert.All(pictures[0].Pixels.Where(v => v is >= 30 and < 60), v => Assert.Equal(0, v % 2));

        // The three gradients close a cycle, so a window is found for k, k + 10 and k + 20: the picture fixes the
        // step modulo 10 and the support values up to their order.
        var steps = pictures.Select(p =>
        {
            var entries = Entries(p.Palette);
            var found = Enumerable.Range(0, 30).Where(k => Gradient(Unrotate(entries, k)).SequenceEqual(Unrotate(entries, k)))
                .ToArray();
            Assert.Equal(3, found.Length);
            Assert.Equal([found[0], found[0] + 10, found[0] + 20], found);
            return found[0];
        }).ToArray();

        // Same buffer in both pictures: the second is the first 12 steps further forward (or 18 back).
        Assert.Equal(12, Step(Entries(pictures[0].Palette), Entries(pictures[1].Palette)));
        Assert.Equal(2, (steps[1] - steps[0] + 10) % 10);
    }

    /// <summary>The ramp (i, 0, i) for i = 30..59 that O2:3B96 writes to DAC 30..59 (buffer of the menu rotor).</summary>
    internal static byte[] MenuRamp()
    {
        var ramp = new byte[MenuScreen.BackgroundColorCount * 3];
        for (var i = 0; i < MenuScreen.BackgroundColorCount; i++)
        {
            ramp[3 * i] = (byte)(30 + i);
            ramp[3 * i + 2] = (byte)(30 + i);
        }

        return ramp;
    }

    private static (byte[] Pixels, byte[] Palette) Read(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    /// <summary>DAC 30..59 of a DOSBox picture as 6-bit values (DOSBox writes v · 4 into the PNG palette).</summary>
    internal static byte[] Entries(byte[] palette) =>
        [.. palette.AsSpan(3 * MenuScreen.BackgroundFirstColor, 3 * MenuScreen.BackgroundColorCount).ToArray().Select(v => (byte)(v >> 2))];

    /// <summary>Step k of the rotor: DAC 30 + m = buffer entry (m + k) mod 30, or −1.</summary>
    internal static int Step(byte[] buffer, byte[] dac)
    {
        for (var k = 0; k < 30; k++)
        {
            if (Unrotate(dac, k).SequenceEqual(buffer))
                return k;
        }

        return -1;
    }

    /// <summary>Buffer entry j = DAC 30 + (j − k) mod 30.</summary>
    private static byte[] Unrotate(byte[] dac, int k)
    {
        var result = new byte[90];
        for (var j = 0; j < 30; j++)
            dac.AsSpan(3 * ((j - k + 30) % 30), 3).CopyTo(result.AsSpan(3 * j));
        return result;
    }

    /// <summary>The 30 entries of U431:000C for the support values taken at entries 0, 10 and 20 of the buffer.</summary>
    private static byte[] Gradient(byte[] buffer)
    {
        int[] points = [buffer[0], buffer[1], buffer[2], buffer[30], buffer[31], buffer[32], buffer[60], buffer[61], buffer[62]];
        var palette = new VgaPalette();
        Backgrounds.GradientPalette(palette, points);
        return palette.Rgb.Slice(3 * Backgrounds.FirstColor, 90).ToArray();
    }
}
