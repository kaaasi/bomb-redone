using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>One connected gamepad as MonoGame reports it.</summary>
/// <param name="Buttons">Buttons down, the D-pad included.</param>
/// <param name="X">Left stick, −1 (left) to 1 (right).</param>
/// <param name="Y">Left stick, −1 (down) to 1 (up).</param>
/// <param name="LeftTrigger">0 to 1.</param>
/// <param name="RightTrigger">0 to 1.</param>
internal readonly record struct PadReading(PadButtons Buttons, float X = 0, float Y = 0, float LeftTrigger = 0,
    float RightTrigger = 0);

/// <summary>
/// Makes one <see cref="PadInput"/> of all connected gamepads (E4). Works on values, so it runs without a device; only
/// <see cref="Poll"/> asks MonoGame.
/// </summary>
internal sealed class GamepadInput
{
    /// <summary>Stick and triggers count as pressed from here on …</summary>
    public const float PressAt = 0.5f;

    /// <summary>… and as let go from here on, so that a value that trembles does not press again and again.</summary>
    public const float ReleaseAt = 0.35f;

    private static readonly (Buttons Button, PadButtons Pad)[] Buttons =
    [
        (Microsoft.Xna.Framework.Input.Buttons.DPadUp, PadButtons.Up),
        (Microsoft.Xna.Framework.Input.Buttons.DPadDown, PadButtons.Down),
        (Microsoft.Xna.Framework.Input.Buttons.DPadLeft, PadButtons.Left),
        (Microsoft.Xna.Framework.Input.Buttons.DPadRight, PadButtons.Right),
        (Microsoft.Xna.Framework.Input.Buttons.A, PadButtons.A), (Microsoft.Xna.Framework.Input.Buttons.B, PadButtons.B),
        (Microsoft.Xna.Framework.Input.Buttons.X, PadButtons.X), (Microsoft.Xna.Framework.Input.Buttons.Y, PadButtons.Y),
        (Microsoft.Xna.Framework.Input.Buttons.LeftShoulder, PadButtons.LeftShoulder),
        (Microsoft.Xna.Framework.Input.Buttons.RightShoulder, PadButtons.RightShoulder),
        (Microsoft.Xna.Framework.Input.Buttons.Back, PadButtons.Back),
        (Microsoft.Xna.Framework.Input.Buttons.Start, PadButtons.Start),
    ];

    /// <summary>What stick and triggers held at the last reading, and the buttons that count only after they were up.</summary>
    private sealed class Pad
    {
        public PadButtons Analog, Ignored = PadButtons.All;
    }

    private readonly Dictionary<int, Pad> _pads = [];

    /// <summary>The gamepads now; null in the place of one that is not connected.</summary>
    public static IReadOnlyList<PadReading?> Poll()
    {
        var pads = new PadReading?[GamePad.MaximumGamePadCount];
        for (var i = 0; i < pads.Length; i++)
        {
            // The dead zone is ours (PressAt, ReleaseAt).
            var state = GamePad.GetState(i, GamePadDeadZone.None);
            if (state.IsConnected)
                pads[i] = Reading(state);
        }

        return pads;
    }

    internal static PadReading Reading(GamePadState state)
    {
        var buttons = PadButtons.None;
        foreach (var (button, pad) in Buttons)
        {
            if (state.IsButtonDown(button))
                buttons |= pad;
        }

        return new PadReading(buttons, state.ThumbSticks.Left.X, state.ThumbSticks.Left.Y, state.Triggers.Left, state.Triggers.Right);
    }

    /// <summary>
    /// The input of one update; null without a connected gamepad. A gamepad pulled out holds nothing any more. What is down
    /// when it is plugged in or when the window gets the focus counts only after it was up.
    /// </summary>
    /// <param name="pads">See <see cref="Poll"/>.</param>
    /// <param name="active">The window has the focus; without it no button counts.</param>
    public PadInput? Read(IReadOnlyList<PadReading?> pads, bool active)
    {
        ArgumentNullException.ThrowIfNull(pads);
        var all = PadButtons.None;
        var connected = false;
        for (var i = 0; i < pads.Count; i++)
        {
            if (pads[i] is not { } reading)
            {
                _pads.Remove(i);
                continue;
            }

            connected = true;
            if (!_pads.TryGetValue(i, out var pad))
                _pads[i] = pad = new Pad();
            pad.Analog = Analog(reading, pad.Analog);
            var down = reading.Buttons | pad.Analog;
            pad.Ignored = active ? pad.Ignored & down : PadButtons.All;
            all |= down & ~pad.Ignored;
        }

        return connected ? new PadInput(all) : null;
    }

    private static PadButtons Analog(PadReading reading, PadButtons before)
    {
        PadButtons Of(float value, PadButtons button) =>
            value >= ((before & button) != 0 ? ReleaseAt : PressAt) ? button : PadButtons.None;
        return Of(-reading.X, PadButtons.Left) | Of(reading.X, PadButtons.Right)
            | Of(reading.Y, PadButtons.Up) | Of(-reading.Y, PadButtons.Down)
            | Of(reading.LeftTrigger, PadButtons.LeftTrigger) | Of(reading.RightTrigger, PadButtons.RightTrigger);
    }
}
