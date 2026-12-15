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
}
