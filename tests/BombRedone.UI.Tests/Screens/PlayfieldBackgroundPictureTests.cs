using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Backgrounds of DOSBox session 4, point 2 (s4_14–s4_29, <c>BOMB PT</c>, 2 players, walls NO; spur bilder-s4-feld,
/// docs/analyse/feld.md section 11) against <see cref="Playfield.Build"/>. The pictures were taken before the first shot;
/// the two pictures of a background are pixel-equal and differ only in the rotated DAC 30..59. Pictures are never
/// committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldBackgroundPictureTests
{
    /// <summary>Frame and field of the playfield (everything Core draws; the header comes from the turn).</summary>
    private const int Left = 8, Top = 28, Right = 312, Bottom = 192;

    internal static (byte[] Pixels, byte[] Palette) Read(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    /// <summary>DAC 30..59 of a picture as 6-bit values.</summary>
    internal static int[] Entries(byte[] palette) =>
        [.. palette.AsSpan(90, 90).ToArray().Select(v => v >> 2)];

    internal static Playfield Build(uint seed, int background) =>
        Playfield.Build(new PlayfieldOptions(2, 0, background, 0xFFFF, 2), new TurboPascalRandom(seed));

    /// <summary>Pixels of frame and field that differ between the picture and the playfield.</summary>
    internal static List<(int X, int Y, byte Picture, byte Field)> Differences(byte[] picture, Playfield field)
    {
        var result = new List<(int, int, byte, byte)>();
        for (var y = Top; y <= Bottom; y++)
        {
            for (var x = Left; x <= Right; x++)
            {
                var expected = picture[y * 320 + x];
                var actual = field.Screen[x, y];
                if (expected != actual)
                    result.Add((x, y, expected, actual));
            }
        }

        return result;
    }

    /// <summary>
    /// The support values of U431:000C seen in a rotated DAC: for each window k = 0..9 and each order of the three
    /// gradients the values at entries k, k + 10, k + 20 (the picture fixes the rotation only modulo 10).
    /// </summary>
    internal static IEnumerable<int[]> SupportCandidates(int[] entries)
    {
        for (var k = 0; k < 10; k++)
        {
            for (var r = 0; r < 3; r++)
            {
                var points = new int[9];
                for (var i = 0; i < 3; i++)
                {
                    var e = (k + 10 * ((i + r) % 3)) % 30;
                    for (var c = 0; c < 3; c++)
                        points[3 * i + c] = entries[3 * e + c];
                }

                yield return points;
            }
        }
    }

    /// <summary>
    /// Gradient backgrounds: the nine support values read from the DAC give the low 22 bits of RandSeed before
    /// U431:000C (<see cref="SeedSearch.GradientSeeds"/>); of the 1024 seeds per solution (and the 30 readings of the
    /// support values) exactly one builds the pictured field – terrain and tanks included. Found once by trying all of
    /// them (feld.md section 11); here the found seed is checked.
    /// </summary>
    [GameDataTheory]
    [InlineData("s4_17_hg-b-colorbars-1.png", "s4_18_hg-b-colorbars-2.png", 2, 0x457732DDu, new[] { 53, 16, 3, 16, 5, 62, 10, 12, 13 })]
    [InlineData("s4_19_hg-c-circles-1.png", "s4_20_hg-c-circles-2.png", 3, 0x2EC6F59Du, new[] { 47, 8, 15, 6, 16, 29, 43, 0, 27 })]
    [InlineData("s4_21_hg-d-spreading-1.png", "s4_22_hg-d-spreading-2.png", 4, 0x20BE15C0u, new[] { 45, 62, 27, 27, 32, 33, 50, 37, 3 })]
    [InlineData("s4_24_hg-f-static-1.png", "s4_25_hg-f-static-2.png", 6, 0x3DB85447u, new[] { 6, 54, 16, 34, 39, 27, 3, 19, 22 })]
    [InlineData("s4_26_hg-g-rectangles-1.png", "s4_27_hg-g-rectangles-2.png", 7, 0x9C663F32u, new[] { 37, 30, 12, 7, 50, 39, 29, 31, 42 })]
    [InlineData("s4_28_hg-h-asterisk-1.png", "s4_29_hg-h-asterisk-2.png", 8, 0x2081059Bu, new[] { 1, 41, 11, 3, 47, 47, 4, 25, 56 })]
    public void A_gradient_background_is_pixel_equal_with_the_seed_its_palette_gives(string first, string second, int number,
        uint seed, int[] points)
    {
        var (pixels, palette) = Read(first);
        var (pixels2, palette2) = Read(second);
        Assert.Equal(pixels, pixels2);

        Assert.Contains(SupportCandidates(Entries(palette)), p => p.SequenceEqual(points));
        Assert.Contains(seed, SeedSearch.GradientSeeds(points));

        var field = Build(seed, number);
        Assert.Equal(number, field.BackgroundNumber);
        Assert.Empty(Differences(pixels, field));

        // The DAC of both pictures is a window of the buffer the round starts the rotation with.
        var rotation = field.Rotation(0);
        Assert.NotNull(rotation.Buffer);
        Assert.InRange(Window(rotation.Buffer, Entries(palette)), 0, 29);
        Assert.InRange(Window(rotation.Buffer, Entries(palette2)), 0, 29);
    }

    /// <summary>Position k of the rotor whose window of <paramref name="buffer"/> is <paramref name="entries"/>, or −1.</summary>
    internal static int Window(byte[] buffer, int[] entries)
    {
        var count = buffer.Length / 6;
        for (var k = 0; k < count; k++)
        {
            if (Enumerable.Range(0, 3 * count).All(i => buffer[3 * k + i] == entries[i]))
                return k;
        }

        return -1;
    }

    /// <summary>
    /// Sky (E, s4_23): no Random in the background, so the seed stays unknown (R2-D3 fallback D: shape and statistics,
    /// [APPROX]). [ORIGINAL] O8:04AC: DAC 30 + i = (i, 0, 63 − i) for i = 0..19, unrotated (record "off"); every visible
    /// pixel of the sky lies on the line colour (y − 30) div 8 + 30 that Backgrounds draws; two tanks on terrain colour 2.
    /// </summary>
    [GameDataTheory]
    [InlineData("s4_23_hg-e-bluesky.png")]
    [InlineData("s4_14_hg-n-none.png")]
    public void Sky_shows_its_fixed_ramp_and_lines(string name)
    {
        var (pixels, palette) = Read(name);
        var entries = Entries(palette);
        for (var i = 0; i < 20; i++)
            Assert.Equal([i, 0, 63 - i], entries[(3 * i)..(3 * i + 3)]);

        var sky = new IndexBuffer();
        Backgrounds.Draw(5, sky, new IndexBuffer(), new VgaPalette(), new TurboPascalRandom(0));
        var visible = 0;
        for (var y = 31; y <= 189; y++)
        {
            for (var x = 11; x <= 309; x++)
            {
                var v = pixels[y * 320 + x];
                if (v < 30)
                    continue;
                visible++;
                Assert.Equal(sky[x, y], v);
            }
        }

        Assert.True(visible > 10000);
        Assert.Equal([2, 20, 21], pixels.Where((v, i) => i % 320 is >= 11 and <= 309 && i / 320 is >= 31 and <= 189 && v is > 0 and < 30)
            .Distinct().Order().Select(v => (int)v));
    }

    /// <summary>
    /// Finding (feld.md section 11): the picture taken as "N" (None) shows Sky like s4_23, with other terrain. The original
    /// draws nothing for background 0 (O8:0000, probe feld.py case 0), so the picture is no evidence for None; the remake
    /// keeps None empty.
    /// </summary>
    [GameDataFact]
    public void The_picture_taken_as_None_shows_Sky_with_another_terrain()
    {
        var (none, nonePalette) = Read("s4_14_hg-n-none.png");
        var (sky, skyPalette) = Read("s4_23_hg-e-bluesky.png");

        Assert.Equal(Entries(skyPalette)[..60], Entries(nonePalette)[..60]);
        Assert.NotEqual(sky, none);
        Assert.Contains(none, v => v is >= 30 and < 50);
    }

    /// <summary>
    /// Stars (A, s4_15/s4_16): Random(500), x, y and colour of the stars give RandSeed only by trying all 2^32 values
    /// (found once, feld.md section 11): 329B541F (634 stars). The search first gave 5CB47997, which draws only the last
    /// 578 of them and ends in the same RandSeed (its Random(500) is the colour of star 56); the 43 visible stars it
    /// misses led to the true start.
    /// </summary>
    [GameDataFact]
    public void Stars_are_pixel_equal_with_the_seed_found_from_the_stars()
    {
        var (pixels, palette) = Read("s4_15_hg-a-starry-1.png");
        var (pixels2, palette2) = Read("s4_16_hg-a-starry-2.png");
        Assert.Equal(pixels, pixels2);

        var field = Build(0x329B541F, 1);
        Assert.Empty(Differences(pixels, field));

        // The shorter run of the same sequence: same terrain and tanks, 43 visible stars fewer.
        var alias = Differences(pixels, Build(0x5CB47997, 1));
        Assert.Equal(43, alias.Count);
        Assert.All(alias, d => Assert.Equal(0, d.Field));

        var rotation = field.Rotation(0);
        Assert.NotNull(rotation.Buffer);
        Assert.Equal(19, rotation.Span);
        Assert.InRange(Window(rotation.Buffer, Entries(palette)), 0, 19);
        Assert.InRange(Window(rotation.Buffer, Entries(palette2)), 0, 19);
    }
}
