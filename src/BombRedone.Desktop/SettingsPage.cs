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

    public IReadOnlyDictionary<TurnKey, string> ChangedKeys => memory.Current.Keys.Names;

    public void RestoreKeys() => memory.Current = memory.Current with { Keys = KeyBindings.Original };

    public void StartKeyChoice() => _before = [.. pressed()];

    public string? ChooseKey(TurnKey action)
    {
        var now = pressed();
        var fresh = now.Where(k => !_before.Contains(k) && !DesktopInput.WindowKeys.Contains(k)
            && !DesktopInput.ModifierKeys.Contains(k)).ToList();
        _before = [.. now];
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
    }

    /// <returns>False once the player has left the settings.</returns>
    public bool Update(TimeSpan elapsed, ScreenInput input)
    {
        _screen?.Update(elapsed, input);
        if (_screen is { IsRunning: false })
            _screen = null;
        return _screen is not null;
    }
}

/// <summary>
/// Keeps keys and mouse buttons that are down when the settings close from the game until they are let go. It works on what
/// the game takes in, before the recording: the replay gets the same.
/// </summary>
internal sealed class HeldBack
{
    private readonly bool[] _keys = new bool[Scancode.Count];

    /// <summary>All keys held back, also those the held-key table does not know (L): they repeat their character too.</summary>
    private readonly HashSet<Keys> _down = [];
    private bool _active, _mouse;

    /// <param name="held">The held-key table now.</param>
    /// <param name="pressed">The keys down now.</param>
    public void Start(bool[] held, IReadOnlyCollection<Keys> pressed, ScreenInput input)
    {
        held.CopyTo(_keys, 0);
        _down.Clear();
        _down.UnionWith(pressed);
        _mouse = input.Mouse != MouseButtons.None;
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
    /// The input of an update without the mouse buttons held back. While a key is, typed characters are dropped too: they may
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
        _active = _mouse || _keys.Contains(true) || _down.Count > 0;
        return input with
        {
            Mouse = _mouse ? MouseButtons.None : input.Mouse,
            Keys = key ? [.. input.Keys.Where(k => k is < 0x21 or > 0x7E)] : input.Keys,
        };
    }
}
