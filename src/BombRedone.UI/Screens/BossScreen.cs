namespace BombRedone.UI.Screens;

/// <summary>
/// The boss screen of the boss key F10: a sham DOS prompt in text mode 80 × 25 (640 × 400 pixels). Esc saves the game as
/// BOSS and ends the program, the space bar returns to the interrupted screen; other keys do nothing.
/// </summary>
/// <remarks>
/// <para>[ORIGINAL] 0C02:00BC (BOMB.EXE 0x0D77C, docs/analyse/speichern.md SP13): INT 10h with AX = 3 (BOMB.EXE 0x0D850),
/// TextColor(7) (0x0D858), GotoXY(1, 2) (0x0D863), Write of the prompt (0x0D868–0x0D8BE), no line feed; then the loop
/// over the held keys Esc (DS:452B, 0x0D8C3) and space (DS:4563, 0x0D8F1). Picture s5_13 (bilder/runde-1): "C:\&gt;" light
/// grey (attribute 7) in row 2 from column 1, the cursor after it, black elsewhere.</para>
/// <para>[ORIGINAL] The string constants of the unit, 0C02:0000–00BB: 0C02:00BC changes to the root directory with the
/// first one (GetDir before and after, BOMB.EXE 0x0D875–0x0D891), writes that directory and the second one as the prompt,
/// and saves with the third one appended to the directory of before (SaveSession.BossName); the three lines of SP14
/// follow.</para>
/// <para>[ORIGINAL] SP14 (not enough memory for the picture) never occurs in the remake: the picture of the interrupted
/// screen is always kept, so the space bar always returns.</para>
/// </remarks>
public sealed class BossScreen : IScreen
{
    public const int Width = 640;
    public const int Height = 400;
    public const int Columns = 80;
    public const int Rows = 25;
    public const int CellWidth = 8;

    /// <summary>[ORIGINAL] TextColor(7) at 0x0D851: light grey on black.</summary>
    public const byte Attribute = 0x07;

    /// <summary>
    /// [ORIGINAL] Picture s5_13: the cursor covers the scan lines 13 and 14 of its cell (y 29 and 30), the shape 0D–0Eh of
    /// mode 3 with 16 scan lines per character.
    /// </summary>
    public const int CursorTop = 13, CursorBottom = 14;

    /// <summary>
    /// [APPROX] The cursor blinks with the frames of the 400-line text mode (70.086 Hz): on for 8 frames, off for 8, as the
    /// VGA does with 1/16 of the frame rate; the DOSBox source of the blinking is not in the reference repository. The
    /// picture s5_13 shows it on; the screen starts with it on.
    /// </summary>
    public static readonly TimeSpan BlinkHalfPeriod = TimeSpan.FromSeconds(8 / 70.086);

    /// <summary>
    /// [ORIGINAL] The 16 colours of the text mode as the attribute controller of mode 3 maps them (6-bit DAC values; the
    /// palette of the DOSBox picture s5_13 has the same colours at the same indices).
    /// </summary>
    public static readonly IReadOnlyList<(byte Red, byte Green, byte Blue)> TextColors =
    [
        (0x00, 0x00, 0x00), (0x00, 0x00, 0x2A), (0x00, 0x2A, 0x00), (0x00, 0x2A, 0x2A),
        (0x2A, 0x00, 0x00), (0x2A, 0x00, 0x2A), (0x2A, 0x15, 0x00), (0x2A, 0x2A, 0x2A),
        (0x15, 0x15, 0x15), (0x15, 0x15, 0x3F), (0x15, 0x3F, 0x15), (0x15, 0x3F, 0x3F),
        (0x3F, 0x15, 0x15), (0x3F, 0x15, 0x3F), (0x3F, 0x3F, 0x15), (0x3F, 0x3F, 0x3F),
    ];

    private readonly BossFont _font;
    private readonly IScreen? _interrupted;
    private readonly Func<IScreen?> _escape;
    private TimeSpan _time;

    /// <param name="font">The 8 × 16 characters.</param>
    /// <param name="interrupted">The screen the space bar returns to.</param>
    /// <param name="escape">Esc: saves as BOSS; returns the next screen (null ends the program, as the original's Halt(0)).</param>
    /// <param name="drive">Drive letter of the current directory (GetDir(0)).</param>
    public BossScreen(BossFont font, IScreen? interrupted, Func<IScreen?> escape, char drive = 'C')
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(escape);
        _font = font;
        _interrupted = interrupted;
        _escape = escape;
        Prompt = char.ToUpperInvariant(drive) + @":\>";
    }

    /// <summary>The text in row 2 ("C:\&gt;").</summary>
    public string Prompt { get; }

    /// <summary>Cursor position: column and row from 0 (after the prompt in row 2).</summary>
    public (int Column, int Row) Cursor => (Prompt.Length, 1);

    /// <summary>Whether the blinking cursor is drawn now.</summary>
    public bool CursorVisible => _time.Ticks / BlinkHalfPeriod.Ticks % 2 == 0;

    /// <summary>
    /// [ORIGINAL] 0x0D8C3–0x0D8F6: Esc is tested before the space bar. [APPROX] The original reads the held-key table of its
    /// keyboard handler; here the typed keys count, as in <see cref="LoadDialog"/>.
    /// </summary>
    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        if (elapsed > TimeSpan.Zero)
            _time += elapsed;
        if (input.Keys.Contains(BiosKey.Escape))
            return _escape();
        if (input.Keys.Contains(BiosKey.Space))
            return _interrupted;
        return this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (surface.Width != Width || surface.Height != Height)
            throw new ArgumentException($"The boss screen draws into a {Width} x {Height} surface only.", nameof(surface));
        surface.Clear(0);
        for (var i = 0; i < TextColors.Count; i++)
        {
            var (r, g, b) = TextColors[i];
            surface.Palette[i] = 0xFF000000u | ((uint)Formats.Palette.Widen(b) << 16) |
                                 ((uint)Formats.Palette.Widen(g) << 8) | Formats.Palette.Widen(r);
        }

        for (var i = 0; i < Prompt.Length; i++)
            DrawCharacter(surface, i, 1, (byte)Prompt[i]);
        if (CursorVisible)
        {
            var (column, row) = Cursor;
            for (var y = CursorTop; y <= CursorBottom; y++)
            {
                for (var x = 0; x < CellWidth; x++)
                    surface[column * CellWidth + x, row * BossFont.CellHeight + y] = Attribute & 0x0F;
            }
        }
    }

    private void DrawCharacter(Surface surface, int column, int row, byte code)
    {
        var rows = _font.GetRows(code);
        for (var y = 0; y < BossFont.CellHeight; y++)
        {
            for (var x = 0; x < CellWidth; x++)
            {
                var on = (rows[y] & (0x80 >> x)) != 0;
                surface[column * CellWidth + x, row * BossFont.CellHeight + y] = on ? (byte)(Attribute & 0x0F) : (byte)(Attribute >> 4);
            }
        }
    }
}
