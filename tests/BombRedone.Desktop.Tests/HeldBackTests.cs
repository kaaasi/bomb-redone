using BombRedone.Core.Turn;
using BombRedone.UI.Screens;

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
        back.Start(held, ScreenInput.None);
        var typed = new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Char('s'), BiosKey.Down] };

        Assert.DoesNotContain(true, back.Held(held));
        Assert.Equal([BiosKey.Down], back.Input(typed, () => held).Keys);
        held[Scancode.Up] = false;
        back.Input(typed, () => held);
        held[Scancode.Up] = true;
        Assert.True(back.Held(held)[Scancode.Up]);
        Assert.False(back.Held(held)[KeyHelpKeyScreen.ScanS]);
        held[KeyHelpKeyScreen.ScanS] = false;
        Assert.Equal(2, back.Input(typed, () => held).Keys.Count);
        held[KeyHelpKeyScreen.ScanS] = true;
        Assert.Same(held, back.Held(held));
    }
}
