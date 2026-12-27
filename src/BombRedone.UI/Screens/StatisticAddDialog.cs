using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// Dialog "# TO ADD:" of the status screen: O3:5717 (BOMB.OVR 0x0E1A3); docs/analyse/statistik.md ST6–ST9. Like the
/// original it draws into the video memory of the status screen and restores the window when it closes.
/// </summary>
public sealed class StatisticAddDialog : IScreen, IPadTextScreen
{
    private const byte Face = MenuGraphics.FrameFace, Light = 15, Dark = MenuGraphics.FrameDark;
    private const byte TitleColor = 5, TextColor = 0;

    /// <summary>[ORIGINAL] O3:575B: the window saved with GetImage (128, 83)–(192, 117).</summary>
    private const int SavedLeft = 128, SavedTop = 83, SavedRight = 192, SavedBottom = 117;

    /// <summary>[ORIGINAL] O3:59CF–59E1: at most three characters.</summary>
    public const int MaxLength = 3;

    private readonly Surface _screen;
    private readonly Surface _background;
    private readonly Surface _saved = new();
    private readonly byte[] _dac;
    private readonly GraphText _text;
    private readonly Func<int, IScreen?> _close;

    // The Pascal string s (String[255], O3:571E): characters 1..255, the length and the position p of the cursor.
    private readonly char[] _chars = new char[256];
    private int _length;
    private int _position;
    private int _next;

    /// <param name="fonts">Fonts from BOMB.EXE.</param>
    /// <param name="screen">Video memory of the status screen; drawn into and restored on closing.</param>
    /// <param name="background">The background of the status screen (buffer DS:E5BC); the cursor is a piece of it.</param>
    /// <param name="dac">DAC of the status screen (the dialog changes no entry).</param>
    /// <param name="close">Called with the number to add (0 for an empty or invalid entry); returns the next screen.</param>
    public StatisticAddDialog(ShopFonts fonts, Surface screen, Surface background, ReadOnlySpan<byte> dac,
        Func<int, IScreen?> close)
    {
        ArgumentNullException.ThrowIfNull(fonts);
        ArgumentNullException.ThrowIfNull(screen);
        ArgumentNullException.ThrowIfNull(background);
        ArgumentNullException.ThrowIfNull(close);
        _screen = screen;
        _background = background;
        _dac = dac.ToArray();
        _close = close;
        _text = new GraphText(fonts.Default);
        // The dialog sets no font: the SmallFont of the status screen stays (O3:5CB5, also after the statistics).
        _text.SetTextStyle(fonts.Small, TextDirection.Horizontal, 1);
        _text.SetUserCharSize(1, 1, 1, 1);

        // [ORIGINAL] O3:5732–5759: s is padded with spaces to three characters, its length stays 0.
        Array.Fill(_chars, '\0');
        for (var i = _length + 1; i <= MaxLength; i++)
            _chars[i] = ' ';

        MenuGraphics.CopyRect(_screen, _saved, SavedLeft, SavedTop, SavedRight, SavedBottom);
        // [ORIGINAL] O3:5775–57F8: window, "# TO ADD:" in colour 5 left/top at (133, 85), the field with light and dark
        // edges swapped, text colour 0 left/centre.
        MenuGraphics.Frame(_screen, 130, 85, 190, 115, Face, Light, Dark);
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Top);
        _text.Color = TitleColor;
        _text.OutTextXY(_screen, 133, 85, "# TO ADD:");
        MenuGraphics.Frame(_screen, 135, 100, 185, 110, Face, Dark, Light);
        _text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);
        _text.Color = TextColor;
        for (var i = 1; i <= _length; i++)
            _text.OutTextXY(_screen, CharX(i), 104, _chars[i].ToString());

        // [ORIGINAL] O3:5852–5865: length + 1, position = length, then the character with the cursor.
        _length++;
        _position = _length;
        DrawCharacter(_position, cursor: true);
    }

    /// <summary>6-bit DAC of the screen.</summary>
    public ReadOnlySpan<byte> Dac => _dac;

    /// <summary>Text of the field (length and characters as the original holds them).</summary>
    public string Text => new(_chars, 1, _length);

    /// <summary>The number for the gamepad (only in the remake).</summary>
    public PadTextField PadText => new(PadMenu.Digits, _chars[_position], _position, MaxLength);

    /// <summary>Position of the cursor (1..3).</summary>
    public int Position => _position;

    /// <summary>x of character <paramref name="i"/> (1-based). [ORIGINAL] O3:5818–5826: 138 + 6 (i − 1).</summary>
    public static int CharX(int i) => 6 * (i - 1) + 138;

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        foreach (var key in input.Keys)
        {
            if (Press(key))
                return Finish();
        }

        return this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != _screen.Width || surface.Height != _screen.Height)
            throw new ArgumentException("The dialog draws into a 320 x 200 surface only.", nameof(surface));
        _screen.Pixels.CopyTo(surface.Pixels, 0);
        MenuGraphics.ApplyDac(_dac, surface);
    }

    /// <summary>One key (O3:5875–59F7); true at Enter or Esc.</summary>
    private bool Press(ushort key)
    {
        var c = (char)(key & 0xFF);
        var changed = false;
        var done = false;
        // [ORIGINAL] O3:5881: backspace (#8) with p > 1 clears s[p − 1] and s[p].
        if (c == '\b' && _position > 1)
        {
            _next = _position - 1;
            _chars[_next] = ' ';
            _chars[_next + 1] = ' ';
            changed = true;
        }

        // [ORIGINAL] O3:58B1: Enter and Esc both end the dialog and take the number.
        if (c is '\r' or '\x1B')
        {
            done = true;
            changed = true;
        }

        // [ORIGINAL] O3:58C9: a digit goes to s[p]; the length grows to p + 1.
        if (c is >= '0' and <= '9')
        {
            _chars[_position] = c;
            changed = true;
            _next = _position + 1;
            if (_length < _next)
                _length++;
        }

        if (c == '\0')
            changed |= Extended(key >> 8);

        if (!changed)
            return false;
        // [ORIGINAL] O3:59CF–59F7: position and length at most 3, the old character without and the new one with cursor.
        if (_next > MaxLength)
            _next = MaxLength;
        if (_length > MaxLength)
            _length = MaxLength;
        DrawCharacter(_position, cursor: false);
        _position = _next;
        if (done)
            return true;
        DrawCharacter(_position, cursor: true);
        return false;
    }

    /// <summary>[ORIGINAL] O3:590D–59C2: extended keys; true if one of them changed the field.</summary>
    private bool Extended(int scan)
    {
        var changed = false;
        if (scan == 0x47)
        {
            // Home: every character from the end down to 1 with and without cursor (p runs down to 1), then s := "  "
            // without redrawing; this key alone counts as no change.
            for (var i = _length; i >= 1; i--)
            {
                _position = i;
                _chars[i] = ' ';
                DrawCharacter(i, cursor: true);
                DrawCharacter(i, cursor: false);
            }

            _chars[1] = ' ';
            _chars[2] = ' ';
            _length = 2;
            _next = 1;
        }

        if (scan == 0x53)
        {
            // Del: s[p] := ' '.
            _chars[_position] = ' ';
            changed = true;
            _next = _position;
        }

        if (scan == 0x4F)
        {
            // End: p := length.
            changed = true;
            _next = _length;
        }

        if (scan == 0x4B && _position > 1)
        {
            // Left (DS:3719).
            _next = _position - 1;
            changed = true;
        }

        if (scan == 0x4D && _length > _position)
        {
            // Right (DS:3718).
            _next = _position + 1;
            changed = true;
        }

        return changed;
    }

    /// <summary>
    /// [ORIGINAL] O3:5443 (with cursor) and O3:5587 (without): three rectangles in colour 18 around character
    /// <paramref name="i"/>, the character in colour 0 at (x, 104); with cursor (x − 1, 109)–(x + 4, 110) from the
    /// background of the status screen (statistik.md ST7).
    /// </summary>
    private void DrawCharacter(int i, bool cursor)
    {
        var x = CharX(i);
        MenuGraphics.Rectangle(_screen, x - 1, 100, x + 4, 110, Face);
        MenuGraphics.Rectangle(_screen, x, 101, x + 3, 109, Face);
        MenuGraphics.Rectangle(_screen, x + 1, 102, x + 2, 108, Face);
        _text.Color = TextColor;
        _text.OutTextXY(_screen, x, 104, _chars[i].ToString());
        if (cursor)
            MenuGraphics.CopyRect(_background, _screen, x - 1, 109, x + 4, 110);
    }

    /// <summary>
    /// [ORIGINAL] O3:59FA–5A5B: trailing spaces and #0 are cut, Val(s) (0 for an empty or invalid text, DS:4742 is the
    /// error position), the window is put back.
    /// </summary>
    private IScreen? Finish()
    {
        while (_length > 0 && _chars[_length] is ' ' or '\0')
            _length--;
        MenuGraphics.CopyRect(_saved, _screen, SavedLeft, SavedTop, SavedRight, SavedBottom);
        return _close(Val(new string(_chars, 1, _length)));
    }

    /// <summary>
    /// Val of the runtime for an Integer as far as the dialog needs it (digits and spaces only): leading spaces are skipped,
    /// then only digits; otherwise (also for an empty text) the result is 0. [ORIGINAL] Probe statistik.py cases 5, 7, 11.
    /// </summary>
    public static int Val(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var digits = text.TrimStart(' ');
        if (digits.Length == 0 || !digits.All(char.IsAsciiDigit))
            return 0;
        return int.Parse(digits, System.Globalization.CultureInfo.InvariantCulture);
    }
}
