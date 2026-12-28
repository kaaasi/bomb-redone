using BombRedone.Core.Save;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>How the dialog "SAVE GAME" ended.</summary>
public enum SaveDialogResult
{
    /// <summary>"Save" or S: the game was saved under the name.</summary>
    Saved,

    /// <summary>"Cancel" or C: no file.</summary>
    Cancelled,

    /// <summary>"Save &amp; Quit" or Q: saved, then the program ends (text mode, Halt(0)).</summary>
    Quit,
}

/// <summary>
/// Dialog "SAVE GAME" O3:46DE (BOMB.OVR 0x0D16A) with the name editor O3:37FF (BOMB.OVR 0x0C28B) and its cells O3:3532 /
/// O3:3672; docs/analyse/speichern.md SP5–SP7. It is drawn on the background of the status screens (buffer DS:E5BC),
/// because the status screen wipes back to it before (O3:65C8–6614).
/// </summary>
/// <remarks>
/// [ORIGINAL] Keys O3:4AAB–4AF9 (UpCase(ReadKey)): S saves and closes, N opens the name editor, A switches autosave,
/// C closes, Q saves and ends the program; mouse O3:4AFE–4BB7: the buttons as drawn, the choice after both buttons are
/// released. An extended key gives ReadKey 0 and then its scan code, so e.g. Del (53h = "S") saves like S. At the end
/// O3:4CE8–4D41 the screen is wiped back to the background column by column. [APPROX] The wipe is not animated.
/// </remarks>
public sealed class SaveDialog : IScreen, IPadTextScreen
{
    /// <summary>[ORIGINAL] O3:37FF: characters of the name editor at x = 133 + 6 · (k − 1), y = 104.</summary>
    public const int NameFirstX = 133, NamePitch = 6, NameY = 104;

    /// <summary>Texts of the dialog with their offsets in overlay O3 (BOMB.OVR 0x08A8C + offset, length byte).</summary>
    public static IReadOnlyList<(int FileOffset, string Text)> OriginalTexts { get; } =
    [
        .. new (int Offset, string Text)[]
        {
            (0x3771, "FILE NAME:"), (0x4648, SaveSession.NoName), (0x4651, "GAME"), (0x4656, ".TWS"), (0x465B, "SAVE GAME"),
            (0x4665, "File Name:"), (0x4670, "Save"), (0x4675, "S   "), (0x467A, "Autosave:"), (0x4684, "A"),
            (0x4686, "Save & Quit"), (0x4692, "       Q   "), (0x469E, "New Name"), (0x46A7, "N       "),
            (0x46B0, "Cancel"), (0x46B7, "C     "),
        }.Select(t => (OverlayO3FileOffset + t.Offset, t.Text)),
    ];

    /// <summary>File offset of overlay O3 in BOMB.OVR (docs/analyse/re-grundlagen.md).</summary>
    public const int OverlayO3FileOffset = 0x08A8C;

    private const byte Face = MenuGraphics.FrameFace, Dark = MenuGraphics.FrameDark, Light = 15;
    private const int ChoiceSave = 1, ChoiceName = 2, ChoiceCancel = 3, ChoiceAutosave = 4, ChoiceQuit = 5;

    private readonly ShopFonts _fonts;
    private readonly Surface _background;
    private readonly byte[] _dac;
    private readonly SaveSession _session;
    private readonly SaveImage _image;
    private readonly Func<SaveDialogResult, IScreen?> _done;
    private readonly GraphText _text;
    private readonly Queue<ushort> _keys = new();
    private int _pendingMouse;
    private bool _waitingForRelease;

    // Name editor O3:37FF: DS:4822 as characters 1..20 (index 0 unused), length, cursor [bp-6], new cursor [bp-8],
    // changed [bp-C], finished [bp-B]; the screen under the box (GetImage (123, 83)–(197, 117)).
    private readonly char[] _chars = new char[22];
    private int _length, _cursor, _newCursor;
    private bool _editing, _changed, _nameDone, _extended;
    private readonly Surface _underBox = new();

    /// <param name="fonts">Fonts from BOMB.EXE (SmallFont, font 2).</param>
    /// <param name="background">The background of the status screens (buffer DS:E5BC).</param>
    /// <param name="dac">6-bit DAC of the status screens (768 bytes).</param>
    /// <param name="session">Save name DS:4822 and autosave DS:4818; opening proposes GAMEn (SP5).</param>
    /// <param name="image">What S and Q write.</param>
    /// <param name="done">Called when the dialog ends; returns the next screen (null quits).</param>
    public SaveDialog(ShopFonts fonts, Surface background, ReadOnlySpan<byte> dac, SaveSession session, SaveImage image,
        Func<SaveDialogResult, IScreen?> done)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(session);
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(done);
        if (dac.Length != 3 * 256)
            throw new ArgumentException("The DAC has 256 × 3 entries.", nameof(dac));
        _fonts = fonts;
        _background = background;
        _dac = dac.ToArray();
        _session = session;
        _image = image;
        _done = done;
        _text = new GraphText(fonts.Default);
        background.Pixels.CopyTo(Screen.Pixels, 0);
        DrawDialog();
    }

    /// <summary>Video memory of the dialog (palette indices).</summary>
    public Surface Screen { get; } = new();

    /// <summary>6-bit DAC of the screen.</summary>
    public ReadOnlySpan<byte> Dac => _dac;

    /// <summary>Whether the name editor is open.</summary>
    public bool EditingName => _editing;

    /// <summary>The name editor for the gamepad (only in the remake).</summary>
    public PadTextField? PadText =>
        _editing ? new PadTextField(PadMenu.FileCharacters, _chars[_cursor], _cursor, SaveSession.MaxNameLength) : null;

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        if (elapsed < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(elapsed), "Time cannot run backwards.");
        foreach (var key in input.Keys)
        {
            if ((key & 0xFF) == 0)
            {
                // Crt.ReadKey: an extended key comes as 0 and then its scan code.
                _keys.Enqueue(0);
                _keys.Enqueue((ushort)(key >> 8));
            }
            else
            {
                _keys.Enqueue((ushort)(key & 0xFF));
            }
        }

        if (_waitingForRelease)
        {
            if (input.MouseHolds(MouseButtons.Left) || input.MouseHolds(MouseButtons.Right))
                return this;
            _waitingForRelease = false;
            if (_pendingMouse != 0)
            {
                var result = Act(_pendingMouse);
                if (result.Ended)
                    return result.Next;
            }
        }

        while (_keys.Count > 0)
        {
            var character = (char)_keys.Dequeue();
            if (_editing)
            {
                NamePass(character);
                continue;
            }

            var result = Act(Choice(character));
            if (result.Ended)
                return result.Next;
        }

        if (!_editing && (input.MouseHolds(MouseButtons.Left) || input.MouseHolds(MouseButtons.Right)))
        {
            _pendingMouse = Hit(input.MouseX / 2, input.MouseY);
            _waitingForRelease = true;
        }

        return this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != Screen.Width || surface.Height != Screen.Height)
            throw new ArgumentException("The save dialog draws into a 320 x 200 surface only.", nameof(surface));
        Screen.Pixels.CopyTo(surface.Pixels, 0);
        MenuGraphics.ApplyDac(_dac, surface);
    }

    /// <summary>[ORIGINAL] O3:4AC2–4AF9: Q 5, A 4, C 3, N 2, S 1 after UpCase.</summary>
    private static int Choice(char key) => char.ToUpperInvariant(key) switch
    {
        'Q' => ChoiceQuit,
        'A' => ChoiceAutosave,
        'C' => ChoiceCancel,
        'N' => ChoiceName,
        'S' => ChoiceSave,
        _ => 0,
    };

    /// <summary>
    /// [ORIGINAL] O3:4B2B–4B9A (mouse x from 0DBD:022A, y from 0DBD:0256, both limits exclusive): 135 &lt; x &lt; 185 with
    /// 100 &lt; y &lt; 110 Save, 115 &lt; y &lt; 125 New Name, 130 &lt; y &lt; 140 Cancel; 100 &lt; y &lt; 110 with
    /// 190 &lt; x &lt; 260 Autosave, 60 &lt; x &lt; 130 Save &amp; Quit.
    /// </summary>
    public static int Hit(int x, int y)
    {
        var choice = 0;
        if (x > 135 && x < 185)
        {
            if (y > 100 && y < 110)
                choice = ChoiceSave;
            if (y > 115 && y < 125)
                choice = ChoiceName;
            if (y > 130 && y < 140)
                choice = ChoiceCancel;
        }

        if (y < 110 && y > 100)
        {
            if (x > 190 && x < 260)
                choice = ChoiceAutosave;
            if (x > 60 && x < 130)
                choice = ChoiceQuit;
        }

        return choice;
    }

    /// <summary>[ORIGINAL] O3:4BC7–4CE8: the actions; 1, 3 and 5 (set O3:46BE) end the dialog.</summary>
    private (bool Ended, IScreen? Next) Act(int choice)
    {
        switch (choice)
        {
            case ChoiceName:
                OpenName();
                return (false, null);
            case ChoiceAutosave:
                _session.ToggleAutosave();
                DrawAutosave();
                return (false, null);
            case ChoiceSave:
                _session.Save(_image);
                return (true, Close(SaveDialogResult.Saved));
            case ChoiceQuit:
                _session.Save(_image);
                return (true, Close(SaveDialogResult.Quit));
            case ChoiceCancel:
                return (true, Close(SaveDialogResult.Cancelled));
            default:
                return (false, null);
        }
    }

    /// <summary>[ORIGINAL] O3:4CE8–4D41: the screen comes back from the background; DS:4816 := 0 (the caller).</summary>
    private IScreen? Close(SaveDialogResult result)
    {
        _background.Pixels.CopyTo(Screen.Pixels, 0);
        return _done(result);
    }

    /// <summary>
    /// [ORIGINAL] O3:46E5–4AA1: box (100, 65)–(220, 95); SmallFont (2, horizontal, size 0) with SetUserCharSize(1, 1, 1,
    /// 1); the name proposal (SP5); "SAVE GAME" red (4) centred at (160, 69), "File Name:" light blue (9) left/centre
    /// at (105, 81), the name yellow (14) at (165, 81); buttons Save (135, 100)–(185, 110), Autosave (190, 100)–(260,
    /// 110), Save &amp; Quit (60, 100)–(130, 110), New Name (135, 115)–(185, 125), Cancel (135, 130)–(185, 140), each
    /// text brown (6) with its key letter yellow (14) on top.
    /// </summary>
    private void DrawDialog()
    {
        MenuGraphics.Frame(Screen, 100, 65, 220, 95, Face, Light, Dark);
        _text.SetTextStyle(_fonts.Small, TextDirection.Horizontal, 0);
        _text.SetUserCharSize(1, 1, 1, 1);
        _session.OpenDialog();
        _text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        _text.Color = 4;
        _text.OutTextXY(Screen, 160, 69, "SAVE GAME");
        _text.Color = 9;
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);
        _text.OutTextXY(Screen, 105, 81, "File Name:");
        _text.Color = 14;
        _text.OutTextXY(Screen, 165, 81, _session.Name);

        _text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        MenuGraphics.Frame(Screen, 135, 100, 185, 110, Face, Light, Dark);
        Label(160, 104, "Save", 160, "S   ");
        MenuGraphics.Frame(Screen, 190, 100, 260, 110, Face, Light, Dark);
        DrawAutosave();
        _text.SetTextJustify(HorizontalJustify.Center, VerticalJustify.Center);
        MenuGraphics.Frame(Screen, 60, 100, 130, 110, Face, Light, Dark);
        Label(95, 104, "Save & Quit", 96, "       Q   ");
        MenuGraphics.Frame(Screen, 135, 115, 185, 125, Face, Light, Dark);
        Label(160, 119, "New Name", 160, "N       ");
        MenuGraphics.Frame(Screen, 135, 130, 185, 140, Face, Light, Dark);
        Label(160, 134, "Cancel", 161, "C     ");
    }

    private void Label(int x, int y, string text, int keyX, string key)
    {
        _text.Color = 6;
        _text.OutTextXY(Screen, x, y, text);
        _text.Color = 14;
        _text.OutTextXY(Screen, keyX, y, key);
    }

    /// <summary>
    /// [ORIGINAL] O3:48BB–4922 and O3:4C1A–4CA2: button (190, 100)–(260, 110), "Autosave:" + "ON"/"OFF" (O2:0043) brown
    /// left/centre at (192, 104), "A" yellow on top.
    /// </summary>
    private void DrawAutosave()
    {
        MenuGraphics.Frame(Screen, 190, 100, 260, 110, Face, Light, Dark);
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);
        _text.Color = 6;
        _text.OutTextXY(Screen, 192, 104, "Autosave:" + (_session.Autosave ? "ON" : "OFF"));
        _text.Color = 14;
        _text.OutTextXY(Screen, 192, 104, "A");
    }

    /// <summary>
    /// [ORIGINAL] O3:37FF–3953: pad the name with spaces up to 8 (the length stays); keep (123, 83)–(197, 117); box (125,
    /// 85)–(195, 115); "FILE NAME:" magenta (5) left/top at (128, 85); sunken field (130, 100)–(190, 110); the
    /// characters black, left/centre, one by one; the length grows by one and the cursor stands there.
    /// </summary>
    private void OpenName()
    {
        _editing = true;
        _nameDone = false;
        Array.Fill(_chars, ' ');
        var name = _session.Name;
        name.CopyTo(0, _chars, 1, Math.Min(name.Length, 20));
        _length = Math.Min(name.Length, 20);
        Screen.Pixels.CopyTo(_underBox.Pixels, 0);
        MenuGraphics.Frame(Screen, 125, 85, 195, 115, Face, Light, Dark);
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Top);
        _text.SetUserCharSize(1, 1, 1, 1);
        _text.Color = 5;
        _text.OutTextXY(Screen, 128, 85, "FILE NAME:");
        MenuGraphics.Frame(Screen, 130, 100, 190, 110, Face, Dark, Light);
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);
        _text.Color = 0;
        for (var k = 1; k <= _length; k++)
            _text.OutTextXY(Screen, NameX(k), NameY, _chars[k].ToString());
        _length++;
        _cursor = _length;
        DrawCell(_cursor, cursor: true);
    }

    private static int NameX(int position) => NameFirstX + NamePitch * (position - 1);

    /// <summary>
    /// [ORIGINAL] O3:3532 (with cursor) / O3:3672: three nested rectangles in the face colour clear the cell
    /// (x − 1, 100)–(x + 4, 110), the character is drawn black at (x, 104); O3:3532 also copies (x − 1, 109)–(x + 4, 110)
    /// from the background buffer DS:E5BC as the cursor.
    /// </summary>
    private void DrawCell(int position, bool cursor)
    {
        var x = NameX(position);
        MenuGraphics.Rectangle(Screen, x - 1, 100, x + 4, 110, Face);
        MenuGraphics.Rectangle(Screen, x, 101, x + 3, 109, Face);
        MenuGraphics.Rectangle(Screen, x + 1, 102, x + 2, 108, Face);
        _text.Color = 0;
        _text.OutTextXY(Screen, x, NameY, _chars[position].ToString());
        if (cursor)
            MenuGraphics.CopyRect(_background, Screen, x - 1, 109, x + 4, 110);
    }

    /// <summary>
    /// [ORIGINAL] One ReadKey of the loop O3:395C–3AE2: Backspace (set O3:377C) clears the character before the cursor and
    /// the one under it; Enter and Esc (O3:379C) finish; letters and digits (O3:37BC) are written in upper case (UpCase) at
    /// the cursor; 0 reads the scan code: Home clears the name (name := "  ", no redraw), Del clears at the cursor, End
    /// goes to the end, Left/Right (DS:3719 = 75 / DS:3718 = 77) move. Cursor and length stay at most 8.
    /// </summary>
    private void NamePass(char character)
    {
        if (_extended)
        {
            _extended = false;
            ExtendedPass((byte)character);
            Finish();
            return;
        }

        _changed = false;
        if (character == '\b' && _cursor > 1)
        {
            _newCursor = _cursor - 1;
            _chars[_newCursor] = ' ';
            _chars[_newCursor + 1] = ' ';
            _changed = true;
        }

        if (character is '\r' or '\x1B')
        {
            _nameDone = true;
            _changed = true;
        }

        if (character is (>= '0' and <= '9') or (>= 'A' and <= 'Z') or (>= 'a' and <= 'z'))
        {
            _chars[_cursor] = char.ToUpperInvariant(character);
            _changed = true;
            _newCursor = _cursor + 1;
            if (_length < _newCursor)
                _length++;
        }

        if (character == '\0')
        {
            _extended = true;
            return;
        }

        Finish();
    }


    private void ExtendedPass(byte scan)
    {
        _changed = false;
        if (scan == 0x47)
        {
            // [ORIGINAL] O3:3A04–3A48.
            if (_length >= 1)
            {
                for (_cursor = _length; ; _cursor--)
                {
                    _chars[_cursor] = ' ';
                    DrawCell(_cursor, cursor: true);
                    DrawCell(_cursor, cursor: false);
                    if (_cursor == 1)
                        break;
                }
            }

            _chars[1] = ' ';
            _chars[2] = ' ';
            _length = 2;
            _newCursor = 1;
        }

        if (scan == 0x53)
        {
            _chars[_cursor] = ' ';
            _changed = true;
            _newCursor = _cursor;
        }

        if (scan == 0x4F)
        {
            _changed = true;
            _newCursor = _length;
        }

        if (scan == 0x4B && _cursor > 1)
        {
            _newCursor = _cursor - 1;
            _changed = true;
        }

        if (scan == 0x4D && _length > _cursor)
        {
            _newCursor = _cursor + 1;
            _changed = true;
        }
    }

    /// <summary>
    /// [ORIGINAL] O3:3AB1–3B29: after a change limit cursor and length to 8, redraw the old cell, move; when finished
    /// drop trailing characters of the set O3:37DF = {0, 32}, put the screen under the box back; then O3:4BD1–4BFF: bar
    /// (164, 76)–(218, 86) in the face colour and the name yellow at (165, 81).
    /// </summary>
    private void Finish()
    {
        if (!_changed)
            return;
        _newCursor = Math.Min(_newCursor, SaveSession.MaxNameLength);
        _length = Math.Min(_length, SaveSession.MaxNameLength);
        DrawCell(_cursor, cursor: false);
        _cursor = _newCursor;
        if (!_nameDone)
        {
            DrawCell(_cursor, cursor: true);
            return;
        }

        while (_length > 0 && _chars[_length] is ' ' or '\0')
            _length--;
        _session.Rename(new string(_chars, 1, _length));
        MenuGraphics.CopyRect(_underBox, Screen, 123, 83, 197, 117);
        _editing = false;
        MenuGraphics.Bar(Screen, 164, 76, 218, 86, Face);
        _text.Color = 14;
        _text.OutTextXY(Screen, 165, 81, _session.Name);
    }
}
