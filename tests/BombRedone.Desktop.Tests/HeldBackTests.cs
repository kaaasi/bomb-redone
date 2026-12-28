using BombRedone.Core.Turn;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>Keys held while the settings close (<see cref="HeldBack"/>), without original files.</summary>
public sealed class HeldBackTests
{
    [Fact]
    public void Held_keys_and_their_repetition_count_again_once_they_are_up()
    {
        var held = new bool[Scancode.Count];
        held[KeyHelpKeyScreen.ScanS] = held[Scancode.Up] = true;
        var back = new HeldBack();
        Assert.Same(held, back.Held(held));
        back.Start(held, [], ScreenInput.None);
        var typed = new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Char('s'), BiosKey.Down] };

        Assert.DoesNotContain(true, back.Held(held));
        Assert.Equal([BiosKey.Down], back.Input(typed, () => held, () => []).Keys);
        held[Scancode.Up] = false;
        back.Input(typed, () => held, () => []);
        held[Scancode.Up] = true;
        Assert.True(back.Held(held)[Scancode.Up]);
        Assert.False(back.Held(held)[KeyHelpKeyScreen.ScanS]);
        held[KeyHelpKeyScreen.ScanS] = false;
        // The character may have come before the key went up.
        Assert.Equal([BiosKey.Down], back.Input(typed, () => held, () => []).Keys);
        Assert.Equal(2, back.Input(typed, () => held, () => []).Keys.Count);
        held[KeyHelpKeyScreen.ScanS] = true;
        Assert.Same(held, back.Held(held));
    }

    [Fact]
    public void A_button_of_the_gamepad_counts_again_once_it_is_up()
    {
        var back = new HeldBack();
        back.Start(new bool[Scancode.Count], [], new ScreenInput { Pad = new PadInput(PadButtons.A | PadButtons.Up) });
        PadButtons? Down(PadButtons? buttons) => back.Input(new ScreenInput { Pad = buttons is { } b ? new PadInput(b) : null },
            () => new bool[Scancode.Count], () => []).Pad?.Buttons;

        Assert.Equal(PadButtons.B, Down(PadButtons.A | PadButtons.Up | PadButtons.B));
        Assert.Equal(PadButtons.None, Down(PadButtons.A));
        Assert.Equal(PadButtons.Up, Down(PadButtons.A | PadButtons.Up));
        Assert.Null(Down(null));
        Assert.Equal(PadButtons.A, Down(PadButtons.A));
    }

    /// <summary>A key without a scancode in the held-key table repeats its character like the others.</summary>
    [Fact]
    public void Keys_the_table_does_not_know_are_held_back_too()
    {
        var held = new bool[Scancode.Count];
        List<Keys> pressed = [Keys.L];
        var back = new HeldBack();
        back.Start(held, pressed, ScreenInput.None);
        var typed = new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Char('l'), BiosKey.Down] };

        // A key pressed later does not take its place.
        pressed.Add(Keys.K);
        Assert.Equal([BiosKey.Down], back.Input(typed, () => held, () => pressed).Keys);
        pressed.Remove(Keys.L);
        Assert.Equal([BiosKey.Down], back.Input(typed, () => held, () => pressed).Keys);
        Assert.Equal(2, back.Input(typed, () => held, () => pressed).Keys.Count);
        pressed.Add(Keys.L);
        Assert.Equal(2, back.Input(typed, () => held, () => pressed).Keys.Count);
    }
}
