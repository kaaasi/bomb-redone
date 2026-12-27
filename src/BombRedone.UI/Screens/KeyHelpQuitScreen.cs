using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// Quit query of Ctrl+Q in a round: U431:0C98 (BOMB.EXE 0x06648) with the message of U431:0C38 (BOMB.EXE 0x065E8);
/// docs/analyse/tastenhilfe.md §4. Y ends the program with "  Game Aborted......" in text mode, N returns to the game.
/// </summary>
/// <remarks>
/// [ORIGINAL] The query saves the screen to DS:E5BC and the colour, text, fill and view settings, draws over the screen and
/// reads the held-key table until Y (DS:453F) or N (DS:455B) is down (U431:0DBD–0DDB); N restores everything without
/// waiting for the key to go up. Y runs U431:0C38: CloseGraph, NoSound, keyboard handler off, TextMode(3),
/// Writeln("  Game Aborted......"), Halt(1); no saved game is written.
/// [ORIGINAL] The palette rotation goes on while the query is open (no UC79:001E; DOSBox session 8, video s8_104): the query
/// keeps the palette of the screen below, <see cref="KeyHelpKeyScreen"/> runs the rotation and draws it in the palette of
/// the moment.
/// </remarks>
public sealed class KeyHelpQuitScreen : IScreen
{
    /// <summary>[ORIGINAL] U431:0D1D–0D66: SetColor(13), Bar(85,88,235,112) in fill colour 0, rectangles in colour 13.</summary>
    public const byte FrameColor = 13;

    /// <summary>[ORIGINAL] U431:0D6B: colour 15 for both lines.</summary>
    public const byte TextColor = 15;

    /// <summary>[ORIGINAL] U431:0C6A: Halt(1).</summary>
    public const int AbortExitCode = 1;

    /// <summary>
    /// [ORIGINAL] U431:0C23 written with Writeln after TextMode(3) (row 1, column 1) in colour 7: DOSBox session 8, s8_109
    /// (light grey 170, 170, 170; program started from the DOS prompt). [APPROX] An earlier end result (O3[1]) may have
    /// left another text attribute; the probe had found 08h after its start, the recording shows 07h.
    /// </summary>
    public static TextLine AbortMessage { get; } = new("  Game Aborted......", Enumerable.Repeat((byte)7, 20).ToArray());

    private readonly Surface _saved = new();
    private readonly Func<bool[]> _heldKeys;
    private readonly Func<IScreen?> _quit;
    private readonly Func<IScreen?> _back;

    /// <param name="font">8 x 8 DefaultFont (the query sets no font, as <see cref="KeyHelpScreen"/>).</param>
    /// <param name="screen">The screen of the moment (palette indices and palette); copied, not changed.</param>
    /// <param name="heldKeys">The held-key table DS:452A.</param>
    /// <param name="quit">Y: the program ends with <see cref="AbortMessage"/> (the result is the next screen, usually null).</param>
    /// <param name="back">N: back to the game; returns the next screen.</param>
    public KeyHelpQuitScreen(BitmapFont font, Surface screen, Func<bool[]> heldKeys, Func<IScreen?> quit,
        Func<IScreen?> back)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(heldKeys);
        ArgumentNullException.ThrowIfNull(quit);
        ArgumentNullException.ThrowIfNull(back);
        if (screen.Width != Surface.OriginalWidth || screen.Height != Surface.OriginalHeight)
            throw new ArgumentException("The quit query draws into a 320 x 200 surface only.", nameof(screen));
        _heldKeys = heldKeys;
        _quit = quit;
        _back = back;
        screen.Pixels.CopyTo(_saved.Pixels, 0);
        screen.Palette.CopyTo(_saved.Palette, 0);
        _saved.Pixels.CopyTo(Screen.Pixels, 0);
        _saved.Palette.CopyTo(Screen.Palette, 0);

        // [ORIGINAL] U431:0CE5–0DB4: SetViewPort(0,0,319,199,ClipOn), SetColor(15), SetTextJustify(CenterText, CenterText),
        // SetFillStyle(SolidFill, 0), SetColor(13), Bar and two rectangles (UCC8:0031), SetColor(15), two lines centred.
        MenuGraphics.Bar(Screen, 85, 88, 235, 112, 0);
        MenuGraphics.Rectangle(Screen, 85, 88, 235, 112, FrameColor);
        MenuGraphics.Rectangle(Screen, 87, 90, 233, 110, FrameColor);
        var text = new GraphText(font) { Color = TextColor };
        text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        text.OutTextXY(Screen, 160, 96, "ARE YOU SURE YOU");
        text.OutTextXY(Screen, 160, 105, "WISH TO QUIT (Y/N)");
    }

    /// <summary>Video memory with the query (palette of the screen below).</summary>
    public Surface Screen { get; } = new();

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        var held = _heldKeys();
        // Only in the remake: A of the gamepad is Y, B is N.
        var pad = input.Pad?.Pressed ?? PadButtons.None;
        if (held[Scancode.Y] || (pad & PadButtons.A) != 0)
            return _quit();
        if (!held[Scancode.N] && (pad & PadButtons.B) == 0)
            return this;
        _saved.Pixels.CopyTo(Screen.Pixels, 0);
        return _back();
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != Screen.Width || surface.Height != Screen.Height)
            throw new ArgumentException("The quit query draws into a 320 x 200 surface only.", nameof(surface));
        Screen.Pixels.CopyTo(surface.Pixels, 0);
        Screen.Palette.CopyTo(surface.Palette, 0);
    }
}
