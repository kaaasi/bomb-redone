using BombRedone.Core.Setup;
using BombRedone.Formats;

namespace BombRedone.UI.Screens;

/// <summary>
/// F1 over all screens: while the any-time keys are on (<see cref="Enabled"/>, DS:4766) F1 shows the key overview
/// <see cref="KeyHelpScreen"/> over the screen of the moment; the game gets no time until it closes. Lies around the
/// <see cref="BossKeyScreen"/>, whose F10 works also inside the overview.
/// </summary>
/// <remarks>
/// [ORIGINAL] The keyboard handler calls the hook UC02:0349 (BOMB.EXE 0x0DA09) after every key press (docs/analyse/tastenhilfe.md
/// §2): F10 runs the boss screen whatever DS:4766 holds; otherwise, with DS:4766 = 1, the hook sets DS:4766 = 0 and for
/// F1 (DS:4565) runs U431:1A63, then sets DS:4766 = 1. DS:4766 is set at the round start (O4:44AE) and cleared at the round
/// end (O4:4E6B) – and set by every return from the boss screen (UC02:0367 → U431:0006), so after F10 and Space outside a
/// round F1 works in menus too, until the next round end. The overview runs inside the interrupt: the interrupted code
/// stands still (palette rotation off, UC79:001E/0027), the sound is switched off (NoSound).
/// [APPROX] Keys typed in the same update as F1 are dropped with it (the original would see later keys after closing).
/// The mouse pointer is not drawn by the remake, so hiding and showing it (UE11:005A/004D) has no counterpart.
/// </remarks>
public sealed class KeyHelpKeyScreen : IScreen
{
    /// <summary>BIOS key word of F1 (scan code 3Bh).</summary>
    public const ushort F1 = 0x3B00;

    private readonly BossKeyScreen _boss;
    private readonly BitmapFont _font;
    private readonly Func<bool[]> _heldKeys;
    private readonly Func<PlayerControl?> _controlOnTurn;
    private readonly Action? _noSound;
    private readonly Surface _capture = new();
    private PlayerControl _control;

    /// <param name="boss">The boss key with the game inside.</param>
    /// <param name="font">8 x 8 DefaultFont.</param>
    /// <param name="heldKeys">The held-key table DS:452A.</param>
    /// <param name="controlOnTurn">
    /// Control of the player on turn (DS:E5A6 + 2 · DS:47EE), asked on every update; null keeps the last one. The game says
    /// null while it plays back a shot or deaths (DS:47EE is still the shooter then, Core is already at the next turn) and
    /// outside rounds (DS:47EE keeps the last player). Before the first answer: <see cref="PlayerControl.None"/>, as
    /// DS:47EE = 0 and DS:E5A6 = 0 after the program start (probe tastenhilfe.py).
    /// </param>
    /// <param name="noSound">Crt.NoSound when the overview opens (null: no sound output).</param>
    public KeyHelpKeyScreen(BossKeyScreen boss, BitmapFont font, Func<bool[]> heldKeys, Func<PlayerControl?> controlOnTurn,
        Action? noSound = null)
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
    }

    /// <summary>DS:4766: the any-time keys are on (the game sets it at the round start and clears it at the round end).</summary>
    public bool Enabled { get; set; }

    /// <summary>The key overview while it shows, otherwise null.</summary>
    public KeyHelpScreen? Help { get; private set; }

    /// <summary>The boss key with the game inside.</summary>
    public BossKeyScreen BossKey => _boss;

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        if (_boss.Boss is null && _controlOnTurn() is { } control)
            _control = control;

        // [ORIGINAL] UC02:0349: F10 is tested before DS:4766, also while the overview runs (nested interrupt).
        if (_boss.Boss is not null)
            return BossUpdate(elapsed, input);
        if (input.Keys.Contains(BossKeyScreen.F10))
            return BossUpdate(elapsed, Help is null ? input : input with { Keys = [BossKeyScreen.F10] });

        if (Help is not null)
        {
            if (Help.Update(elapsed, input) != Help)
                Help = null;
            return this;
        }

        if (Enabled && input.Keys.Contains(F1))
        {
            _noSound?.Invoke();
            _boss.Draw(_capture);
            Help = new KeyHelpScreen(_font, _capture, _control, _heldKeys, () => null);
            return this;
        }

        return BossUpdate(elapsed, input);
    }

    public void Draw(Surface surface)
    {
        if (Help is not null && _boss.Boss is null)
            Help.Draw(surface);
        else
            _boss.Draw(surface);
    }

    private IScreen? BossUpdate(TimeSpan elapsed, ScreenInput input)
    {
        var wasOpen = _boss.Boss is not null;
        if (Help is not null && !wasOpen)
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
