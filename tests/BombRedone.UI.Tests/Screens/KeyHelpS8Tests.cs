using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 8, block C (docs/analyse/bildvergleich-s8.md §4): the key overview "Control List" (F1 in a round) over the
/// recorded round for a mouse, a keyboard and a computer player. The overview is built over the picture right before F1
/// (the mouse is off while it is open, U431); it must equal the picture of the open overview in all 64 000 indices, keep
/// the DAC of the colours it draws, stay open on F1 and give back the screen before it when it closes. Pictures are never
/// committed (AGENTS.md 2.1).
/// </summary>
public sealed class KeyHelpS8Tests(ITestOutputHelper output)
{
    private static BitmapFont ReferenceFont()
    {
        var path = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException("Reference font missing (tools/claude/fetch-reference.sh).");
        return BitmapFontSource.ReadReference(path);
    }

    private static Surface SurfaceOf(string name)
    {
        var (pixels, _) = S7Pictures.Read(name);
        var surface = new Surface();
        pixels.CopyTo(surface.Pixels, 0);
        return surface;
    }

    /// <param name="rowZero">Pixels of row 0 (outside the overview, the screen below) are left out.</param>
    private void AssertPixels(string name, byte[] ours, bool rowZero = false)
    {
        var (pixels, _) = S7Pictures.Read(name);
        var diff = S7Pictures.Differences(pixels, ours).Where(d => !(rowZero && d.Y == 0)).ToList();
        output.WriteLine($"{name}: {diff.Count} pixels differ " +
            string.Join(" ", diff.Take(12).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Ours}")));
        Assert.Empty(diff);
    }

    public static TheoryData<PlayerControl, string, string, string, int> Cases => new()
    {
        { PlayerControl.Mouse, "s8_90_c-f1-maus-vor-f1.png", "s8_91_c-f1-maus-uebersicht.png", "s8_93_c-f1-maus-nach-schliessen.png", 0 },
        { PlayerControl.Keyboard, "s8_94_c-f1-tastatur-vor-f1.png", "s8_95_c-f1-tastatur-uebersicht.png", "s8_98_c-f1-tastatur-nach-schliessen.png", Scancode.Esc },
        { PlayerControl.Computer, "s8_99_c-f1-computer-vor-f1.png", "s8_100_c-f1-computer-uebersicht.png", "s8_102_c-f1-computer-nach-schliessen.png", Scancode.Space },
    };

    [GameDataTheory]
    [MemberData(nameof(Cases))]
    public void Overview_over_the_round_matches_the_pictures(PlayerControl control, string before, string open, string after,
        int closeKey)
    {
        _ = TestGameData.Load();
        var held = new bool[0x200];
        var closed = false;
        var below = SurfaceOf(before);
        var help = new KeyHelpScreen(ReferenceFont(), below, control, () => held, () =>
        {
            closed = true;
            return null;
        });

        // The computer turns its barrel between the picture before F1 and F1 (s8_99 is 4 s older): the header in row 0,
        // which the overview does not cover (Bar from (1, 1)), is then newer than the picture before; the rest must match.
        AssertPixels(open, help.Screen.Pixels, rowZero: control == PlayerControl.Computer);
        // The overview leaves the palette alone: the colours it draws have the DAC of the picture before (other entries,
        // e.g. the energy colour of the computer's tank in row 0, may change while the round runs).
        var openPalette = S7Pictures.Read(open).Palette;
        var beforePalette = S7Pictures.Read(before).Palette;
        foreach (var c in new[] { 0, KeyHelpScreen.HeadingColor, KeyHelpScreen.LabelColor, KeyHelpScreen.KeyColor,
                     KeyHelpScreen.FrameColor, KeyHelpScreen.TitleColor })
            Assert.Equal(beforePalette.AsSpan(3 * c, 3).ToArray(), openPalette.AsSpan(3 * c, 3).ToArray());

        if (control == PlayerControl.Keyboard)
        {
            // F1 in the open overview does nothing (s8_96).
            held[0x3B] = true;
            Assert.Same(help, help.Update(TimeSpan.FromMilliseconds(15), new ScreenInput(KeyPressed: true) { Keys = [0x3B00] }));
            held[0x3B] = false;
            Assert.Same(help, help.Update(TimeSpan.FromMilliseconds(15), ScreenInput.None));
            AssertPixels("s8_96_c-f1-tastatur-f1-in-uebersicht.png", help.Screen.Pixels);
        }

        var press = closeKey == 0 ? new ScreenInput(Mouse: MouseButtons.Left) : ScreenInput.None;
        if (closeKey != 0)
            held[closeKey] = true;
        Assert.Same(help, help.Update(TimeSpan.FromMilliseconds(15), press));
        if (closeKey != 0)
            held[closeKey] = false;
        Assert.Null(help.Update(TimeSpan.FromMilliseconds(15), ScreenInput.None));
        Assert.True(closed);
        AssertPixels(before, help.Screen.Pixels);
        AfterClosing(before, after);
    }

    /// <summary>The picture after closing against the one before F1 (cursor, a shot of the computer): written, not asserted.</summary>
    private void AfterClosing(string before, string after)
    {
        var diff = S7Pictures.Differences(S7Pictures.Read(before).Pixels, S7Pictures.Read(after).Pixels);
        output.WriteLine($"{after} against {before}: {diff.Count} pixels differ, box " + (diff.Count == 0 ? "-" :
            $"({diff.Min(d => d.X)},{diff.Min(d => d.Y)})-({diff.Max(d => d.X)},{diff.Max(d => d.Y)})"));
    }

    /// <summary>
    /// F1 at the status screen (s8_107 → s8_108): no overview (the any-time keys are off outside the round, O4:4E6B), the key
    /// continues like any other key ([ORIGINAL] O3:61F2: neither digit nor A nor S).
    /// </summary>
    [GameDataFact]
    public void F1_at_the_status_screen_continues_like_any_key()
    {
        ScoreChoice? chosen = null;
        var rating = new ScoreScreen(S7Pictures.Fonts(), [new ScoreLine(new Core.Economy.PlayerAccount(1, "Player 1"), (63, 0, 0))],
            1, 10, buttons: true, (choice, _, _) =>
            {
                chosen = choice;
                return null;
            });
        Assert.Null(rating.Update(TimeSpan.FromMilliseconds(15), new ScreenInput(KeyPressed: true) { Keys = [KeyHelpKeyScreen.F1] }));
        Assert.Equal(ScoreChoice.Continue, chosen);
    }

    /// <summary>
    /// Ctrl+Q in the round (s8_103 → s8_105 → N → s8_106): the query over the round in all indices and the
    /// screen given back by N. The palette rotation runs on meanwhile (<see cref="KeyHelpQuitRotationS8Tests"/>), indices
    /// do not change with it.
    /// </summary>
    [GameDataFact]
    public void Quit_query_over_the_round_matches_s8_105_and_N_gives_back_s8_106()
    {
        _ = TestGameData.Load();
        var held = new bool[0x200];
        var back = false;
        var quit = new KeyHelpQuitScreen(ReferenceFont(), SurfaceOf("s8_103_c-ctrlq-vor.png"), () => held, () => null, () =>
        {
            back = true;
            return null;
        });
        AssertPixels("s8_105_c-ctrlq-abfrage.png", quit.Screen.Pixels);
        held[Scancode.N] = true;
        Assert.Null(quit.Update(TimeSpan.FromMilliseconds(15), ScreenInput.None));
        Assert.True(back);
        AssertPixels("s8_103_c-ctrlq-vor.png", quit.Screen.Pixels);
        AfterClosing("s8_103_c-ctrlq-vor.png", "s8_106_c-ctrlq-nach-n.png");
    }

    /// <summary>
    /// s8_109 (text screen after Ctrl+Q and Y, 640 × 400): "  Game Aborted......" in row 1 in light grey (170, 170, 170),
    /// the text attribute 7 of the DOS prompt (DOSBox session 8, program started from the prompt, no end result before).
    /// The probe had found attribute 8 (docs/analyse/tastenhilfe.md §6); the recording decides.
    /// </summary>
    [GameDataFact]
    public void Game_aborted_is_light_grey_as_in_s8_109()
    {
        var path = PlayfieldSession.PicturePath("s8_109_c-quit-textbild.png");
        var rgb = PngRgb(path);
        var text = rgb.Where(c => c != (0, 0, 0)).Distinct().ToList();
        Assert.Equal([(170, 170, 170)], text);
        Assert.All(KeyHelpQuitScreen.AbortMessage.Colors, c => Assert.Equal(7, c));
    }

    /// <summary>All pixel colours of a PNG with palette (DOSBox screenshots) as RGB.</summary>
    private static List<(int, int, int)> PngRgb(string path)
    {
        var data = File.ReadAllBytes(path);
        var pos = 8;
        int width = 0, height = 0;
        byte[] palette = [];
        using var idat = new MemoryStream();
        while (pos < data.Length)
        {
            var length = (data[pos] << 24) | (data[pos + 1] << 16) | (data[pos + 2] << 8) | data[pos + 3];
            var type = System.Text.Encoding.ASCII.GetString(data, pos + 4, 4);
            var body = data.AsSpan(pos + 8, length);
            if (type == "IHDR")
            {
                width = (body[0] << 24) | (body[1] << 16) | (body[2] << 8) | body[3];
                height = (body[4] << 24) | (body[5] << 16) | (body[6] << 8) | body[7];
                Assert.Equal(8, body[8]);
                Assert.Equal(3, body[9]);
            }
            else if (type == "PLTE")
            {
                palette = body.ToArray();
            }
            else if (type == "IDAT")
            {
                idat.Write(body);
            }

            pos += length + 12;
        }

        idat.Position = 0;
        using var z = new System.IO.Compression.ZLibStream(idat, System.IO.Compression.CompressionMode.Decompress);
        using var raw = new MemoryStream();
        z.CopyTo(raw);
        var bytes = raw.ToArray();
        var result = new List<(int, int, int)>(width * height);
        var previous = new byte[width];
        for (var y = 0; y < height; y++)
        {
            var filter = bytes[y * (width + 1)];
            var line = bytes.AsSpan(y * (width + 1) + 1, width).ToArray();
            for (var x = 0; x < width; x++)
            {
                int a = x > 0 ? line[x - 1] : 0, b = previous[x], c = x > 0 ? previous[x - 1] : 0;
                line[x] = filter switch
                {
                    0 => line[x],
                    1 => (byte)(line[x] + a),
                    2 => (byte)(line[x] + b),
                    3 => (byte)(line[x] + (a + b) / 2),
                    _ => (byte)(line[x] + Paeth(a, b, c)),
                };
            }

            foreach (var i in line)
                result.Add((palette[3 * i], palette[3 * i + 1], palette[3 * i + 2]));
            previous = line;
        }

        return result;
    }

    private static int Paeth(int a, int b, int c)
    {
        var p = a + b - c;
        int pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    /// <summary>
    /// The videos of block C: while the overview of F1 shows (frames equal to its picture) the palette stays the same
    /// (rotation off, U431:1A63 with UC79:001E), while the quit query shows it changes (rotation on, U431:0C98 without
    /// UC79:001E; <see cref="KeyHelpQuitRotationS8Tests"/>).
    /// </summary>
    [GameDataTheory]
    [InlineData("s8_92_c-f1-maus-video.avi", "s8_91_c-f1-maus-uebersicht.png", false)]
    [InlineData("s8_97_c-f1-tastatur-video.avi", "s8_95_c-f1-tastatur-uebersicht.png", false)]
    [InlineData("s8_101_c-f1-computer-video.avi", "s8_100_c-f1-computer-uebersicht.png", false)]
    [InlineData("s8_104_c-ctrlq-abfrage-video.avi", "s8_105_c-ctrlq-abfrage.png", true)]
    public void Palette_rotation_in_the_videos(string video, string open, bool rotates)
    {
        var frames = S5Video.Read(PlayfieldSession.PicturePath(video));
        var (pixels, _) = S7Pictures.Read(open);
        var shown = frames.Where(f => S7Pictures.Differences(pixels, f.Pixels).All(d => d.Y == 0)).ToList();
        var palettes = shown.Select(f => Convert.ToHexString(f.Palette)).Distinct().Count();
        output.WriteLine($"{video}: {frames.Count} frames, {shown.Count} show {open}, {palettes} different palettes among them");
        Assert.True(shown.Count >= 10, $"{shown.Count} frames");
        if (rotates)
            Assert.True(palettes > 1);
        else
            Assert.Equal(1, palettes);
    }
}
