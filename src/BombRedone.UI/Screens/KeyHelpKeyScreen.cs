using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;

namespace BombRedone.UI.Screens;

/// <summary>
/// F1 and Ctrl+Q over all screens: while the any-time keys are on (<see cref="Enabled"/>, DS:4766) F1 shows the key overview
/// <see cref="KeyHelpScreen"/> and Ctrl+Q the quit query <see cref="KeyHelpQuitScreen"/> over the screen of the moment; the
/// game gets no time until they close. Lies around the <see cref="BossKeyScreen"/>, whose F10 works also inside them.
/// </summary>
/// <remarks>
/// [ORIGINAL] The keyboard handler calls the hook UC02:0349 (BOMB.EXE 0x0DA09) after every key press (docs/analyse/tastenhilfe.md
/// §2): F10 runs the boss screen whatever DS:4766 holds; otherwise, with DS:4766 = 1, the hook sets DS:4766 = 0 and for
/// F1 (DS:4565) runs U431:1A63, else for Ctrl (DS:4547 or DS:4647) and Q (DS:453A) U431:0C98, then sets DS:4766 = 1. DS:4766 is set at the round start (O4:44AE) and cleared at the round
/// end (O4:4E6B) – and set by every return from the boss screen (UC02:0367 → U431:0006), so after F10 and Space outside a
/// round F1 works in menus too, until the next round end. The overview runs inside the interrupt: the interrupted code
/// stands still (palette rotation off, UC79:001E/0027), the sound is switched off (NoSound). The quit query also runs
/// inside the interrupt but leaves the rotation on (no UC79:001E; DOSBox session 8, s8_104): see the parameter rotate.
/// [APPROX] Keys typed in the same update as F1 are dropped with it (the original would see later keys after closing).
/// Ctrl+Q opens on the update in which the pair becomes held (the hook runs on every make code: with Ctrl and Q held,
/// any further key would open it again in the original).
/// The mouse pointer is not drawn by the remake, so hiding and showing it (UE11:005A/004D) has no counterpart.
/// </remarks>
public sealed class KeyHelpKeyScreen : IScreen
{
    /// <summary>BIOS key word of F1 (scan code 3Bh).</summary>
    public const ushort F1 = 0x3B00;

    /// <summary>Scan code of Q (key table DS:452A + 10h = DS:453A).</summary>
    public const int ScanQ = 0x10;

    private readonly BossKeyScreen _boss;
    private readonly BitmapFont _font;
    private readonly Func<bool[]> _heldKeys;
    private readonly Func<PlayerControl?> _controlOnTurn;
    private readonly Action? _noSound;
    private readonly Func<IScreen?> _quit;
    private readonly Func<bool> _queryOpen;
    private readonly Action<TimeSpan>? _rotate;
    private readonly Surface _capture = new();
    private PlayerControl _control;
    private bool _ctrlQ, _quitting;

    /// <param name="boss">The boss key with the game inside.</param>
    /// <param name="font">8 x 8 DefaultFont.</param>
    /// <param name="heldKeys">The held-key table DS:452A.</param>
    /// <param name="controlOnTurn">
    /// Control of the player on turn (DS:E5A6 + 2 · DS:47EE), asked on every update; null keeps the last one. The game says
    /// null while it plays back a shot or deaths (DS:47EE is still the shooter then, Core is already at the next turn) and
    /// outside rounds (DS:47EE keeps the last player). Before the first answer: <see cref="PlayerControl.None"/>, as
    /// DS:47EE = 0 and DS:E5A6 = 0 after the program start (probe tastenhilfe.py).
    /// </param>
    /// <param name="noSound">Crt.NoSound when the overview or the query opens (null: no sound output).</param>
    /// <param name="queryOpen">
    /// True while another query of the hook is open (the Mass Kill query): the any-time keys are off then. [ORIGINAL] UC02:0349
    /// runs U431:0000 (DS:4766 = 0) before the Mass Kill query U431:0A6F and U431:0006 after it (probe tastenhilfe.py hook,
    /// review T-1). Default: none.
    /// </param>
    /// <param name="quit">
    /// Y in the quit query: the program ends with <see cref="KeyHelpQuitScreen.AbortMessage"/> and exit code
    /// <see cref="KeyHelpQuitScreen.AbortExitCode"/>; returns the next screen (null ends). Default: end.
    /// </param>
    /// <param name="rotate">
    /// Runs the palette rotation of the interrupted screen for the given time (null: none). [ORIGINAL] The quit query
    /// U431:0C98 does not turn the rotation off (no UC79:001E, docs/analyse/tastenhilfe.md §4; DOSBox session 8, video
    /// s8_104): while it is open the rotation goes on, the game itself stands still. The key overview turns it off.
    /// </param>
    public KeyHelpKeyScreen(BossKeyScreen boss, BitmapFont font, Func<bool[]> heldKeys, Func<PlayerControl?> controlOnTurn,
        Action? noSound = null, Func<IScreen?>? quit = null, Func<bool>? queryOpen = null, Action<TimeSpan>? rotate = null)
    {
        ArgumentNullException.ThrowIfNull(boss);
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(heldKeys);
        ArgumentNullException.ThrowIfNull(controlOnTurn);
        _boss = boss;
        _font = font;
        _heldKeys = heldKeys;
        _controlOnTurn = controlOnTurn;
        _noSound = noSound;
        _quit = quit ?? (() => null);
        _queryOpen = queryOpen ?? (() => false);
        _rotate = rotate;
    }

    /// <summary>
    /// DS:4766: the any-time keys are on (the game sets it at the round start and clears it at the round end).
    /// [ORIGINAL] UC02:044B (start of the unit) sets it to 0, so it starts off.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>The key overview while it shows, otherwise null.</summary>
    public KeyHelpScreen? Help { get; private set; }

    /// <summary>The quit query while it shows, otherwise null.</summary>
    public KeyHelpQuitScreen? Quit { get; private set; }

    /// <summary>The boss key with the game inside.</summary>
    public BossKeyScreen BossKey => _boss;

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        if (_boss.Boss is null && _controlOnTurn() is { } control)
            _control = control;
        var held = _heldKeys();
        var ctrlQ = (held[Scancode.Ctrl] || held[Scancode.RightCtrl]) && held[ScanQ];
        var ctrlQPressed = ctrlQ && !_ctrlQ;
        _ctrlQ = ctrlQ;

        // [ORIGINAL] UC02:0349: F10 is tested before DS:4766, also while the overview or the query runs (nested interrupt).
        // While the boss screen shows, no hook runs: UC02:00BC keeps the hook (UC48:02DD), sets it to nil (UC48:02C9) and
        // sets it back at the end (UC02:0340), so the boss screen gets the keys alone.
        if (_boss.Boss is not null)
            return BossUpdate(elapsed, input);
        var open = Help is not null || Quit is not null;
        if (input.Keys.Contains(BossKeyScreen.F10))
            return BossUpdate(elapsed, open ? input with { Keys = [BossKeyScreen.F10] } : input);

        if (Help is not null)
        {
            if (Help.Update(elapsed, input) != Help)
                Help = null;
            return this;
        }

        if (Quit is not null)
        {
            // [ORIGINAL] U431:0C98 leaves the palette rotation on (no UC79:001E): it runs on, the game stands still.
            _rotate?.Invoke(elapsed);
            var next = Quit.Update(elapsed, input);
            if (next == Quit)
                return this;
            Quit = null;
            return _quitting ? _quit() : this;
        }

        var on = Enabled && !_queryOpen();
        if (on && input.Keys.Contains(F1))
        {
            _noSound?.Invoke();
            _boss.Draw(_capture);
            Help = new KeyHelpScreen(_font, _capture, _control, _heldKeys, () => null);
            return this;
        }

        if (on && ctrlQPressed)
        {
            _noSound?.Invoke();
            _boss.Draw(_capture);
            _quitting = false;
            Quit = new KeyHelpQuitScreen(_font, _capture, _heldKeys, () =>
            {
                _quitting = true;
                return null;
            }, () => null);
            return this;
        }

        return BossUpdate(elapsed, input);
    }

    public void Draw(Surface surface)
    {
        if (_boss.Boss is null && Help is not null)
        {
            Help.Draw(surface);
        }
        else if (_boss.Boss is null && Quit is not null)
        {
            // The query in the palette of the moment: the interrupted screen gives the rotated DAC.
            _boss.Draw(surface);
            Quit.Screen.Pixels.CopyTo(surface.Pixels, 0);
        }
        else
        {
            _boss.Draw(surface);
        }
    }

    private IScreen? BossUpdate(TimeSpan elapsed, ScreenInput input)
    {
        var wasOpen = _boss.Boss is not null;
        if ((Help is not null || Quit is not null) && !wasOpen)
        {
            // Only F10 reaches the boss key: it opens the boss screen without running the interrupted game.
            _boss.Update(TimeSpan.Zero, input);
            return this;
        }

        var next = _boss.Update(elapsed, input);
        if (next is null)
            return null;
        // [ORIGINAL] UC02:0364–0367: after the boss screen the hook runs U431:0006 (DS:4766 = 1).
        if (wasOpen && _boss.Boss is null)
            Enabled = true;
        return this;
    }
}
