using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// "Sound Options" of the main menu: O2:09E7 (BOMB.OVR 0x00FCF), called from the menu loop at O2:247B;
/// docs/anforderungen/bildschirme.md B2a, docs/anforderungen/menue.md.
/// </summary>
/// <remarks>
/// Like <see cref="OptionsScreen"/> the box is drawn on the main menu and the covered area restored when it is left. Busy
/// waits (mouse release) become a state that lasts until the buttons are up; one update runs one pass of the loop per key
/// typed, at least one for the mouse.
/// </remarks>
public sealed class SoundOptionsScreen : IScreen
{
    /// <summary>Line 2 stands for "leave" (Enter, Esc, a click outside the two lines).</summary>
    public const int LeaveLine = 2;

    /// <summary>[ORIGINAL] O2:09F6–0A10 / O2:0DC7–0DD7: GetImage and PutImage of (33, 53)–(107, 87).</summary>
    public const int SavedLeft = 33, SavedTop = 53, SavedRight = 107, SavedBottom = 87;

    /// <summary>[ORIGINAL] O2:0AED–0B13: markers at x = 29 and 111, y = 14 · line + 62.</summary>
    public const int MarkerLeftX = 29, MarkerRightX = 111, LineTopY = 62, LinePitch = 14;

    /// <summary>[ORIGINAL] O2:0A3F–0ABE: labels at x = 40, values at x = 85, both left-aligned and vertically centred.</summary>
    public const int LabelX = 40, ValueX = 85;

    private static readonly string[] Labels = ["Effect: ", "Flying: "];

    private readonly MenuScreen _menu;
    private readonly SoundOptionsSettings _settings;
    private readonly GraphText _text;
    private readonly Surface _covered = new();
    private readonly Queue<ushort> _keys = new();

    // Locals of O2:09E7: [bp-6] line, [bp-8] previous line, [bp-A] chosen line or -1, [bp-C] left button, [bp-D] right
    // button, [bp-F] Left key, [bp-10] Right key, [bp-11] Space.
    private int _previous;
    private int _chosen = -1;
    private bool _leftButton, _rightButton, _leftKey, _rightKey, _space;
    private bool _waitingForRelease;

    public SoundOptionsScreen(MenuScreen menu, SoundOptionsSettings settings)
    {
        ArgumentNullException.ThrowIfNull(menu);
        ArgumentNullException.ThrowIfNull(settings);
        _menu = menu;
        _settings = settings;
        _text = new GraphText(menu.Fonts.Default);
        _text.SetTextStyle(menu.Fonts.Small, TextDirection.Horizontal, 1);
        _text.SetUserCharSize(1, 1, 1, 1);
        BuildScreen();
    }

    /// <summary>Line with the markers (0 = Effect, 1 = Flying).</summary>
    public int Selection { get; private set; }

    /// <summary>The main menu below the box.</summary>
    public MenuScreen Menu => _menu;

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        _menu.RunPaletteRotation(elapsed);
        foreach (var key in input.Keys)
            _keys.Enqueue(key);

        if (_waitingForRelease)
        {
            // [ORIGINAL] O2:0C43–0C5B: wait until both buttons are released.
            if (ButtonHeld(input))
                return this;
            _waitingForRelease = false;
            if (Settle())
                return Leave();
        }

        do
        {
            var key = _keys.Count > 0 ? _keys.Dequeue() : (ushort?)null;
            if (Pass(key, input))
                return Leave();
            if (_waitingForRelease)
                return this;
        }
        while (_keys.Count > 0);

        return this;
    }

    public void Draw(Surface surface) => _menu.Draw(surface);

    private bool ButtonHeld(ScreenInput input) =>
        _menu.Settings.MouseAvailable && (input.MouseHolds(MouseButtons.Left) || input.MouseHolds(MouseButtons.Right));

    /// <summary>[ORIGINAL] O2:0DC7–0DEE: PutImage of the saved area, FreeMem; the menu goes on (markers, <see cref="MenuScreen.Resume"/>).</summary>
    private MenuScreen Leave()
    {
        MenuGraphics.CopyRect(_covered, _menu.Screen, SavedLeft, SavedTop, SavedRight, SavedBottom);
        _menu.Resume();
        return _menu;
    }

    /// <summary>One pass of O2:0B1E–0DC4; returns true when the box is left.</summary>
    private bool Pass(ushort? key, ScreenInput input)
    {
        if (key is { } word)
            ReadKey(word);

        // [ORIGINAL] O2:0BBA–0C66: with button 1 or 2 held: buttons, the line under the pointer, wait for the release.
        if (ButtonHeld(input))
        {
            _leftButton = input.MouseHolds(MouseButtons.Left);
            _rightButton = input.MouseHolds(MouseButtons.Right);
            _chosen = LineAt(input.MouseX / 2, input.MouseY);
            _waitingForRelease = true;
            return false;
        }

        return Settle();
    }

    /// <summary>[ORIGINAL] O2:0C5D–0DC4, after the optional wait for the mouse buttons; returns true when the box is left.</summary>
    private bool Settle()
    {
        if (_chosen >= 0)
            Selection = _chosen;
        if (_previous == Selection && _chosen < 0)
            return false;

        // [ORIGINAL] O2:0C7A–0CB0: hide the mouse, erase both markers at the previous line from the menu buffer DS:E5BC.
        var y = LinePitch * _previous + LineTopY;
        MenuGraphics.EraseMarker(_menu.Screen, _menu.Saved, MarkerLeftX, y);
        MenuGraphics.EraseMarker(_menu.Screen, _menu.Saved, MarkerRightX, y);

        // [ORIGINAL] O2:0CB5–0CC5: without a chosen line (set O2:09C7 = [0, 1, 2]) only the markers move (O2:0AED).
        if (_chosen is < 0 or > LeaveLine)
        {
            DrawMarkers();
            return false;
        }

        if (_chosen == LeaveLine)
            return true;
        Change(_chosen);

        // [ORIGINAL] O2:0DB9: [bp-A] := -1, back to O2:0AD1 (flags cleared, markers).
        _chosen = -1;
        StartRound();
        return false;
    }

    /// <summary>
    /// [ORIGINAL] O2:0B2A–0BB7: Space (set O2:0987 = [32]) changes the selected line, Enter and Esc (set O2:09A7 = [13, 27])
    /// leave; after a zero character the extended key against DS:3716..3719: Up only on line 1, Down only on line 0, Right
    /// sets, Left clears the selected line.
    /// </summary>
    private void ReadKey(ushort word)
    {
        var character = (byte)(word & 0xFF);
        if (character == 32)
        {
            _chosen = Selection;
            _space = true;
        }

        if (character is 13 or 27)
            _chosen = LeaveLine;
        if (character != 0)
            return;

        var scan = (byte)(word >> 8);
        if (scan == 0x48 && Selection == 1)
            Selection--;
        if (scan == 0x50 && Selection == 0)
            Selection++;
        if (scan == 0x4D)
        {
            _chosen = Selection;
            _rightKey = true;
        }

        if (scan == 0x4B)
        {
            _chosen = Selection;
            _leftKey = true;
        }
    }

    /// <summary>
    /// [ORIGINAL] O2:0BF1–0C41: inside 35 &lt; x &lt; 105 line 0 covers 57 &lt; y ≤ 70 and line 1 70 &lt; y &lt; 83; everything
    /// else is line 2 = leave.
    /// </summary>
    public static int LineAt(int x, int y)
    {
        if (x <= 35 || x >= 105)
            return LeaveLine;
        if (y > 57 && y <= 70)
            return 0;
        return y > 70 && y < 83 ? 1 : LeaveLine;
    }

    /// <summary>[ORIGINAL] O2:0AD1–0B1B: clear all flags, markers at the selection, show the mouse, remember the line.</summary>
    private void StartRound()
    {
        _leftButton = _rightButton = _leftKey = _rightKey = _space = false;
        DrawMarkers();
    }

    private void DrawMarkers()
    {
        var y = LinePitch * Selection + LineTopY;
        MenuGraphics.Marker(_menu.Screen, MarkerLeftX, y);
        MenuGraphics.Marker(_menu.Screen, MarkerRightX, y);
        _previous = Selection;
    }

    /// <summary>
    /// [ORIGINAL] O2:0CC8–0DAE: SetFillStyle(SolidFill, 18); Right key or right button sets, Left key or left button clears,
    /// Space toggles; the value is cleared with Bar(85, y − 4, 101, y + 4) and written again at (85, y) in yellow.
    /// </summary>
    private void Change(int line)
    {
        var value = line == 0 ? _settings.Effect : _settings.Flying;
        if (_rightKey || _rightButton)
            value = true;
        if (_leftKey || _leftButton)
            value = false;
        if (_space)
            value = !value;
        if (line == 0)
            _settings.Effect = value;
        else
            _settings.Flying = value;

        var y = LineTopY + LinePitch * line;
        MenuGraphics.Bar(_menu.Screen, ValueX, y - 4, 101, y + 4, MenuGraphics.FrameFace);
        DrawValue(line);
    }

    private void DrawValue(int line) =>
        _text.OutTextXY(_menu.Screen, ValueX, LineTopY + LinePitch * line,
            SoundOptionsSettings.OnOff(line == 0 ? _settings.Effect : _settings.Flying));

    /// <summary>
    /// [ORIGINAL] O2:09E7–0ADA: save (33, 53)–(107, 87) (GetImage into GetMem(748)), button (35, 55)–(105, 85) in the menu
    /// colours (U431:02A7), SetTextJustify(LeftText, CenterText), labels black at (40, 62) and (40, 76), values yellow at
    /// (85, 62) and (85, 76); markers at line 0.
    /// </summary>
    private void BuildScreen()
    {
        var screen = _menu.Screen;
        MenuGraphics.CopyRect(screen, _covered, SavedLeft, SavedTop, SavedRight, SavedBottom);
        MenuGraphics.Frame(screen, 35, 55, 105, 85, MenuGraphics.FrameFace, 15, MenuGraphics.FrameDark);
        _text.Color = 0;
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);
        for (var line = 0; line < Labels.Length; line++)
            _text.OutTextXY(screen, LabelX, LineTopY + LinePitch * line, Labels[line]);
        _text.Color = 14;
        for (var line = 0; line < Labels.Length; line++)
            DrawValue(line);
        StartRound();
    }
}
