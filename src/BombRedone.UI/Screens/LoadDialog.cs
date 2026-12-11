using BombRedone.Core.Save;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// Dialog "Select Game to Load:" O3:4D97 (BOMB.OVR 0x0D823), called by the main menu O2:3D49 after "Load Game"
/// (O2:3F03–3F0A); docs/analyse/speichern.md SP8, SP9.
/// </summary>
/// <remarks>
/// [ORIGINAL] The names come sorted (<see cref="SaveSession.LoadChoices"/>), the first one shown. Keys are read from the
/// table of held keys DS:452A (Right 4Dh and E0 4Dh, Left 4Bh and E0 4Bh; Enter, keypad Enter, Space choose), each
/// step waits until the key is released; the mouse: name field with the left button back, with the right button on,
/// "&lt;-" back, "-&gt;" on, "OK" chooses, each with a wait for the release. Without files the dialog shows "No Save Files
/// Found" and ends the program after a key or a click.
/// [APPROX] A key press of the window counts as one step (the window layer gives typed keys, not the held-key table);
/// keypad Enter is Enter. The menu leaves through transitions (UCC8:0687 from the save buffer, O2:3E63–3EFB) that are
/// not reproduced; they restore the menu areas, so the dialog starts on the save buffer of the menu (as
/// <see cref="PlayerSelectScreen"/>).
/// </remarks>
public sealed class LoadDialog : IScreen
{
    /// <summary>Texts of the dialog with their offsets in overlay O3 (BOMB.OVR 0x08A8C + offset, length byte).</summary>
    public static IReadOnlyList<(int FileOffset, string Text)> OriginalTexts { get; } =
    [
        .. new (int Offset, string Text)[]
        {
            (0x4D4C, "*.TWS"), (0x4D54, "No Save Files Found"), (0x4D68, "Press Any Key..."),
            (0x4D79, "Select Game to Load:"), (0x4D8E, "<-"), (0x4D91, "->"), (0x4D94, "OK"),
        }.Select(t => (SaveDialog.OverlayO3FileOffset + t.Offset, t.Text)),
    ];

    private const byte Face = MenuGraphics.FrameFace, Dark = MenuGraphics.FrameDark, Light = 15;

    private readonly MenuScreen _menu;
    private readonly Func<string, IScreen?> _chosen;
    private readonly IReadOnlyList<string> _names;
    private readonly GraphText _text;
    private int _index;
    private bool _waitingForRelease;

    /// <param name="menu">Main menu: save buffer, palette, fonts.</param>
    /// <param name="session">Where the files are listed.</param>
    /// <param name="chosen">Called with the chosen name; returns the next screen (the caller loads, O3:5428).</param>
    public LoadDialog(MenuScreen menu, SaveSession session, Func<string, IScreen?> chosen)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(chosen);
        _menu = menu;
        _chosen = chosen;
        _names = session.LoadChoices();
        _text = new GraphText(menu.Fonts.Default);
        menu.Saved.Pixels.CopyTo(Screen.Pixels, 0);
        _text.SetTextStyle(menu.Fonts.Small, TextDirection.Horizontal, 0);
        _text.SetUserCharSize(1, 1, 1, 1);
        if (_names.Count == 0)
            DrawNoFiles();
        else
            DrawDialog();
    }

    /// <summary>Video memory (palette indices).</summary>
    public Surface Screen { get; } = new();

    /// <summary>The names offered, sorted.</summary>
    public IReadOnlyList<string> Names => _names;

    /// <summary>The name shown now; null without files.</summary>
    public string? Current => _names.Count == 0 ? null : _names[_index];

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "Time cannot run backwards.");
        _menu.RunPaletteRotation(elapsed);
        var held = input.MouseHolds(MouseButtons.Left) || input.MouseHolds(MouseButtons.Right);
        if (_names.Count == 0)
        {
            // [ORIGINAL] O3:4FCF–4FF4: a key or a mouse button, then Halt(0).
            return input.Keys.Count > 0 || input.KeyPressed || held ? null : this;
        }

        foreach (var key in input.Keys)
        {
            switch (key >> 8)
            {
                case 0x4D:
                    Step(+1, 210);
                    break;
                case 0x4B:
                    Step(-1, 200);
                    break;
                case 0x1C or 0x39:
                    return _chosen(_names[_index]);
            }
        }

        if (_waitingForRelease)
        {
            if (held)
                return this;
            _waitingForRelease = false;
        }

        return held ? Click(input) : this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != Screen.Width || surface.Height != Screen.Height)
            throw new ArgumentException("The load dialog draws into a 320 x 200 surface only.", nameof(surface));
        Screen.Pixels.CopyTo(surface.Pixels, 0);
        MenuGraphics.ApplyDac(_menu.Dac, surface);
    }

    /// <summary>
    /// [ORIGINAL] O3:4F55–4FCA: box (100, 90)–(220, 113), centred: "No Save Files Found" yellow (14) at (160, 95),
    /// "Press Any Key..." red (4) at (160, 105).
    /// </summary>
    private void DrawNoFiles()
    {
        MenuGraphics.Frame(Screen, 100, 90, 220, 113, Face, Light, Dark);
        _text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        _text.Color = 14;
        _text.OutTextXY(Screen, 160, 95, "No Save Files Found");
        _text.Color = 4;
        _text.OutTextXY(Screen, 160, 105, "Press Any Key...");
    }

    /// <summary>
    /// [ORIGINAL] O3:4FF9–5119: box (100, 89)–(220, 111), centred: "Select Game to Load:" yellow (14) at (160, 95), the
    /// first name black (0) at (160, 105), "&lt;-" and "-&gt;" light blue (9) at (107, 105) and (213, 105); button
    /// (145, 116)–(175, 126) with "OK" light blue at (160, 120); then colour 0 for the names.
    /// </summary>
    private void DrawDialog()
    {
        _text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        MenuGraphics.Frame(Screen, 100, 89, 220, 111, Face, Light, Dark);
        _text.Color = 14;
        _text.OutTextXY(Screen, 160, 95, "Select Game to Load:");
        _text.Color = 0;
        _text.OutTextXY(Screen, 160, 105, _names[0]);
        _text.Color = 9;
        _text.OutTextXY(Screen, 107, 105, "<-");
        _text.OutTextXY(Screen, 213, 105, "->");
        MenuGraphics.Frame(Screen, 145, 116, 175, 126, Face, Light, Dark);
        _text.OutTextXY(Screen, 160, 120, "OK");
        _text.Color = 0;
    }

    /// <summary>
    /// [ORIGINAL] O3:5136–517B (on) and O3:519A–51DC (back): wrap around, clear (120, 100)–(<paramref name="clearRight"/>,
    /// 111) in the face colour (UCC8:0088; 210 on, 200 back, the mouse always 210) and write the name.
    /// </summary>
    private void Step(int direction, int clearRight)
    {
        _index = (_index + direction + _names.Count) % _names.Count;
        MenuGraphics.Bar(Screen, 120, 100, clearRight, 111, Face);
        _text.OutTextXY(Screen, 160, 105, _names[_index]);
    }

    /// <summary>
    /// [ORIGINAL] O3:5225–5401 (both limits exclusive): name field 120 &lt; x &lt; 200, 100 &lt; y &lt; 111 (left button
    /// back, right button on); "&lt;-" 100 &lt; x &lt; 115, 101 &lt; y &lt; 111; "-&gt;" 205 &lt; x &lt; 220, 101 &lt; y
    /// &lt; 111; "OK" 145 &lt; x &lt; 175, 116 &lt; y &lt; 126.
    /// </summary>
    private IScreen? Click(ScreenInput input)
    {
        var x = input.MouseX / 2;
        var y = input.MouseY;
        _waitingForRelease = true;
        if (x > 120 && x < 200 && y > 100 && y < 111)
        {
            var step = (input.MouseHolds(MouseButtons.Right) ? 1 : 0) - (input.MouseHolds(MouseButtons.Left) ? 1 : 0);
            Step(step, 210);
        }

        if (x > 100 && x < 115 && y > 101 && y < 111)
            Step(-1, 210);
        if (x > 205 && x < 220 && y > 101 && y < 111)
            Step(+1, 210);
        if (x > 145 && x < 175 && y > 116 && y < 126)
        {
            _waitingForRelease = false;
            return _chosen(_names[_index]);
        }

        return this;
    }
}
