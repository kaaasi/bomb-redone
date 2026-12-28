using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>What the settings change at the window.</summary>
internal interface IPictureSwitches
{
    bool FullScreen { get; set; }

    bool AspectCorrection { get; set; }
}

/// <summary>
/// The settings opened from the main menu of a program run (<see cref="ProgramRun"/>). They lie outside the recorded screens:
/// the game gets no update while they show.
/// </summary>
/// <param name="picture">The window; null: there is none (tests).</param>
/// <param name="applyVolume">Hands the volume of the settings to the sound device.</param>
/// <param name="pressed">The keys down now.</param>
internal sealed class SettingsPage(SettingsMemory memory, IPictureSwitches? picture, Action applyVolume,
    Func<IReadOnlyCollection<Keys>> pressed) : ISettingsControl
{
    /// <summary>The keys down when they were last asked for the choice of a key.</summary>
    private HashSet<Keys> _before = [];

    private ScreenHost? _screen;

    private PadMenu _pad = new();

    /// <summary>The settings screen while it shows.</summary>
    public ScreenHost? Shown => _screen;

    public int Volume
    {
        get => memory.Current.Volume;
        set
        {
            memory.Current = memory.Current with { Volume = value };
            applyVolume();
        }
    }

    public bool FullScreen
    {
        get => picture?.FullScreen ?? false;
        set
        {
            if (picture is not null)
                picture.FullScreen = value;
        }
    }

    public bool AspectCorrection
    {
        get => picture?.AspectCorrection ?? true;
        set
        {
            if (picture is not null)
                picture.AspectCorrection = value;
        }
    }

    public bool RememberOptions
    {
        get => memory.Current.RememberOptions;
        set => memory.Current = memory.Current with { RememberOptions = value };
    }

    public bool Gamepad
    {
        get => memory.Current.Gamepad;
        set => memory.Current = memory.Current with { Gamepad = value };
    }

    public PadBindings PadButtons => memory.Current.PadButtons;

    public void RestorePadButtons() => memory.Current = memory.Current with { PadButtons = PadBindings.Original };

    public string? ChoosePadButton(PadAction action)
    {
        // Switched off no gamepad is asked: there would be no button to wait for.
        if (!Gamepad)
            return "Switch the gamepad on first.";
        var now = pressed();
        var givenUp = now.Contains(Keys.Escape) && !_before.Contains(Keys.Escape);
        _before = [.. now];
        if (givenUp)
            return "";
        // Of two buttons pressed at once the first in their order.
        var button = Enum.GetValues<PadButtons>().FirstOrDefault(b => PadBindings.Actions.Any(a => PadBindings.Original[a] == b)
            && (_pad.Pressed & b) != 0);
        if (button == UI.Screens.PadButtons.None)
            return null;
        var buttons = PadButtons;
        var owner = PadBindings.Actions.Single(a => buttons[a] == button);
        memory.Current = memory.Current with { PadButtons = buttons.With(action, button) };
        return owner == action ? "" : "Exchanged: " + PadBindings.Label(owner);
    }

    public IReadOnlyDictionary<TurnKey, string> ChangedKeys => memory.Current.Keys.Names;

    public void RestoreKeys() => memory.Current = memory.Current with { Keys = KeyBindings.Original };

    public void StartChoice() => _before = [.. pressed()];

    public string? ChooseKey(TurnKey action)
    {
        var now = pressed();
        var fresh = now.Where(k => !_before.Contains(k) && !DesktopInput.WindowKeys.Contains(k)
            && !DesktopInput.ModifierKeys.Contains(k)).ToList();
        _before = [.. now];
        if ((_pad.Pressed & UI.Screens.PadButtons.B) != 0)
            return "";
        if (fresh.Count == 0)
            return null;
        var key = fresh[0];
        if (key == Keys.Escape)
            return "";
        if (!KeyBindings.CanBeChosen(key))
            return "This key cannot be used.";
        var keys = memory.Current.Keys;
        if (keys.With(action, key) is not { } changed)
            return "Used already: " + TurnKeys.Label(keys.ActionOf(key)!.Value);
        memory.Current = memory.Current with { Keys = changed };
        return "";
    }

    public void RestoreDefaults()
    {
        memory.Current = RemakeSettings.Default;
        applyVolume();
        FullScreen = false;
        AspectCorrection = true;
    }

    /// <summary>Shows the settings over the picture of <paramref name="screens"/>.</summary>
    public void Open(ScreenHost screens, BitmapFont font)
    {
        var surface = new Surface();
        screens.Draw(surface);
        _screen = new ScreenHost(new SettingsScreen(font, surface, this));
        _pad = new PadMenu();
    }

    /// <returns>False once the player has left the settings.</returns>
    public bool Update(TimeSpan elapsed, ScreenInput input)
    {
        _pad.Take(elapsed, input.Pad?.Buttons ?? UI.Screens.PadButtons.None);
        if (_screen is not null)
            _screen.Update(elapsed, _pad.Type(input, _screen.Current!));
        if (_screen is { IsRunning: false })
            _screen = null;
        return _screen is not null;
    }
}

/// <summary>
/// Keeps keys, mouse buttons and those of the gamepad that are down when the settings close from the game until they are let go. It works on what
/// the game takes in, before the recording: the replay gets the same.
/// </summary>
internal sealed class HeldBack
{
    private readonly bool[] _keys = new bool[Scancode.Count];

    /// <summary>All keys held back, also those the held-key table does not know (L): they repeat their character too.</summary>
    private readonly HashSet<Keys> _down = [];
    private bool _active, _mouse;
    private PadButtons _pad;

    /// <param name="held">The held-key table now.</param>
    /// <param name="pressed">The keys down now.</param>
    public void Start(bool[] held, IReadOnlyCollection<Keys> pressed, ScreenInput input)
    {
        held.CopyTo(_keys, 0);
        _down.Clear();
        _down.UnionWith(pressed);
        _mouse = input.Mouse != MouseButtons.None;
        _pad = input.Pad?.Buttons ?? PadButtons.None;
        _active = true;
    }

    /// <summary>The held-key table without the keys held back; one that is up counts again from then on.</summary>
    public bool[] Held(bool[] table)
    {
        if (!_active)
            return table;
        bool[] rest = [.. table];
        for (var i = 0; i < rest.Length; i++)
        {
            _keys[i] &= table[i];
            rest[i] &= !_keys[i];
        }

        return rest;
    }

    /// <summary>
    /// The input of an update without the mouse buttons and those of the gamepad held back. While a key is, typed characters are dropped too: they may
    /// be its repetition. That includes the update in which it is let go, the character may have come before.
    /// </summary>
    /// <param name="held">The held-key table now; asked only while something is held back.</param>
    /// <param name="pressed">The keys down now; asked like <paramref name="held"/>.</param>
    public ScreenInput Input(ScreenInput input, Func<bool[]> held, Func<IReadOnlyCollection<Keys>> pressed)
    {
        if (!_active)
            return input;
        var key = _keys.Contains(true) || _down.Count > 0;
        Held(held());
        _down.IntersectWith(pressed());
        _mouse &= input.Mouse != MouseButtons.None;
        _pad &= input.Pad?.Buttons ?? PadButtons.None;
        _active = _mouse || _keys.Contains(true) || _down.Count > 0 || _pad != 0;
        return input with
        {
            Mouse = _mouse ? MouseButtons.None : input.Mouse,
            Pad = input.Pad is { } pad ? pad with { Buttons = pad.Buttons & ~_pad } : null,
            Keys = key ? [.. input.Keys.Where(k => k is < 0x21 or > 0x7E)] : input.Keys,
        };
    }
}
