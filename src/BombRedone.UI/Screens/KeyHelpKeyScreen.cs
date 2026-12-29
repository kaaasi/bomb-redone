using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;

namespace BombRedone.UI.Screens;

/// <summary>
/// Any-time keys whose effect lies outside the screens (docs/analyse/tastenhilfe.md §2); <see cref="KeyHelpKeyScreen"/>
/// hands them to the game.
/// </summary>
public enum AnyTimeKey
{
    /// <summary>F3 "Decrease Background Speed": DS:E8C2 + 1 up to 100, copy to DS:E8DD (UC02:038D).</summary>
    SlowerRotation,

    /// <summary>F4 "Increase Background Speed": DS:E8C2 − 1 down to 0, copy to DS:E8DD (UC02:03A8).</summary>
    FasterRotation,

    /// <summary>Ctrl+S: toggles "Effect" DS:E8B3, NoSound when it goes off (UC02:03D3).</summary>
    SoundSwitch,

    /// <summary>Ctrl+R "Randomize Background Colors": U431:000C (UC02:0432).</summary>
    NewColors,
}

/// <summary>
/// The any-time keys over all screens: while they are on (<see cref="Enabled"/>, DS:4766) F1 shows the key overview
/// <see cref="KeyHelpScreen"/>, Ctrl+Q the quit query <see cref="KeyHelpQuitScreen"/> and Ctrl+P the status window
/// <see cref="StatusWindow"/> over the screen of the moment (the game gets no time until they close); F3, F4, Ctrl+S and
/// Ctrl+R go to the game (<see cref="AnyTimeKey"/>). Lies around the <see cref="BossKeyScreen"/>, whose F10 works also inside them.
/// </summary>
/// <remarks>
/// [ORIGINAL] The keyboard handler calls the hook UC02:0349 (BOMB.EXE 0x0DA09) after every key press (docs/analyse/tastenhilfe.md
/// §2): F10 runs the boss screen whatever DS:4766 holds; otherwise, with DS:4766 = 1, the hook sets DS:4766 = 0 and for
/// F1 (DS:4565) runs U431:1A63, else F3 (DS:4567) and F4 (DS:4568) change the palette speed, else with Ctrl (DS:4547 or
/// DS:4647) S (DS:4549) toggles the sound, M (DS:455C) opens the Mass Kill query (<see cref="PlayfieldRoundScreen"/>),
/// Q (DS:453A) runs U431:0C98, P (DS:4543) U431:0F1B, R (DS:453D) U431:000C; then it sets DS:4766 = 1. One effect per
/// key press (an else chain in this order). DS:4766 is set at the round start (O4:44AE) and cleared at the round
/// end (O4:4E6B) – and set by every return from the boss screen (UC02:0367 → U431:0006), so after F10 and Space outside a
/// round F1 works in menus too, until the next round end. The overview runs inside the interrupt: the interrupted code
/// stands still (palette rotation off, UC79:001E/0027), the sound is switched off (NoSound). The quit query also runs
/// inside the interrupt but leaves the rotation on (no UC79:001E; DOSBox session 8, s8_104): see the parameter rotate.
/// [APPROX] Keys typed in the same update as F1 are dropped with it (the original would see later keys after closing).
/// [APPROX] F3 and F4 count as typed key words (each make code, also the typematic repeat, runs the hook in the original);
/// the Ctrl keys S, Q, P and R act on the update in which the pair becomes held (the hook clears the letter, so the
/// letter has to be pressed again). The status window, like the quit query, leaves the rotation on (U431:0F1B calls
/// UE11:005A and NoSound, not UC79:001E).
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

    /// <summary>BIOS key words of F3 and F4 (scan codes 3Dh, 3Eh).</summary>
    public const ushort F3 = 0x3D00, F4 = 0x3E00;

    /// <summary>Scan codes of S, P and R (key table DS:452A + 1Fh, 19h, 13h = DS:4549, DS:4543, DS:453D).</summary>
    public const int ScanS = 0x1F, ScanP = 0x19, ScanR = 0x13;

    private readonly BossKeyScreen _boss;
    private readonly BitmapFont _font;
    private readonly Func<bool[]> _heldKeys;
    private readonly Func<PlayerControl?> _controlOnTurn;
    private readonly Action? _noSound;
    private readonly Func<IScreen?> _quit;
    private readonly Func<bool> _queryOpen;
    private readonly Action<TimeSpan>? _rotate;
    private readonly Action<AnyTimeKey>? _anyTime;
    private readonly Func<StatusWindowData?>? _status;
    private readonly Func<IReadOnlyDictionary<TurnKey, string>>? _changedKeys;
    private readonly Func<PadBindings?>? _padBindings;
    private readonly PadMenu _pad = new();
    private readonly Surface _capture = new();

    /// <summary>Buttons of the gamepad that went down over the overview or the status window and are still down.</summary>
    private PadButtons _closing;
    private PlayerControl _control;
    private bool _ctrlQ, _ctrlS, _ctrlP, _ctrlR, _quitting;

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
    /// <param name="anyTime">F3, F4, Ctrl+S and Ctrl+R: the game carries them out (null: they do nothing).</param>
    /// <param name="status">
    /// Ctrl+P: the values of the status window U431:0F1B; null (or a null answer) opens none. [APPROX] The remake knows
    /// them only within a round; the original also opens the window after F10 and Space outside a round.
    /// </param>
    /// <param name="changedKeys">Asked when the overview opens: names of the keys the player has changed (null: none).</param>
    /// <param name="padBindings">The buttons of the gamepad players in their turns (only in the remake); null: those at first.</param>
    public KeyHelpKeyScreen(BossKeyScreen boss, BitmapFont font, Func<bool[]> heldKeys, Func<PlayerControl?> controlOnTurn,
        Action? noSound = null, Func<IScreen?>? quit = null, Func<bool>? queryOpen = null, Action<TimeSpan>? rotate = null,
        Action<AnyTimeKey>? anyTime = null, Func<StatusWindowData?>? status = null,
        Func<IReadOnlyDictionary<TurnKey, string>>? changedKeys = null, Func<PadBindings?>? padBindings = null)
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
        _anyTime = anyTime;
        _status = status;
        _changedKeys = changedKeys;
        _padBindings = padBindings;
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

    /// <summary>The status window (Ctrl+P) while it shows, otherwise null.</summary>
    public StatusWindow? Status { get; private set; }

    /// <summary>The boss key with the game inside.</summary>
    public BossKeyScreen BossKey => _boss;

    /// <remarks>
    /// [APPROX] The gamepad (only in the remake, E4): outside the rounds it types keys (<see cref="PadMenu"/>), within them the
    /// turn reads it. In the turn of a gamepad player two buttons open the overview and the status window, but not
    /// where a dialog has them (<see cref="PadDialogs.Buttons"/>). What is down when a
    /// screen, a window or a query goes away counts only after it was up.
    /// </remarks>
    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        _pad.Take(elapsed, input.Pad?.Buttons ?? PadButtons.None);
        if (input.Pad is not null)
            input = input with { Pad = new PadInput(_pad.Held) { Pressed = _pad.Pressed } };
        var (boss, help, status, quit, query, inner) = (_boss.Boss, Help, Status, Quit, _queryOpen(), _boss.Inner);
        var next = UpdateScreens(elapsed, input);
        if (inner != _boss.Inner)
            _pad.Changed(inner, _boss.Inner);
        else if ((boss is not null && _boss.Boss is null) || (help is not null && Help is null) || (status is not null && Status is null)
            || (quit is not null && Quit is null) || (query && !_queryOpen()))
            _pad.HoldBack();
        return next;
    }

    private IScreen? UpdateScreens(TimeSpan elapsed, ScreenInput input)
    {
        if (_boss.Boss is null && _controlOnTurn() is { } control)
            _control = control;
        var held = _heldKeys();
        var ctrl = held[Scancode.Ctrl] || held[Scancode.RightCtrl];
        var ctrlQPressed = Pressed(ctrl && held[ScanQ], ref _ctrlQ);
        var ctrlSPressed = Pressed(ctrl && held[ScanS], ref _ctrlS);
        var ctrlPPressed = Pressed(ctrl && held[ScanP], ref _ctrlP);
        var ctrlRPressed = Pressed(ctrl && held[ScanR], ref _ctrlR);

        // [ORIGINAL] UC02:0349: F10 is tested before DS:4766, also while the overview or the query runs (nested interrupt).
        // While the boss screen shows, no hook runs: UC02:00BC keeps the hook (UC48:02DD), sets it to nil (UC48:02C9) and
        // sets it back at the end (UC02:0340), so the boss screen gets the keys alone.
        if (_boss.Boss is not null)
            return BossUpdate(elapsed, input);
        var open = Help is not null || Quit is not null || Status is not null;
        if (input.Keys.Contains(BossKeyScreen.F10))
            return BossUpdate(elapsed, open ? input with { Keys = [BossKeyScreen.F10] } : input);

        if (Help is not null)
        {
            if (Help.Update(elapsed, WithClosing(input)) != Help)
                Help = null;
            return this;
        }

        if (Status is not null)
        {
            // [ORIGINAL] U431:0F1B leaves the palette rotation on (no UC79:001E): it runs on, the game stands still.
            _rotate?.Invoke(elapsed);
            if (Status.Update(elapsed, WithClosing(input)) != Status)
                Status = null;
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
        _closing = PadButtons.None;
        var padTurn = _control == PlayerControl.Gamepad && input.Pad is not null;
        var dialog = (_boss.Inner as IPadTurnScreen)?.Dialog ?? PadDialog.None;
        var padPressed = padTurn ? _pad.Pressed & ~dialog.Buttons() : PadButtons.None;
        var bindings = _padBindings?.Invoke() ?? PadBindings.Original;
        if (on && (input.Keys.Contains(F1) || (padPressed & bindings[PadAction.KeyList]) != 0))
        {
            _noSound?.Invoke();
            _boss.Draw(_capture);
            // Without a gamepad the keyboard steers its player, so the overview lists the keys.
            var listed = _control == PlayerControl.Gamepad && !padTurn ? PlayerControl.Keyboard : _control;
            Help = new KeyHelpScreen(_font, _capture, listed, _heldKeys, () => null, _changedKeys?.Invoke(), bindings, dialog);
            return this;
        }

        if (on && input.Keys.Contains(F3))
            return AnyTime(AnyTimeKey.SlowerRotation, elapsed, input);
        if (on && input.Keys.Contains(F4))
            return AnyTime(AnyTimeKey.FasterRotation, elapsed, input);
        if (on && ctrlSPressed)
            return AnyTime(AnyTimeKey.SoundSwitch, elapsed, input);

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

        if (on && (ctrlPPressed || (padPressed & bindings[PadAction.Status]) != 0) && _status?.Invoke() is { } data)
        {
            // [ORIGINAL] U431:0F22–0F27: mouse pointer off, NoSound; the window saves the screen and draws over it.
            _noSound?.Invoke();
            _boss.Draw(_capture);
            Status = new StatusWindow(_font, _capture, WindowDac(), data, () => null);
            return this;
        }

        if (on && ctrlRPressed)
            return AnyTime(AnyTimeKey.NewColors, elapsed, input);

        return BossUpdate(elapsed, input);
    }

    /// <summary>Any button but the D-pad closes the overview and the status window, down and up again like a mouse button.</summary>
    private ScreenInput WithClosing(ScreenInput input)
    {
        _closing = (_closing | _pad.Pressed & ~PadButtons.Directions) & _pad.Held;
        return _closing == 0 ? input : input with { Mouse = input.Mouse | MouseButtons.Left };
    }

    /// <summary>A DAC for the status window; <see cref="Draw"/> shows it in the DAC of the interrupted screen instead.</summary>
    private static byte[] WindowDac()
    {
        var dac = new byte[Formats.Palette.ByteLength];
        MenuGraphics.DefaultColors.CopyTo(dac);
        return dac;
    }

    private static bool Pressed(bool now, ref bool before)
    {
        var pressed = now && !before;
        before = now;
        return pressed;
    }

    /// <summary>
    /// The game carries out <paramref name="key"/>; the interrupted screen goes on in the same update (the hook runs inside
    /// the keyboard interrupt and returns).
    /// </summary>
    private IScreen? AnyTime(AnyTimeKey key, TimeSpan elapsed, ScreenInput input)
    {
        _anyTime?.Invoke(key);
        return BossUpdate(elapsed, input);
    }

    public void Draw(Surface surface)
    {
        if (_boss.Boss is null && Help is not null)
        {
            Help.Draw(surface);
        }
        else if (_boss.Boss is null && (Quit?.Screen ?? Status?.Screen) is { } window)
        {
            // The query or the window in the palette of the moment: the interrupted screen gives the rotated DAC (the
            // DAC handed to the status window is not used here).
            _boss.Draw(surface);
            window.Pixels.CopyTo(surface.Pixels, 0);
        }
        else
        {
            _boss.Draw(surface);
        }
    }

    private IScreen? BossUpdate(TimeSpan elapsed, ScreenInput input)
    {
        var wasOpen = _boss.Boss is not null;
        if ((Help is not null || Quit is not null || Status is not null) && !wasOpen)
        {
            // Only F10 reaches the boss key: it opens the boss screen without running the interrupted game.
            _boss.Update(TimeSpan.Zero, input);
            return this;
        }

        if (wasOpen)
            input = _pad.Type(input, _boss.Boss!);
        else if (_boss.Inner is not (PlayfieldRoundScreen or PlayfieldTurnScreen))
            input = _pad.Type(input, _boss.Inner);
        var next = _boss.Update(elapsed, input);
        if (next is null)
            return null;
        // [ORIGINAL] UC02:0364–0367: after the boss screen the hook runs U431:0006 (DS:4766 = 1).
        if (wasOpen && _boss.Boss is null)
            Enabled = true;
        return this;
    }
}
