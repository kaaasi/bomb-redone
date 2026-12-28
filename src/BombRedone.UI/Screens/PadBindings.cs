using System.Numerics;
using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>What a gamepad player does in a turn with a button: the actions of <see cref="TurnKey"/> and two windows.</summary>
public enum PadAction
{
    TurretLeft = TurnKey.TurretLeft,
    TurretRight = TurnKey.TurretRight,
    PowerUp = TurnKey.PowerUp,
    PowerDown = TurnKey.PowerDown,
    FastPowerUp = TurnKey.FastPowerUp,
    FastPowerDown = TurnKey.FastPowerDown,
    NextWeapon = TurnKey.NextWeapon,
    PreviousWeapon = TurnKey.PreviousWeapon,
    Fire = TurnKey.Fire,
    Direction = TurnKey.Direction,
    GuidanceH = TurnKey.GuidanceH,
    GuidanceV = TurnKey.GuidanceV,

    /// <summary>The key overview (F1).</summary>
    KeyList,

    /// <summary>The status window (Ctrl+P), which holds the game.</summary>
    Status,
}

/// <summary>
/// The buttons of a turn as the player has set them (decision R9-D6 = C). Each of the 14 actions has one of the 14 buttons, so
/// a new button for one action gives its old one to the action that had the new one.
/// </summary>
public sealed class PadBindings
{
    /// <summary>The buttons without a change by the player.</summary>
    public static readonly PadBindings Original = new(new Dictionary<PadAction, PadButtons>
    {
        [PadAction.TurretLeft] = PadButtons.Left,
        [PadAction.TurretRight] = PadButtons.Right,
        [PadAction.PowerUp] = PadButtons.Up,
        [PadAction.PowerDown] = PadButtons.Down,
        [PadAction.FastPowerUp] = PadButtons.RightTrigger,
        [PadAction.FastPowerDown] = PadButtons.LeftTrigger,
        [PadAction.NextWeapon] = PadButtons.RightShoulder,
        [PadAction.PreviousWeapon] = PadButtons.LeftShoulder,
        [PadAction.Fire] = PadButtons.A,
        [PadAction.Direction] = PadButtons.X,
        [PadAction.GuidanceH] = PadButtons.Y,
        [PadAction.GuidanceV] = PadButtons.B,
        [PadAction.KeyList] = PadButtons.Back,
        [PadAction.Status] = PadButtons.Start,
    });

    private readonly Dictionary<PadAction, PadButtons> _buttons;

    private PadBindings(Dictionary<PadAction, PadButtons> buttons) => _buttons = buttons;

    public static IReadOnlyList<PadAction> Actions { get; } = Enum.GetValues<PadAction>();

    /// <summary>The button of <paramref name="action"/>.</summary>
    public PadButtons this[PadAction action] => _buttons[action];

    /// <summary>The actions with another button than at first, in their order.</summary>
    public IEnumerable<(PadAction Action, PadButtons Button)> Changed =>
        Actions.Where(a => this[a] != Original[a]).Select(a => (a, this[a]));

    /// <summary>The bindings with <paramref name="button"/> for <paramref name="action"/>, exchanged with its owner.</summary>
    public PadBindings With(PadAction action, PadButtons button)
    {
        if (!IsOne(button))
            throw new ArgumentOutOfRangeException(nameof(button));
        var owner = _buttons.Single(b => b.Value == button).Key;
        return new PadBindings(new Dictionary<PadAction, PadButtons>(_buttons)
        {
            [owner] = this[action],
            [action] = button,
        });
    }

    /// <summary>The bindings of a file or a recording.</summary>
    /// <exception cref="FormatException">An unknown action or button, or not one button for each action.</exception>
    public static PadBindings Of(IEnumerable<(PadAction Action, PadButtons Button)> changed)
    {
        ArgumentNullException.ThrowIfNull(changed);
        var buttons = new Dictionary<PadAction, PadButtons>(Original._buttons);
        foreach (var (action, button) in changed)
        {
            if (!Enum.IsDefined(action) || !IsOne(button))
                throw new FormatException("a button that cannot be used");
            buttons[action] = button;
        }

        return buttons.Values.Distinct().Count() == buttons.Count
            ? new PadBindings(buttons)
            : throw new FormatException("a button for two actions");
    }

    /// <summary>The held-key table DS:452A a turn reads while <paramref name="buttons"/> are down.</summary>
    public bool[] Held(PadButtons buttons)
    {
        var held = new bool[Scancode.Count];
        foreach (var key in TurnKeys.All)
        {
            if ((buttons & this[(PadAction)key]) == 0)
                continue;
            foreach (var code in TurnKeys.Scancodes(key))
                held[code] = true;
        }

        return held;
    }

    /// <summary>Name of the button for <paramref name="action"/>, at most five characters.</summary>
    public string Name(PadAction action) => Name(this[action]);

    public static string Name(PadButtons button) => button switch
    {
        PadButtons.LeftShoulder => "LB",
        PadButtons.RightShoulder => "RB",
        PadButtons.LeftTrigger => "LT",
        PadButtons.RightTrigger => "RT",
        _ => button.ToString(),
    };

    public static string Label(PadAction action) => action switch
    {
        PadAction.KeyList => "Control List",
        PadAction.Status => "Game Status/Pause",
        _ => TurnKeys.Label((TurnKey)action),
    };

    private static bool IsOne(PadButtons button) =>
        (button & ~PadButtons.All) == 0 && BitOperations.PopCount((uint)button) == 1;
}
