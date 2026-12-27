using BombRedone.Core.Turn;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>
/// The keys of a turn as the player has set them (E3, decision R9-D4 = B). A changed key takes the place of the original one,
/// the keypad included, in the held-key table DS:452A (<see cref="HeldKeyTable"/>); typed characters stay as they are.
/// </summary>
/// <remarks>
/// Each action has one key, each key one action. Enter always fires and cannot be given away, neither can the keys that act at
/// any time (Esc, F keys, Ctrl), change others (Shift, Alt) or have a meaning of their own in a round (digits, Y and N).
/// </remarks>
internal sealed class KeyBindings
{
    /// <summary>The keys of the original.</summary>
    public static readonly KeyBindings Original = new([]);

    /// <summary>Scancodes of each action; those of the same meaning on the keypad are left out.</summary>
    private static readonly Dictionary<TurnKey, int[]> Codes = new()
    {
        [TurnKey.TurretLeft] = [Scancode.Left],
        [TurnKey.TurretRight] = [Scancode.Right],
        [TurnKey.PowerUp] = [Scancode.Up],
        [TurnKey.PowerDown] = [Scancode.Down],
        [TurnKey.FastPowerUp] = [Scancode.PageUp],
        [TurnKey.FastPowerDown] = [Scancode.PageDown],
        [TurnKey.NextWeapon] = [Scancode.Tab],
        [TurnKey.PreviousWeapon] = [Scancode.LeftShift, Scancode.Tab],
        [TurnKey.Fire] = [Scancode.Space],
        [TurnKey.Direction] = [Scancode.I],
        [TurnKey.GuidanceH] = [Scancode.H],
        [TurnKey.GuidanceV] = [Scancode.V],
    };

    /// <summary>The keys of the original, the first of an action before that of the keypad. Shift+Tab is none of its own.</summary>
    private static readonly (Keys Key, TurnKey Action)[] OriginalKeys =
    [
        (Keys.Left, TurnKey.TurretLeft), (Keys.NumPad4, TurnKey.TurretLeft),
        (Keys.Right, TurnKey.TurretRight), (Keys.NumPad6, TurnKey.TurretRight),
        (Keys.Up, TurnKey.PowerUp), (Keys.NumPad8, TurnKey.PowerUp),
        (Keys.Down, TurnKey.PowerDown), (Keys.NumPad2, TurnKey.PowerDown),
        (Keys.PageUp, TurnKey.FastPowerUp), (Keys.NumPad9, TurnKey.FastPowerUp),
        (Keys.PageDown, TurnKey.FastPowerDown), (Keys.NumPad3, TurnKey.FastPowerDown),
        (Keys.Tab, TurnKey.NextWeapon), (Keys.Space, TurnKey.Fire), (Keys.I, TurnKey.Direction),
        (Keys.H, TurnKey.GuidanceH), (Keys.V, TurnKey.GuidanceV),
    ];

    /// <summary>Names of the keys that can be chosen, at most <see cref="TurnKeys.MaxNameLength"/> characters of ASCII.</summary>
    private static readonly Dictionary<Keys, string> KeyNames = BuildNames();

    private readonly Dictionary<TurnKey, Keys> _changed;

    private KeyBindings(Dictionary<TurnKey, Keys> changed)
    {
        _changed = changed;
        Names = changed.ToDictionary(c => c.Key, c => KeyNames[c.Value]);
    }

    /// <summary>The changed keys, in the order of the actions.</summary>
    public IEnumerable<(TurnKey Action, Keys Key)> Changed => _changed.OrderBy(c => c.Key).Select(c => (c.Key, c.Value));

    public bool IsOriginal => _changed.Count == 0;

    /// <summary>Names of the changed keys for the screens.</summary>
    public IReadOnlyDictionary<TurnKey, string> Names { get; }

    public static bool CanBeChosen(Keys key) => KeyNames.ContainsKey(key);

    /// <summary>What <paramref name="key"/> does now; null: nothing of a turn that can be changed.</summary>
    public TurnKey? ActionOf(Keys key)
    {
        foreach (var (action, changed) in _changed)
        {
            if (changed == key)
                return action;
        }

        return OriginalActionOf(key) is { } original && !_changed.ContainsKey(original) ? original : null;
    }

    /// <summary>
    /// The keys with <paramref name="key"/> for <paramref name="action"/>; null if another action has it. The key of the
    /// original brings its keypad key back too. For the previous weapon the key of the next one stands for Shift with it, the
    /// way of the original.
    /// </summary>
    public KeyBindings? With(TurnKey action, Keys key)
    {
        if (!CanBeChosen(key))
            throw new ArgumentOutOfRangeException(nameof(key));
        var owner = ActionOf(key);
        var back = action == TurnKey.PreviousWeapon && owner == TurnKey.NextWeapon;
        if (owner is not null && owner != action && !back)
            return null;
        var changed = new Dictionary<TurnKey, Keys>(_changed);
        if (back || OriginalKeys.FirstOrDefault(o => o.Action == action) == (key, action))
            changed.Remove(action);
        else
            changed[action] = key;
        return new KeyBindings(changed);
    }

    /// <summary>The keys of a file or a recording.</summary>
    /// <exception cref="FormatException">A key that cannot be chosen, or one for two actions.</exception>
    public static KeyBindings Of(IEnumerable<(TurnKey Action, Keys Key)> changed)
    {
        var all = new Dictionary<TurnKey, Keys>();
        foreach (var (action, key) in changed)
        {
            if (!Enum.IsDefined(action) || !CanBeChosen(key) || !all.TryAdd(action, key))
                throw new FormatException("a key that cannot be used");
        }

        var bindings = new KeyBindings(all);
        foreach (var (action, key) in all)
        {
            // A keypad key given to another action is no conflict: the action keeps its first key.
            if (all.Any(o => o.Key != action && o.Value == key)
                || OriginalKeys.Any(o => o.Key == key && o.Action != action && !all.ContainsKey(o.Action) && IsFirst(o)))
                throw new FormatException("a key for two actions");
        }

        return bindings;
    }

    /// <summary>
    /// The scancodes <paramref name="key"/> holds down; null: the key means what it means in the original.
    /// </summary>
    public IReadOnlyList<int>? CodesOf(Keys key)
    {
        foreach (var (action, changed) in _changed)
        {
            if (changed == key)
                return Codes[action];
        }

        return OriginalActionOf(key) is { } original && _changed.ContainsKey(original) ? [] : null;
    }

    private static bool IsFirst((Keys Key, TurnKey Action) original) =>
        OriginalKeys.First(o => o.Action == original.Action) == original;

    private static TurnKey? OriginalActionOf(Keys key)
    {
        foreach (var (original, action) in OriginalKeys)
        {
            if (original == key)
                return action;
        }

        return null;
    }

    private static Dictionary<Keys, string> BuildNames()
    {
        var names = new Dictionary<Keys, string>
        {
            [Keys.Left] = "Left", [Keys.Right] = "Right", [Keys.Up] = "Up", [Keys.Down] = "Down",
            [Keys.PageUp] = "PgUp", [Keys.PageDown] = "PgDn", [Keys.Home] = "Home", [Keys.End] = "End",
            [Keys.Insert] = "Ins", [Keys.Delete] = "Del", [Keys.Space] = "Space", [Keys.Tab] = "Tab", [Keys.Back] = "Bksp",
            [Keys.Decimal] = "Num .", [Keys.Divide] = "Num /", [Keys.Multiply] = "Num *", [Keys.Subtract] = "Num -",
            // MonoGame gives the characters of the keys; "+" of a German keyboard and that of the keypad are the same to it.
            [Keys.Add] = "+", [Keys.Oem8] = "#", [Keys.OemQuotes] = "'", [Keys.OemComma] = ",", [Keys.OemMinus] = "-",
            [Keys.OemPeriod] = ".", [Keys.OemQuestion] = "/", [Keys.OemSemicolon] = ";", [Keys.OemBackslash] = "<",
            [Keys.OemPlus] = "=", [Keys.OemOpenBrackets] = "[", [Keys.OemPipe] = "\\", [Keys.OemCloseBrackets] = "]",
            [Keys.OemTilde] = "`",
        };
        for (var key = Keys.A; key <= Keys.Z; key++)
        {
            if (key is not (Keys.Y or Keys.N))
                names[key] = key.ToString();
        }

        for (var i = 0; i <= 9; i++)
            names[Keys.NumPad0 + i] = $"Num {i}";
        return names;
    }
}

/// <summary>
/// The held-key table DS:452A with the keys the player has set. While Ctrl is held the original keys count, so that Ctrl+S, P,
/// R, Q and M work whatever these letters are used for.
/// </summary>
internal sealed class HeldKeyTable
{
    private static readonly Keys[] CtrlLetters = [Keys.S, Keys.P, Keys.R, Keys.Q, Keys.M];

    /// <summary>Letters pressed with Ctrl and not let go since; without this they would act when Ctrl goes up first.</summary>
    private readonly HashSet<Keys> _withCtrl = [];

    public bool[] Held(IReadOnlyCollection<Keys> pressed, KeyBindings bindings)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        ArgumentNullException.ThrowIfNull(bindings);
        var held = DesktopInput.HeldScancodes(pressed);
        if (bindings.IsOriginal)
            return held;
        if (pressed.Contains(Keys.LeftControl) || pressed.Contains(Keys.RightControl))
        {
            _withCtrl.UnionWith(CtrlLetters.Where(pressed.Contains));
            return held;
        }

        _withCtrl.IntersectWith(pressed);
        Array.Clear(held);
        foreach (var key in pressed)
        {
            if (_withCtrl.Contains(key))
                continue;
            foreach (var code in bindings.CodesOf(key) ?? [DesktopInput.ToScancode(key)])
                held[code] = true;
        }

        held[0] = false; // ToScancode of keys the game does not read
        return held;
    }
}
