using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// Key overview "Control List" (F1 in a round): U431:1A63 (BOMB.EXE 0x07413); docs/analyse/tastenhilfe.md §3. Drawn over
/// the screen of the moment, closed with Esc, Enter, Space or a mouse button; the screen below comes back unchanged.
/// </summary>
/// <remarks>
/// [ORIGINAL] The overview saves the screen to DS:E5BC and the colour, text, fill and view settings, draws, waits and copies
/// everything back (U431:24AF–24F4). It does not change the palette (probe tastenhilfe.py: DAC unchanged).
/// </remarks>
public sealed class KeyHelpScreen : IScreen
{
    /// <summary>[ORIGINAL] U431:1AED–1B36: SetColor(13), Bar(1,1,319,199) in fill colour 0, rectangles in colour 13.</summary>
    public const byte FrameColor = 13;

    /// <summary>[ORIGINAL] Colours: title 15, headings ("Keyboard:", "Any Time:") 1, labels 2, keys 4.</summary>
    public const byte TitleColor = 15, HeadingColor = 1, LabelColor = 2, KeyColor = 4;

    /// <summary>Left edge of the changed key for the direction: one blank after "Keyboard:" at x = 11.</summary>
    private const int DirectionX = 11 + 10 * BitmapFont.CellSize;

    /// <summary>One blank after "Gamepad:" at x = 11.</summary>
    private const int PadWindowsX = 11 + 9 * BitmapFont.CellSize;

    // [ORIGINAL] Texts of U431:1745 ff. in drawing order (label, key); "Guidace" as in the original.
    private static readonly (string Label, string Key)[] KeyboardLines =
    [
        ("Fire:", "Space Bar"), ("Increase Power:", "Cursor Up"), ("Decrease Power:", "Cursor Down"),
        ("Fast Increase Power:", "Page Up"), ("Fast Decrease Power:", "Page Down"), ("Turret Left:", "Cursor Left"),
        ("Turret Right:", "Cursor Right"), ("Change Weapon:", "Tab/Shift-Tab"), ("Activate Guidace System:", "H or V"),
        ("Player Status:", "Press player number"),
    ];

    /// <summary>
    /// The lines of a keyboard player. [APPROX] Only in the remake (user, 27.12.2026): a line whose key the player has changed
    /// names the key that counts now, that of the shot also Enter, which always fires. The line of the guidance is shortened
    /// for longer names. Lines without a change stay as in the original. The key for the direction has no line there; changed
    /// it stands right of the heading (<see cref="DrawOverview"/>).
    /// </summary>
    private static (string Label, string Key)[] KeyboardLinesWith(IReadOnlyDictionary<TurnKey, string> changed)
    {
        string Name(TurnKey key) => TurnKeys.Name(key, changed);
        (string Label, string Key)[] lines = [.. KeyboardLines];
        if (changed.ContainsKey(TurnKey.Fire))
            lines[0].Key = Name(TurnKey.Fire) + " or Enter";
        TurnKey[] single =
        [
            TurnKey.PowerUp, TurnKey.PowerDown, TurnKey.FastPowerUp, TurnKey.FastPowerDown, TurnKey.TurretLeft, TurnKey.TurretRight,
        ];
        for (var i = 0; i < single.Length; i++)
        {
            if (changed.ContainsKey(single[i]))
                lines[i + 1].Key = Name(single[i]);
        }

        if (changed.ContainsKey(TurnKey.NextWeapon) || changed.ContainsKey(TurnKey.PreviousWeapon))
            lines[7].Key = Name(TurnKey.NextWeapon) + "/" + Name(TurnKey.PreviousWeapon);
        if (changed.ContainsKey(TurnKey.GuidanceH) || changed.ContainsKey(TurnKey.GuidanceV))
            lines[8] = ("Activate Guidance:", Name(TurnKey.GuidanceH) + " or " + Name(TurnKey.GuidanceV));
        return lines;
    }

    /// <summary>
    /// The lines of a gamepad player. [APPROX] Only in the remake (user, 27.12.2026): the buttons that count now, in the style and
    /// order of the keyboard. The buttons for this overview and the status window stand right of the heading.
    /// </summary>
    private static (string Label, string Key)[] PadLines(PadBindings pad) =>
    [
        ("Fire:", pad.Name(PadAction.Fire)), ("Increase Power:", pad.Name(PadAction.PowerUp)),
        ("Decrease Power:", pad.Name(PadAction.PowerDown)), ("Fast Increase Power:", pad.Name(PadAction.FastPowerUp)),
        ("Fast Decrease Power:", pad.Name(PadAction.FastPowerDown)), ("Turret Left:", pad.Name(PadAction.TurretLeft)),
        ("Turret Right:", pad.Name(PadAction.TurretRight)),
        ("Change Weapon:", pad.Name(PadAction.NextWeapon) + "/" + pad.Name(PadAction.PreviousWeapon)),
        ("Activate Guidance:", pad.Name(PadAction.GuidanceH) + " or " + pad.Name(PadAction.GuidanceV)),
        ("Change Direction:", pad.Name(PadAction.Direction)),
    ];

    /// <summary>
    /// The lines of a gamepad player in a dialog of the turn, whose buttons are fixed. [APPROX] Only in the remake (user,
    /// 27.12.2026; #496): the buttons that count there, in place of those of the turn.
    /// </summary>
    private static (string Label, string Key)[] PadDialogLines(PadDialog dialog)
    {
        static string Name(PadButtons button) => PadBindings.Name(button);
        if (dialog == PadDialog.Target)
        {
            return
            [
                ("Previous Target:", Name(PadButtons.Left)), ("Next Target:", Name(PadButtons.Right)), ("Select Target:", Name(PadButtons.A)),
            ];
        }

        List<(string, string)> lines =
        [
            ("Previous Line:", Name(PadButtons.Up)), ("Next Line:", Name(PadButtons.Down)),
            ("Select Line:", Name(PadButtons.A) + " or " + Name(PadButtons.X)),
        ];
        if (dialog == PadDialog.MirvDetonation)
            lines.Add(("Go Back:", Name(PadButtons.B)));
        return [.. lines];
    }

    private static readonly (string Label, string Key)[] MouseLines =
    [
        ("Fire:", "Both Buttons"), ("Increase Power:", "Right Button on Power #"),
        ("Decrease Power:", "Left Button on Power #"), ("Fast Inc Power:", "Right Button on POWER"),
        ("Fast Dec Power:", "Left Button on POWER"), ("Turret Left:", "Left Button on Angle #"),
        ("Turret Right:", "Right Button on Angle #"), ("Weapon:", "Left/Right Button on Bar"),
        ("Guidance System:", "Click on H or V"), ("Player Status:", "Click on Desired Tank"),
    ];

    private static readonly (string Label, string Key)[] AnyTimeLines =
    [
        ("BOSS Screen:", "F10"), ("Decrease Background Speed:", "F3"), ("Increase Background Speed:", "F4"),
        ("Quit Game:", "Ctrl-Q"), ("Game Status/Pause Game:", "Ctrl-P"), ("Randomize Background Colors:", "Ctrl-R"),
        ("Mass Kill:", "Ctrl-M"),
    ];

    private readonly Surface _saved = new();
    private readonly GraphText _text;
    private readonly Func<bool[]> _heldKeys;
    private readonly Func<IScreen?> _close;
    private readonly IReadOnlyDictionary<TurnKey, string> _changedKeys;
    private readonly PadBindings _padBindings;
    private readonly PadDialog _dialog;
    private bool _waitingForRelease;
    private int _x, _y;

    /// <param name="font">
    /// 8 x 8 font. [APPROX] The overview sets no font (it keeps the text settings of the moment); in a round that is the
    /// DefaultFont (O4:44C2) except for F1 between O4:44AE and O4:44C2 or while the wall label is drawn (O8:0AD8–0BC9,
    /// SmallFont upright), which is not followed here.
    /// </param>
    /// <param name="screen">The screen of the moment (palette indices and palette); copied, not changed.</param>
    /// <param name="control">Control of the player on turn (DS:E5A6 + 2 · DS:47EE).</param>
    /// <param name="heldKeys">The held-key table DS:452A (scan codes, E0 keys + 100h).</param>
    /// <param name="close">Called when the overview closes; returns the next screen.</param>
    /// <param name="changedKeys">Names of the keys the player has changed (settings of the remake); null: none.</param>
    /// <param name="padBindings">The buttons of a gamepad player (only in the remake); null: those at first.</param>
    /// <param name="dialog">The dialog in the turn of a gamepad player that is open.</param>
    public KeyHelpScreen(BitmapFont font, Surface screen, PlayerControl control, Func<bool[]> heldKeys,
        Func<IScreen?> close, IReadOnlyDictionary<TurnKey, string>? changedKeys = null, PadBindings? padBindings = null,
        PadDialog dialog = PadDialog.None)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(heldKeys);
        ArgumentNullException.ThrowIfNull(close);
        if (screen.Width != Surface.OriginalWidth || screen.Height != Surface.OriginalHeight)
            throw new ArgumentException("The key overview draws into a 320 x 200 surface only.", nameof(screen));
        Control = control;
        _heldKeys = heldKeys;
        _close = close;
        _changedKeys = changedKeys ?? new Dictionary<TurnKey, string>();
        _padBindings = padBindings ?? PadBindings.Original;
        _dialog = dialog;
        _text = new GraphText(font);
        screen.Pixels.CopyTo(_saved.Pixels, 0);
        screen.Palette.CopyTo(_saved.Palette, 0);
        _saved.Pixels.CopyTo(Screen.Pixels, 0);
        _saved.Palette.CopyTo(Screen.Palette, 0);
        DrawOverview();
    }

    /// <summary>Video memory with the overview (palette of the screen below).</summary>
    public Surface Screen { get; } = new();

    /// <summary>The screen as it was before the overview (buffer DS:E5BC).</summary>
    public Surface Saved => _saved;

    /// <summary>The control whose keys are listed.</summary>
    public PlayerControl Control { get; }

    /// <summary>
    /// [ORIGINAL] U431:2421–24AD: waits until the left or right mouse button (UE11:0077 with 1, 2), Space, Enter or Esc
    /// (DS:4563, 4546, 452B = key table + 39h, 1Ch, 01h) is down, then until all of them are up; other keys do nothing.
    /// </summary>
    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        var held = _heldKeys();
        var down = input.MouseHolds(MouseButtons.Left) || input.MouseHolds(MouseButtons.Right)
            || held[Scancode.Space] || held[Scancode.Enter] || held[Scancode.Esc];
        if (!_waitingForRelease)
        {
            _waitingForRelease = down;
            return this;
        }

        if (down)
            return this;
        _saved.Pixels.CopyTo(Screen.Pixels, 0);
        return _close();
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != Screen.Width || surface.Height != Screen.Height)
            throw new ArgumentException("The key overview draws into a 320 x 200 surface only.", nameof(surface));
        Screen.Pixels.CopyTo(surface.Pixels, 0);
        Screen.Palette.CopyTo(surface.Palette, 0);
    }

    /// <summary>
    /// [ORIGINAL] U431:1AB5–2419: SetViewPort(0,0,319,199,ClipOn), SetColor(15), SetFillStyle(SolidFill, 0), Bar and two
    /// rectangles in colour 13; title centred at (160, 11); then SetTextJustify(LeftText, CenterText) and per line MoveTo
    /// and OutText: label in colour 2, key right after it in colour 4 (current position), headings in colour 1. The section
    /// depends on the control (U431:1B87, 1E8A, 2192); "Any Time:" follows for every control.
    /// </summary>
    private void DrawOverview()
    {
        MenuGraphics.Bar(Screen, 1, 1, 319, 199, 0);
        MenuGraphics.Rectangle(Screen, 1, 1, 319, 199, FrameColor);
        MenuGraphics.Rectangle(Screen, 3, 3, 317, 197, FrameColor);
        _text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        _text.Color = TitleColor;
        _text.OutTextXY(Screen, 160, 11, "Control List");
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);

        // [ORIGINAL] U431:1B79 indents by 32, U431:1E94 by 8 for the mouse; headings at x = 11, lines at indent + 11.
        var indent = 32;
        switch (Control)
        {
            case PlayerControl.Keyboard:
                Section("Keyboard:", indent, KeyboardLinesWith(_changedKeys));
                if (_changedKeys.TryGetValue(TurnKey.Direction, out var direction))
                {
                    MoveTo(DirectionX, 21);
                    Out(LabelColor, TurnKeys.Label(TurnKey.Direction) + ": ");
                    Out(KeyColor, direction);
                }

                break;
            case PlayerControl.Mouse:
                indent = 8;
                Section("Mouse:", indent, MouseLines);
                break;
            case PlayerControl.Gamepad:
                Section("Gamepad:", indent, _dialog == PadDialog.None ? PadLines(_padBindings) : PadDialogLines(_dialog));
                MoveTo(PadWindowsX, 21);
                foreach (var (label, window) in ((string, PadAction)[])[("Help: ", PadAction.KeyList), ("Status: ", PadAction.Status)])
                {
                    // On a button of the dialog the window does not open there.
                    if ((_padBindings[window] & _dialog.Buttons()) != 0)
                        continue;
                    Out(LabelColor, label);
                    Out(KeyColor, _padBindings.Name(window) + " ");
                }

                break;
            case PlayerControl.Computer:
                MoveTo(11, 21);
                Out(HeadingColor, "Computer:");
                MoveTo(indent + 11, 31);
                Out(LabelColor, "You Have No Control");
                break;
        }

        MoveTo(11, 131);
        Out(HeadingColor, "Any Time:");
        for (var i = 0; i < AnyTimeLines.Length; i++)
            Line(indent, 141 + 10 * i, AnyTimeLines[i]);
    }

    private void Section(string heading, int indent, (string Label, string Key)[] lines)
    {
        MoveTo(11, 21);
        Out(HeadingColor, heading);
        for (var i = 0; i < lines.Length; i++)
            Line(indent, 31 + 10 * i, lines[i]);
    }

    private void Line(int indent, int y, (string Label, string Key) line)
    {
        MoveTo(indent + 11, y);
        Out(LabelColor, line.Label);
        Out(KeyColor, line.Key);
    }

    private void MoveTo(int x, int y) => (_x, _y) = (x, y);

    /// <summary>
    /// OutText: draws at the current position and moves it by the text width. [ORIGINAL] Probe tastenhilfe.py: a character
    /// of the DefaultFont whose 8 x 8 cell leaves the view port 0..319 x 0..199 is not drawn at all – the last line
    /// ("Mass Kill: Ctrl-M", y = 201, cells from row 197) is missing, and so is the "#" at x = 315 of "Right Button on
    /// Power #" (mouse); the characters before it appear.
    /// </summary>
    private void Out(byte color, string text)
    {
        var width = _text.TextWidth(text);
        var top = _y - BitmapFont.CellSize / 2;
        var fit = Math.Clamp((Surface.OriginalWidth - _x) / BitmapFont.CellSize, 0, text.Length);
        if (top >= 0 && top + BitmapFont.CellSize <= Surface.OriginalHeight && fit > 0)
        {
            _text.Color = color;
            _text.OutTextXY(Screen, _x, _y, text[..fit]);
        }

        _x += width;
    }
}
