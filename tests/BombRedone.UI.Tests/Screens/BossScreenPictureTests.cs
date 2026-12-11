using System.IO.Compression;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The boss screen against the DOSBox picture s5_13 (session 5, A7: F10, 640 × 400 text mode) with the 8 × 16 font of
/// DOSBox 0.74-3 from the reference repository (decision B2 = A). Pictures and font are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class BossScreenPictureTests
{
    [GameDataFact]
    public void Boss_screen_is_pixel_equal_to_s5_13()
    {
        var font = BossFont.Load(BitmapFontSubstitute.Create());
        Assert.True(font.IsReference,
            $"{BossFont.ReferenceFileName} not found; load it with tools/claude/fetch-reference.sh (folder schriften).");
        var (pixels, palette) = ReadTextModePicture(PlayfieldSession.PicturePath("s5_13_a7-boss-schein-dos.png"));

        var surface = new Surface(BossScreen.Width, BossScreen.Height);
        new BossScreen(font, null, () => null).Draw(surface);

        var differences = new List<(int X, int Y, byte Picture, byte Screen)>();
        for (var y = 0; y < BossScreen.Height; y++)
        {
            for (var x = 0; x < BossScreen.Width; x++)
            {
                if (pixels[y * BossScreen.Width + x] != surface[x, y])
                    differences.Add((x, y, pixels[y * BossScreen.Width + x], surface[x, y]));
            }
        }

        Assert.True(differences.Count == 0, $"{differences.Count} pixels differ, first: " +
            string.Join(" ", differences.Take(30).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
        for (var i = 0; i < BossScreen.TextColors.Count; i++)
        {
            var rgb = surface.Palette[i];
            Assert.Equal((palette[3 * i], palette[3 * i + 1], palette[3 * i + 2]),
                ((byte)rgb, (byte)(rgb >> 8), (byte)(rgb >> 16)));
        }
    }

    /// <summary>
    /// The 640 × 400 DOSBox picture: 8-bit indexed PNG without interlace, indices and PLTE (as
    /// <see cref="PlayfieldSession.ReadPicture"/>, which takes 320 × 200 only).
    /// </summary>
    private static (byte[] Pixels, byte[] Palette) ReadTextModePicture(string path)
    {
        const int width = BossScreen.Width, height = BossScreen.Height;
        var data = File.ReadAllBytes(path);
        var palette = Array.Empty<byte>();
        using var idat = new MemoryStream();
        for (var p = 8; p < data.Length;)
        {
            var length = (data[p] << 24) | (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3];
            var type = System.Text.Encoding.ASCII.GetString(data, p + 4, 4);
            var chunk = data.AsSpan(p + 8, length);
            if (type == "IHDR")
            {
                Assert.Equal((width, height), ((chunk[0] << 24) | (chunk[1] << 16) | (chunk[2] << 8) | chunk[3],
                    (chunk[4] << 24) | (chunk[5] << 16) | (chunk[6] << 8) | chunk[7]));
                Assert.Equal((8, 3, 0), (chunk[8], chunk[9], chunk[12]));
            }
            else if (type == "PLTE")
            {
                palette = chunk.ToArray();
            }
            else if (type == "IDAT")
            {
                idat.Write(chunk);
            }

            p += 12 + length;
        }

        idat.Position = 0;
        using var inflated = new MemoryStream();
        using (var z = new ZLibStream(idat, CompressionMode.Decompress))
            z.CopyTo(inflated);
        var raw = inflated.ToArray();
        var pixels = new byte[width * height];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (width + 1)];
            for (var x = 0; x < width; x++)
            {
                int a = x > 0 ? pixels[y * width + x - 1] : 0, b = y > 0 ? pixels[(y - 1) * width + x] : 0;
                var c = x > 0 && y > 0 ? pixels[(y - 1) * width + x - 1] : 0;
                int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
                var predictor = filter switch
                {
                    0 => 0,
                    1 => a,
                    2 => b,
                    3 => (a + b) / 2,
                    4 => pa <= pb && pa <= pc ? a : pb <= pc ? b : c,
                    _ => throw new InvalidDataException($"PNG filter {filter}"),
                };
                pixels[y * width + x] = (byte)(raw[y * (width + 1) + 1 + x] + predictor);
            }
        }

        return (pixels, palette);
    }
}
