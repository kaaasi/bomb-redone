using BombRedone.UI.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>The gamepads as the game reads them (<see cref="GamepadInput"/>), with values instead of a device.</summary>
public sealed class GamepadInputTests
{
    private readonly GamepadInput _input = new();

    /// <summary>One gamepad, connected and with everything up, then these readings; the last answer.</summary>
    private PadButtons Down(params PadReading[] readings)
    {
        _input.Read([new PadReading()], active: true);
        PadInput? last = null;
        foreach (var reading in readings)
            last = _input.Read([reading], active: true);
        return last!.Value.Buttons;
    }

    [Theory]
    [InlineData(Buttons.DPadUp, PadButtons.Up)]
    [InlineData(Buttons.DPadDown, PadButtons.Down)]
    [InlineData(Buttons.DPadLeft, PadButtons.Left)]
    [InlineData(Buttons.DPadRight, PadButtons.Right)]
    [InlineData(Buttons.A, PadButtons.A)]
    [InlineData(Buttons.B, PadButtons.B)]
    [InlineData(Buttons.X, PadButtons.X)]
    [InlineData(Buttons.Y, PadButtons.Y)]
    [InlineData(Buttons.LeftShoulder, PadButtons.LeftShoulder)]
    [InlineData(Buttons.RightShoulder, PadButtons.RightShoulder)]
    [InlineData(Buttons.Back, PadButtons.Back)]
    [InlineData(Buttons.Start, PadButtons.Start)]
    [InlineData(Buttons.BigButton, PadButtons.None)]
    [InlineData(Buttons.LeftStick, PadButtons.None)]
    public void Each_button_of_MonoGame_is_one_of_the_game(Buttons button, PadButtons expected)
    {
        var reading = GamepadInput.Reading(new GamePadState(Vector2.Zero, Vector2.Zero, 0, 0, button));
        Assert.Equal(expected, reading.Buttons);
        Assert.Equal(expected, Down(reading));
    }

    [Fact]
    public void Stick_and_triggers_come_from_the_state()
    {
        var reading = GamepadInput.Reading(new GamePadState(new Vector2(-0.75f, 0.25f), Vector2.One, 0.5f, 1, (Buttons)0));
        Assert.Equal(new PadReading(PadButtons.None, -0.75f, 0.25f, 0.5f, 1), reading);
        Assert.Equal(PadButtons.Left | PadButtons.LeftTrigger | PadButtons.RightTrigger, Down(reading));
    }

    [Theory]
    [InlineData(1, 0, 0, 0, PadButtons.Right)]
    [InlineData(-1, 0, 0, 0, PadButtons.Left)]
    [InlineData(0, 1, 0, 0, PadButtons.Up)]
    [InlineData(0, -1, 0, 0, PadButtons.Down)]
    [InlineData(0, 0, 1, 0, PadButtons.LeftTrigger)]
    [InlineData(0, 0, 0, 1, PadButtons.RightTrigger)]
    public void A_value_presses_later_than_it_lets_go(float x, float y, float left, float right, PadButtons button)
    {
        PadReading At(float part) => new(PadButtons.None, x * part, y * part, left * part, right * part);
        Assert.Equal(PadButtons.None, Down(At(0.49f)));
        Assert.Equal(button, Down(At(0.5f)));
        Assert.Equal(button, Down(At(0.5f), At(0.36f)));
        Assert.Equal(PadButtons.None, Down(At(0.5f), At(0.34f)));
        Assert.Equal(PadButtons.None, Down(At(0.5f), At(0.34f), At(0.49f)));
    }

    [Fact]
    public void All_gamepads_count_alike_and_none_gives_null()
    {
        Assert.Null(_input.Read([], active: true));
        Assert.Null(_input.Read([null, null], active: true));
        _input.Read([null, new PadReading(), new PadReading()], active: true);
        Assert.Equal(PadButtons.A | PadButtons.Up,
            _input.Read([null, new PadReading(PadButtons.A), new PadReading(PadButtons.A, Y: 1)], active: true)!.Value.Buttons);
        Assert.Equal(PadButtons.A, _input.Read([null, new PadReading(PadButtons.A), null], active: true)!.Value.Buttons);
    }

    [Fact]
    public void Without_the_focus_nothing_counts_and_what_is_held_then_neither()
    {
        var a = new PadReading(PadButtons.A);
        Assert.Equal(PadButtons.A, Down(a));
        // Connected all the same: the keyboard does not take over.
        Assert.Equal(PadButtons.None, _input.Read([a], active: false)!.Value.Buttons);
        Assert.Equal(PadButtons.None, _input.Read([a], active: true)!.Value.Buttons);
        Assert.Equal(PadButtons.Up, _input.Read([new PadReading(PadButtons.A | PadButtons.Up)], active: true)!.Value.Buttons);
        Assert.Equal(PadButtons.A, Down(a));
    }

    [Fact]
    public void Pulled_out_everything_is_up_and_plugged_in_a_held_button_waits()
    {
        var a = new PadReading(PadButtons.A, X: 1);
        Assert.Equal(PadButtons.A | PadButtons.Right, Down(a));
        Assert.Null(_input.Read([null], active: true));
        Assert.Equal(PadButtons.None, _input.Read([a], active: true)!.Value.Buttons);
        Assert.Equal(PadButtons.A | PadButtons.Right, Down(a));
    }
}
