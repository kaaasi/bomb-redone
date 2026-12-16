namespace BombRedone.UI.Screens;

/// <summary>
/// The boss key over all screens: passes time and input to the current screen until F10 is typed, then shows the
/// <see cref="BossScreen"/> instead; the space bar there returns to the interrupted screen, Esc saves and ends.
/// </summary>
/// <remarks>
/// [ORIGINAL] The keyboard handler calls the hook 0C02:0349 (BOMB.EXE 0x0DA09, set up at 0000:0337) after every key press;
/// for F10 (DS:456E) it runs 0C02:00BC at once, so the boss key works on every screen, also within a round
/// (docs/analyse/speichern.md SP13). The interrupted screen gets no time while the boss screen shows (the original loops
/// inside the interrupt). [APPROX] The keys typed in the same update as F10 are dropped with it (the original empties the
/// keyboard buffer when it returns, BOMB.EXE 0x0D9E6).
/// </remarks>
public sealed class BossKeyScreen : IScreen
{
    /// <summary>BIOS key word of F10 (scan code 44h).</summary>
    public const ushort F10 = 0x4400;

    private readonly BossFont _font;
    private readonly Func<IScreen?> _escape;
    private readonly char _drive;
    private readonly Action? _noSound;

    /// <param name="first">The first screen of the game.</param>
    /// <param name="font">The characters of the boss screen.</param>
    /// <param name="escape">Esc on the boss screen: save as BOSS; the result is the next screen (null ends the program).</param>
    /// <param name="drive">Drive letter of the prompt.</param>
    /// <param name="noSound">
    /// Crt.NoSound when the boss screen opens (null: no sound output). [ORIGINAL] UC02:013D (BOMB.EXE 0x0D7FD) calls
    /// 11F8:02F4 before it saves the screen.
    /// </param>
    public BossKeyScreen(IScreen first, BossFont font, Func<IScreen?> escape, char drive = 'C', Action? noSound = null)
    {
        ArgumentNullException.ThrowIfNull(first);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(escape);
        Inner = first;
        _font = font;
        _escape = escape;
        _drive = drive;
        _noSound = noSound;
    }

    /// <summary>The screen of the game (the interrupted one while the boss screen shows).</summary>
    public IScreen Inner { get; private set; }

    /// <summary>The boss screen while it shows, otherwise null.</summary>
    public BossScreen? Boss { get; private set; }

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        if (Boss is not null)
        {
            var next = Boss.Update(elapsed, input);
            if (next == Boss)
                return this;
            Boss = null;
            if (next is null)
                return null;
            Inner = next;
            return this;
        }

        if (input.Keys.Contains(F10))
        {
            _noSound?.Invoke();
            Boss = new BossScreen(_font, Inner, _escape, _drive);
            return this;
        }

        var inner = Inner.Update(elapsed, input);
        if (inner is null)
            return null;
        Inner = inner;
        return this;
    }

    public void Draw(Surface surface)
    {
        if (Boss is not null)
            Boss.Draw(surface);
        else
            Inner.Draw(surface);
    }
}
