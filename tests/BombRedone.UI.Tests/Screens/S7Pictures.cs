using BombRedone.Core.Economy;
using BombRedone.Core.Playfield;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Comparisons with the pictures of DOSBox session 7, blocks B–E (spur abgleich-s7, docs/analyse/bildvergleich-s7.md):
/// the playfield as in bilder-s5 (all 64 000 indices, DAC of the used colours, Stars rotor only as a rotation) and the
/// status screen and shop after a round as in <see cref="ScoreScreenS5Tests"/>. Pictures are never committed (AGENTS.md
/// 2.1).
/// </summary>
internal static class S7Pictures
{
    public static (byte[] Pixels, byte[] Palette) Read(string name) =>
        PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name));

    /// <summary>The differing pixels (x, y, picture, ours) of the whole screen.</summary>
    public static List<(int X, int Y, byte Picture, byte Ours)> Differences(byte[] picture, byte[] ours) =>
        [.. Enumerable.Range(0, picture.Length).Where(i => picture[i] != ours[i])
            .Select(i => (i % 320, i / 320, picture[i], ours[i]))];

    /// <summary>The screen of the turn now (turn started) equals the picture: all pixels, DAC of the used colours.</summary>
    public static void AssertScreen(string name, S5Session session, ITestOutputHelper? output = null)
    {
        session.StartTurn();
        AssertPixels(name, session.Picture(), session.Screen.Dac, output);
    }

    /// <summary>The screen now (inside the round loop, without refreshing the turn view) equals the picture.</summary>
    public static void AssertPixels(string name, byte[] ours, ReadOnlySpan<byte> dac, ITestOutputHelper? output = null)
    {
        var (pixels, palette) = Read(name);
        var diff = Differences(pixels, ours);
        output?.WriteLine($"{name}: {diff.Count} pixels differ " +
            string.Join(" ", diff.Take(12).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Ours}")));
        Assert.Empty(diff);
        Assert.Empty(S5Session.DacDifferencesStars(pixels, palette, dac));
    }

    /// <summary>The status screen of the records equals the picture except the mouse cursor (11 × 16 at its first pixel).</summary>
    public static ScoreScreen AssertStatus(string name, IEnumerable<PlayerAccount> accounts, int gamesPlayed, int gamesTotal,
        (int X, int Y)? cursor, ITestOutputHelper? output = null)
    {
        var screen = new ScoreScreen(Fonts(), [.. accounts.Select(a => new ScoreLine(a, Color(a.Number)))], gamesPlayed,
            gamesTotal, buttons: true, (_, _, _) => null);
        AssertMenu(name, screen.Screen.Pixels, screen.Dac.ToArray(), cursor, output);
        return screen;
    }

    /// <summary>
    /// A screen outside the playfield (status, shop) equals the picture except the mouse cursor of the recording (black and
    /// white, 11 × 16 at its hot spot, the first differing pixel); DAC of the lines and texts (0 and the bars 30..59 come
    /// from the round before).
    /// </summary>
    public static void AssertMenu(string name, byte[] ours, byte[] dac, (int X, int Y)? cursor, ITestOutputHelper? output = null)
    {
        var (pixels, palette) = Read(name);
        var first = Enumerable.Range(0, pixels.Length).FirstOrDefault(i => pixels[i] != ours[i], -1);
        var (cx, cy) = cursor ?? (-100, -100);
        var diff = Enumerable.Range(0, pixels.Length)
            .Where(i => pixels[i] != ours[i] && !(i % 320 - cx is >= 0 and < 11 && i / 320 - cy is >= 0 and < 16))
            .Select(i => (X: i % 320, Y: i / 320)).ToList();
        output?.WriteLine($"{name}: first difference {(first < 0 ? "none" : $"({first % 320},{first / 320})")}, " +
            $"{diff.Count} outside the cursor " + string.Join(" ", diff.Take(12)));
        Assert.Equal(cursor, first < 0 ? null : (first % 320, first / 320));
        Assert.Empty(diff);
        var colours = pixels.Select(p => (int)p).Distinct().Where(c => c is > 0 and (< 30 or >= 60));
        Assert.Equal([], colours.Where(c => !palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.AsSpan(3 * c, 3)))));
    }

    /// <summary>A video of the session against remake screens: its frames and the pairs (video frame, screen) in order.</summary>
    internal sealed record VideoResult(string Name, List<S5VideoFrame> Video, List<(int Video, int Remake)> Matches)
    {
        public int Frames => Video.Count;
    }

    /// <summary>
    /// Matches the frames of <paramref name="name"/> with <paramref name="screens"/> (<see cref="S5VideoMatch"/>: frame and
    /// field, indices only); writes the frame count, the matches and the unmatched runs.
    /// </summary>
    /// <param name="cursor">
    /// Top left of a mouse cursor that stays in the field during the video (block D): its 11 × 16 box is left out of the
    /// comparison in the frames and the screens.
    /// </param>
    public static VideoResult Video(string name, List<byte[]> screens, ITestOutputHelper? output = null,
        (int X, int Y)? cursor = null)
    {
        var video = S5Video.Read(PlayfieldSession.PicturePath(name));
        var matches = cursor is { } c
            ? S5VideoMatch.Matches([.. screens.Select(s => Masked(s, c))], [.. video.Select(f => f with { Pixels = Masked(f.Pixels, c) })])
            : S5VideoMatch.Matches(screens, video);
        if (output is not null)
        {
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

            output.WriteLine($"{name}: {video.Count} frames, {screens.Count} screens, {matches.Count} matches, " +
                $"last {matches.LastOrDefault()}, without partner {string.Join(" ", runs.Take(20))}");
        }

        return new VideoResult(name, video, matches);
    }

    private static byte[] Masked(byte[] pixels, (int X, int Y) cursor)
    {
        var copy = pixels.ToArray();
        for (var y = cursor.Y; y < Math.Min(200, cursor.Y + 16); y++)
        {
            for (var x = cursor.X; x < Math.Min(320, cursor.X + 11); x++)
                copy[y * 320 + x] = 0;
        }

        return copy;
    }

    /// <summary>The last frame of the video is the status picture (the cursor of the recording sits in both).</summary>
    public static void AssertLastFrameIsMenu(VideoResult video, string picture, ITestOutputHelper? output = null)
    {
        var (pixels, _) = Read(picture);
        var diff = Differences(pixels, video.Video[^1].Pixels);
        output?.WriteLine($"{video.Name} last frame against {picture}: {diff.Count} pixels differ");
        Assert.Empty(diff);
    }

    /// <summary>
    /// The last frame of the video is the status screen of the records (no still picture of it); the mouse cursor of the
    /// recording (11 × 16 from the first differing pixel) is left out.
    /// </summary>
    public static void AssertStatusFrame(VideoResult video, IEnumerable<PlayerAccount> accounts, int gamesPlayed, int gamesTotal,
        ITestOutputHelper? output = null)
    {
        var screen = new ScoreScreen(Fonts(), [.. accounts.Select(a => new ScoreLine(a, Color(a.Number)))], gamesPlayed,
            gamesTotal, buttons: true, (_, _, _) => null);
        var ours = screen.Screen.Pixels;
        var frame = video.Video[^1].Pixels;
        var first = Enumerable.Range(0, frame.Length).FirstOrDefault(i => frame[i] != ours[i], -1);
        var (cx, cy) = first < 0 ? (-100, -100) : (first % 320, first / 320);
        var diff = Enumerable.Range(0, frame.Length)
            .Where(i => frame[i] != ours[i] && !(i % 320 - cx is >= 0 and < 11 && i / 320 - cy is >= 0 and < 16)).ToList();
        output?.WriteLine($"{video.Name} last frame against the status: cursor ({cx},{cy}), {diff.Count} pixels outside it");
        Assert.Empty(diff);
    }

    public static ShopFonts Fonts()
    {
        var fontPath = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException("Reference font missing (tools/claude/fetch-reference.sh).");
        return ShopFonts.Load(TestGameData.Load(), BitmapFontSource.ReadReference(fontPath));
    }

    public static (int, int, int) Color(int number)
    {
        var (r, g, b) = Playfield.ColorDivisors[number - 1];
        return (63 / r, 63 / g, 63 / b);
    }
}
