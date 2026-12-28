using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>What the player does in a turn with a key that the settings can change (E3, decision R9-D4 = B).</summary>
public enum TurnKey
{
    TurretLeft,
    TurretRight,
    PowerUp,
    PowerDown,
    FastPowerUp,
    FastPowerDown,
    NextWeapon,
    PreviousWeapon,
    Fire,

    /// <summary>I of the original: the other direction.</summary>
    Direction,
    GuidanceH,
    GuidanceV,
}

/// <summary>Names of the keys of a turn on the screens. [APPROX] Only in the remake; the original has fixed keys.</summary>
public static class TurnKeys
{
    /// <summary>Longest name of a single key; two of them fit into the line of the guidance (<see cref="KeyHelpScreen"/>).</summary>
    public const int MaxNameLength = 5;

    public static IReadOnlyList<TurnKey> All { get; } = Enum.GetValues<TurnKey>();

    public static string Label(TurnKey key) => key switch
    {
        TurnKey.TurretLeft => "Turret Left",
        TurnKey.TurretRight => "Turret Right",
        TurnKey.PowerUp => "Increase Power",
        TurnKey.PowerDown => "Decrease Power",
        TurnKey.FastPowerUp => "Fast Increase Power",
        TurnKey.FastPowerDown => "Fast Decrease Power",
        TurnKey.NextWeapon => "Next Weapon",
        TurnKey.PreviousWeapon => "Previous Weapon",
        TurnKey.Fire => "Fire",
        TurnKey.Direction => "Change Direction",
        TurnKey.GuidanceH => "Guidance H",
        TurnKey.GuidanceV => "Guidance V",
        _ => throw new ArgumentOutOfRangeException(nameof(key)),
    };

    /// <summary>Scancodes of each action; those of the same meaning on the keypad are left out.</summary>
    public static IReadOnlyList<int> Scancodes(TurnKey key) => key switch
    {
        TurnKey.TurretLeft => [Scancode.Left],
        TurnKey.TurretRight => [Scancode.Right],
        TurnKey.PowerUp => [Scancode.Up],
        TurnKey.PowerDown => [Scancode.Down],
        TurnKey.FastPowerUp => [Scancode.PageUp],
        TurnKey.FastPowerDown => [Scancode.PageDown],
        TurnKey.NextWeapon => [Scancode.Tab],
        TurnKey.PreviousWeapon => [Scancode.LeftShift, Scancode.Tab],
        TurnKey.Fire => [Scancode.Space],
        TurnKey.Direction => [Scancode.I],
        TurnKey.GuidanceH => [Scancode.H],
        TurnKey.GuidanceV => [Scancode.V],
        _ => throw new ArgumentOutOfRangeException(nameof(key)),
    };

    /// <summary>The key that counts now.</summary>
    /// <param name="changed">Names of the changed keys.</param>
    public static string Name(TurnKey key, IReadOnlyDictionary<TurnKey, string> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        if (changed.TryGetValue(key, out var name))
            return name;
        return key switch
        {
            TurnKey.TurretLeft => "Left",
            TurnKey.TurretRight => "Right",
            TurnKey.PowerUp => "Up",
            TurnKey.PowerDown => "Down",
            TurnKey.FastPowerUp => "PgUp",
            TurnKey.FastPowerDown => "PgDn",
            TurnKey.NextWeapon => "Tab",
            // Shift with the key for the next weapon always goes back.
            TurnKey.PreviousWeapon => "Shift-" + Name(TurnKey.NextWeapon, changed),
            TurnKey.Fire => "Space",
            TurnKey.Direction => "I",
            TurnKey.GuidanceH => "H",
            TurnKey.GuidanceV => "V",
            _ => throw new ArgumentOutOfRangeException(nameof(key)),
        };
    }
}
