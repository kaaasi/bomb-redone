using System.IO.Compression;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Comparisons with the pictures of DOSBox session 9 (spur abgleich-s9, docs/analyse/bildvergleich-s9.md): all 64 000
/// indices except the mouse cursor of the recording (it is not part of the game's screen: the box of 12 × 17 pixels from
/// the hot spot of the driver, which is the black pixel up left of the white tip the README names, bildvergleich-s9.md §1) and the DAC of the used colours (Stars 30..49 only as a rotation). Pictures are never committed
/// (AGENTS.md 2.1).
/// </summary>
internal static class S9Pictures
{
    /// <summary>The differing pixels outside the cursor box at <paramref name="cursor"/>.</summary>
    public static List<(int X, int Y, byte Picture, byte Ours)> Differences(byte[] picture, byte[] ours, (int X, int Y)? cursor) =>
        [.. S7Pictures.Differences(picture, ours).Where(d => !InCursor(d.X, d.Y, cursor))];

    private static bool InCursor(int x, int y, (int X, int Y)? cursor) =>
        cursor is { } c && x - c.X is >= 0 and < 12 && y - c.Y is >= 0 and < 17;

    /// <summary>
    /// The screen equals the picture outside the cursor box; the cursor itself must show where the README puts the hot spot
    /// (the first differing pixel lies in its box) unless <paramref name="cursor"/> is null.
    /// </summary>
    public static void AssertScreen(string name, byte[] ours, ReadOnlySpan<byte> dac, (int X, int Y)? cursor, ITestOutputHelper? output)
    {
        var (pixels, palette) = S7Pictures.Read(name);
        var all = S7Pictures.Differences(pixels, ours);
        var diff = Differences(pixels, ours, cursor);
        output?.WriteLine($"{name}: {all.Count} pixels differ, {diff.Count} outside the cursor " +
            string.Join(" ", diff.Take(16).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Ours}")));
        Assert.Empty(diff);
        if (cursor is not null)
            Assert.NotEmpty(all);
        Assert.Empty(S5Session.DacDifferencesStars(pixels, palette, dac));
    }

    /// <summary>
    /// A screen outside the playfield (rating, dialog) equals the picture except a cursor box: the box starts one pixel up left
    /// of the first differing pixel (the white tip, or its black edge). Returns that hot spot, null without a difference.
    /// </summary>
    public static (int X, int Y)? AssertMenu(string name, byte[] ours, ITestOutputHelper? output, byte[]? dac = null)
    {
        var (pixels, palette) = S7Pictures.Read(name);
        var first = Enumerable.Range(0, pixels.Length).FirstOrDefault(i => pixels[i] != ours[i], -1);
        (int X, int Y)? cursor = first < 0 ? null : (first % 320 - 1, first / 320 - 1);
        var diff = Differences(pixels, ours, cursor);
        output?.WriteLine($"{name}: cursor {cursor}, {diff.Count} pixels outside it " +
            string.Join(" ", diff.Take(16).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Ours}")));
        Assert.Empty(diff);
        if (dac is not null)
        {
            // As S7Pictures.AssertMenu: the colours of lines and texts (0 and the bars 30..59 come from the round before).
            var colours = pixels.Select(p => (int)p).Distinct().Where(c => c is > 0 and (< 30 or >= 60));
            Assert.Equal([], colours.Where(c => !palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.AsSpan(3 * c, 3)))));
        }

        return cursor;
    }

    /// <summary>
    /// The frames of a video against the remake screens (<see cref="S5VideoMatch"/>, field only) with the box of a cursor left
    /// out in both (the pointer of the mouse player stays where it fired).
    /// </summary>
    public static S7Pictures.VideoResult Video(string name, List<byte[]> screens, (int X, int Y)? cursor, ITestOutputHelper? output)
    {
        var video = S5Video.Read(PlayfieldSession.PicturePath(name));
        var masked = video.Select(f => f with { Pixels = Masked(f.Pixels, cursor) }).ToList();
        var matches = S5VideoMatch.Matches([.. screens.Select(s => Masked(s, cursor))], masked);
        var matched = matches.Select(m => m.Video).ToHashSet();
        var runs = new List<string>();
        int? start = null;
        for (var v = 0; v <= video.Count; v++)
        {
            var gap = v < video.Count && !matched.Contains(v);
            if (gap && start is null)
                start = v;
            if (!gap && start is not null)
            {
                runs.Add($"{start}-{v - 1}");
                start = null;
            }
        }

        output?.WriteLine($"{name}: {video.Count} frames, {screens.Count} screens, {matches.Count} matches, " +
            $"last {matches.LastOrDefault()}, without partner {string.Join(" ", runs.Take(20))}");
        return new S7Pictures.VideoResult(name, video, matches);
    }

    private static byte[] Masked(byte[] pixels, (int X, int Y)? cursor)
    {
        if (cursor is not { } c)
            return pixels;
        var copy = pixels.ToArray();
        for (var y = Math.Max(0, c.Y); y < Math.Min(200, c.Y + 17); y++)
        {
            for (var x = Math.Max(0, c.X); x < Math.Min(320, c.X + 12); x++)
                copy[y * 320 + x] = 0;
        }

        return copy;
    }

    /// <summary>
    /// The DOSBox picture of the text screen after the program end (640 × 400, 80 × 25 cells of 8 × 16) holds the lines of
    /// the end result: each cell read back as the character of the DOSBox font whose pixels it shows and the text colour of
    /// its pixels; the lines must stand one under the other in the picture with their colours (trailing blanks aside).
    /// </summary>
    public static void AssertTextScreen(string name, IReadOnlyList<TextLine> lines, ITestOutputHelper? output)
    {
        var (width, height, pixels, palette) = ReadPng(PlayfieldSession.PicturePath(name));
        Assert.Equal((640, 400), (width, height));
        var fontPath = BitmapFontSource.DefaultSearchDirectories().Select(d => Path.Combine(d, BossFont.ReferenceFileName))
            .FirstOrDefault(File.Exists) ?? throw new InvalidOperationException("DOSBox font missing (tools/claude/fetch-reference.sh).");
        var font = BossFont.ReadReference(fontPath);
        var glyphs = new Dictionary<string, byte>();
        for (var code = 255; code >= 0; code--)
            glyphs[Convert.ToHexString(font.GetRows((byte)code))] = (byte)code;

        var rows = new List<(string Text, byte[] Colors)>();
        for (var row = 0; row < 25; row++)
        {
            var text = new char[80];
            var colors = new byte[80];
            for (var column = 0; column < 80; column++)
            {
                var mask = new byte[16];
                var rgb = new HashSet<(byte, byte, byte)>();
                for (var y = 0; y < 16; y++)
                {
                    for (var x = 0; x < 8; x++)
                    {
                        var i = pixels[(16 * row + y) * width + 8 * column + x];
                        var c = (palette[3 * i], palette[3 * i + 1], palette[3 * i + 2]);
                        if (c == (0, 0, 0))
                            continue;
                        mask[y] |= (byte)(0x80 >> x);
                        rgb.Add(c);
                    }
                }

                Assert.True(glyphs.TryGetValue(Convert.ToHexString(mask), out var code), $"cell ({column}, {row}) is no character");
                text[column] = code == 0xC4 ? '─' : (char)code;
                colors[column] = rgb.Count == 0 ? (byte)0 : (byte)BossScreen.TextColors.ToList()
                    .FindIndex(t => rgb.Single() == ((byte)(t.Red << 2 | t.Red >> 4), (byte)(t.Green << 2 | t.Green >> 4), (byte)(t.Blue << 2 | t.Blue >> 4)));
            }

            rows.Add((new string(text).Replace('\0', ' '), colors));
            output?.WriteLine($"{row,2}: {rows[^1].Text.TrimEnd()}");
        }

        var first = Enumerable.Range(0, 25 - lines.Count + 1).Single(r => Enumerable.Range(0, lines.Count)
            .All(k => rows[r + k].Text.TrimEnd() == lines[k].Text.TrimEnd()));
        for (var k = 0; k < lines.Count; k++)
        {
            for (var column = 0; column < lines[k].Text.Length; column++)
            {
                if (lines[k].Text[column] != ' ')
                    Assert.Equal(lines[k].Colors[column], rows[first + k].Colors[column]);
            }
        }

        output?.WriteLine($"{name}: the {lines.Count} lines of the end result from row {first}");
    }

    /// <summary>An 8-bit palette PNG of any size (as PlayfieldSession.ReadPicture, which takes 320 × 200 only).</summary>
    private static (int Width, int Height, byte[] Pixels, byte[] Palette) ReadPng(string path)
    {
        var data = File.ReadAllBytes(path);
        int width = 0, height = 0;
        var palette = Array.Empty<byte>();
        using var idat = new MemoryStream();
        for (var p = 8; p < data.Length;)
        {
            var length = (data[p] << 24) | (data[p + 1] << 16) | (data[p + 2] << 8) | data[p + 3];
            var type = System.Text.Encoding.ASCII.GetString(data, p + 4, 4);
            var chunk = data.AsSpan(p + 8, length);
            switch (type)
            {
                case "IHDR":
                    width = (chunk[0] << 24) | (chunk[1] << 16) | (chunk[2] << 8) | chunk[3];
                    height = (chunk[4] << 24) | (chunk[5] << 16) | (chunk[6] << 8) | chunk[7];
                    Assert.Equal((8, 3, 0), (chunk[8], chunk[9], chunk[12]));
                    break;
                case "PLTE":
                    palette = chunk.ToArray();
                    break;
                case "IDAT":
                    idat.Write(chunk);
                    break;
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
                var predictor = filter switch
                {
                    0 => 0,
                    1 => a,
                    2 => b,
                    3 => (a + b) / 2,
                    4 => Paeth(a, b, c),
                    _ => throw new InvalidDataException($"PNG filter {filter}"),
                };
                pixels[y * width + x] = (byte)(raw[y * (width + 1) + 1 + x] + predictor);
            }
        }

        return (width, height, pixels, palette);

        static int Paeth(int a, int b, int c)
        {
            int pa = Math.Abs(b - c), pb = Math.Abs(a - c), pc = Math.Abs(a + b - 2 * c);
            return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
        }
    }
}
