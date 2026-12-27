namespace BombRedone.UI.Screens;

/// <summary>
/// The buttons of a gamepad the game uses, the sticks and triggers already made into buttons by the window layer: the left
/// stick counts as the D-pad. Only in the remake (E4, decisions R9-D5 and R9-D6).
/// </summary>
[Flags]
public enum PadButtons
{
    None = 0,
    Up = 1 << 0,
    Down = 1 << 1,
    Left = 1 << 2,
    Right = 1 << 3,
    A = 1 << 4,
    B = 1 << 5,
    X = 1 << 6,
    Y = 1 << 7,
    LeftShoulder = 1 << 8,
    RightShoulder = 1 << 9,
    LeftTrigger = 1 << 10,
    RightTrigger = 1 << 11,
    Back = 1 << 12,
    Start = 1 << 13,

    Directions = Up | Down | Left | Right,
    All = (1 << 14) - 1,
}

/// <summary>The gamepad in one update: all connected ones together.</summary>
/// <param name="Buttons">Buttons down at the moment of the update; those held back from the screens are missing.</param>
public readonly record struct PadInput(PadButtons Buttons)
{
    /// <summary>The buttons among them that went down in this update; set by <see cref="KeyHelpKeyScreen"/>.</summary>
    public PadButtons Pressed { get; init; }
}
