using BombRedone.Core.Turn;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Rest of #328: the translation of the window's keyboard and mouse (<see cref="DesktopInput"/>) without a window. The
/// expected values are written out as numbers (PC/AT scancodes of set 1, E0 keys + 100h; BIOS key words scancode × 100h +
/// character), not taken from the constants the translation uses.
/// </summary>
public sealed class DesktopInputTests
{
    /// <summary>Every row of the held-key table translation and the keys that have none.</summary>
    public static TheoryData<Keys, int> ScancodeRows => new()
    {
        { Keys.Escape, 0x01 },
        { Keys.D1, 0x02 }, { Keys.D2, 0x03 }, { Keys.D3, 0x04 }, { Keys.D4, 0x05 }, { Keys.D5, 0x06 },
        { Keys.D6, 0x07 }, { Keys.D7, 0x08 }, { Keys.D8, 0x09 }, { Keys.D9, 0x0A }, { Keys.D0, 0x0B },
        { Keys.Tab, 0x0F },
        { Keys.W, 0x11 },
        { Keys.I, 0x17 },
        { Keys.Enter, 0x1C },
        { Keys.LeftControl, 0x1D },
        { Keys.RightControl, 0x11D },
        { Keys.M, 0x32 },
        { Keys.Q, 0x10 },
        { Keys.Y, 0x15 },
        { Keys.N, 0x31 },
        { Keys.D, 0x20 },
        { Keys.G, 0x22 },
        { Keys.H, 0x23 },
        { Keys.LeftShift, 0x2A },
        { Keys.C, 0x2E },
        { Keys.V, 0x2F },
        { Keys.RightShift, 0x36 },
        { Keys.LeftAlt, 0x38 },
        { Keys.RightAlt, 0x138 },
        { Keys.Space, 0x39 },
        { Keys.NumPad8, 0x48 },
        { Keys.NumPad9, 0x49 },
        { Keys.NumPad4, 0x4B },
        { Keys.NumPad6, 0x4D },
        { Keys.NumPad2, 0x50 },
        { Keys.NumPad3, 0x51 },
        { Keys.NumPad0, 0x52 },
        { Keys.Decimal, 0x53 },
        { Keys.Up, 0x148 },
        { Keys.PageUp, 0x149 },
        { Keys.Left, 0x14B },
        { Keys.Right, 0x14D },
        { Keys.Down, 0x150 },
        { Keys.PageDown, 0x151 },
        { Keys.Insert, 0x152 },
        { Keys.Delete, 0x153 },
        // Keys the game does not read.
        { Keys.A, 0 }, { Keys.Z, 0 }, { Keys.F1, 0 }, { Keys.F10, 0 }, { Keys.NumPad5, 0 }, { Keys.Home, 0 },
    };

    [Theory]
    [MemberData(nameof(ScancodeRows))]
    public void Every_key_has_its_scancode(Keys key, int scancode)
    {
        Assert.Equal(scancode, DesktopInput.ToScancode(key));
        var held = DesktopInput.HeldScancodes([key]);
        Assert.Equal(0x200, held.Length);
        Assert.Equal(scancode == 0 ? 0 : 1, held.Count(h => h));
        if (scancode > 0)
            Assert.True(held[scancode]);
    }

    /// <summary>Every row of the BIOS key words and keys that have none (their characters come from the text input).</summary>
    public static TheoryData<Keys, int> BiosKeyRows => new()
    {
        { Keys.Escape, 0x011B },
        { Keys.Enter, 0x1C0D },
        { Keys.Space, 0x3920 },
        { Keys.Up, 0x4800 },
        { Keys.Down, 0x5000 },
        { Keys.Left, 0x4B00 },
        { Keys.Right, 0x4D00 },
        { Keys.Back, 0x0E08 },
        { Keys.Home, 0x4700 },
        { Keys.End, 0x4F00 },
        { Keys.Delete, 0x5300 },
        { Keys.F1, 0x3B00 },
        { Keys.F10, 0x4400 },
        { Keys.A, 0 }, { Keys.D1, 0 }, { Keys.Tab, 0 }, { Keys.F2, 0 }, { Keys.Insert, 0 }, { Keys.PageUp, 0 },
    };

    [Theory]
    [MemberData(nameof(BiosKeyRows))]
    public void Every_key_without_a_character_has_its_BIOS_key_word(Keys key, int word)
    {
        Assert.Equal(word, DesktopInput.ToBiosKey(key));
        var input = Read([key]);
        Assert.True(input.KeyPressed);
        Assert.Equal(word == 0 ? [] : new[] { (ushort)word }, input.Keys);
    }

    [Fact]
    public void Held_keys_go_into_the_table_together()
    {
        var held = DesktopInput.HeldScancodes([Keys.LeftControl, Keys.M, Keys.Up, Keys.A]);

        Assert.Equal([0x1D, 0x32, 0x148], Enumerable.Range(0, held.Length).Where(i => held[i]));
    }

    [Fact]
    public void Only_keys_new_since_the_previous_update_are_typed()
    {
        var input = Read([Keys.Up, Keys.Enter], previous: [Keys.Up]);

        Assert.True(input.KeyPressed);
        Assert.Equal([(ushort)0x1C0D], input.Keys);
        Assert.False(Read([Keys.Up], previous: [Keys.Up]).KeyPressed);
    }

    [Fact]
    public void Window_keys_and_modifiers_type_nothing()
    {
        Keys[] keys = [Keys.F11, Keys.F12, Keys.LeftShift, Keys.RightShift, Keys.LeftControl, Keys.RightControl,
            Keys.LeftAlt, Keys.RightAlt, Keys.LeftWindows, Keys.RightWindows, Keys.CapsLock, Keys.NumLock, Keys.Scroll];

        var input = Read(keys);

        Assert.False(input.KeyPressed);
        Assert.Empty(input.Keys);
        Assert.True(input.BothShiftsDown);
    }

    [Fact]
    public void A_new_key_without_a_word_still_counts_as_a_key_press()
    {
        var input = Read([Keys.A]);

        Assert.True(input.KeyPressed);
        Assert.Empty(input.Keys);
    }

    [Fact]
    public void Both_shifts_only_together()
    {
        Assert.True(Read([Keys.LeftShift, Keys.RightShift], previous: [Keys.LeftShift, Keys.RightShift]).BothShiftsDown);
        Assert.False(Read([Keys.LeftShift]).BothShiftsDown);
        Assert.False(Read([Keys.RightShift]).BothShiftsDown);
    }

    [Fact]
    public void Typed_characters_follow_the_keys_without_a_character()
    {
        var input = Read([Keys.F1, Keys.Escape], typed: [(ushort)'a', (ushort)'?']);

        Assert.True(input.KeyPressed);
        Assert.Equal([(ushort)0x3B00, (ushort)0x011B, (ushort)'a', (ushort)'?'], input.Keys);
        Assert.True(Read([], typed: [(ushort)'x']).KeyPressed);
        Assert.False(Read([]).KeyPressed);
    }

    [Theory]
    [InlineData(true, true, false, MouseButtons.Left)]
    [InlineData(true, false, true, MouseButtons.Right)]
    [InlineData(true, true, true, MouseButtons.Left | MouseButtons.Right)]
    [InlineData(false, true, true, MouseButtons.None)]
    [InlineData(true, false, false, MouseButtons.None)]
    public void Mouse_buttons_count_only_in_the_active_window(bool active, bool left, bool right, MouseButtons buttons)
    {
        var input = Read([], active: active, left: left, right: right);

        Assert.Equal(buttons, input.Mouse);
        Assert.False(input.KeyPressed);
    }

    /// <summary>Window 1000 × 800: picture 960 × 720 at (20, 40) with the 4:3 correction, 960 × 600 at (20, 100) without.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void The_mouse_is_0_to_639_and_0_to_199_at_the_edges_and_corners_of_the_picture(bool aspect)
    {
        var rect = Presentation.Fit(1000, 800, 320, 200, aspect);
        Assert.Equal((20, 960), (rect.X, rect.Width));
        Assert.Equal(aspect ? (40, 720) : (100, 600), (rect.Y, rect.Height));
        var right = rect.X + rect.Width - 1;
        var bottom = rect.Y + rect.Height - 1;

        Assert.Equal((0, 0), Mouse(rect.X, rect.Y, aspect));
        Assert.Equal((639, 0), Mouse(right, rect.Y, aspect));
        Assert.Equal((0, 199), Mouse(rect.X, bottom, aspect));
        Assert.Equal((639, 199), Mouse(right, bottom, aspect));
        // Outside the picture (the black border, outside the window) the coordinates stay at the edge.
        Assert.Equal((0, 0), Mouse(rect.X - 1, rect.Y - 1, aspect));
        Assert.Equal((0, 0), Mouse(-50, -50, aspect));
        Assert.Equal((639, 199), Mouse(right + 1, bottom + 1, aspect));
        Assert.Equal((639, 199), Mouse(5000, 5000, aspect));
        // Inside: 640 / 960 per window pixel horizontally, 200 / height vertically, rounded down.
        Assert.Equal((1, 0), Mouse(rect.X + 2, rect.Y + 2, aspect));
        Assert.Equal((320, 100), Mouse(rect.X + 480, rect.Y + rect.Height / 2, aspect));
        Assert.Equal((638, 198), Mouse(right - 1, bottom - rect.Height / 200, aspect));
    }

    /// <summary>Window 100 × 50: the picture keeps scale 1 (320 × 240 at (−110, −95)), the window shows its middle.</summary>
    [Fact]
    public void In_a_window_smaller_than_the_picture_the_picture_keeps_scale_1()
    {
        var window = (100, 50);
        var rect = Presentation.Fit(100, 50, 320, 200, aspectCorrection: true);
        Assert.Equal(new PresentationRect(-110, -95, 320, 240, 1), rect);

        Assert.Equal((220, 79), Mouse(0, 0, aspect: true, window));
        Assert.Equal((418, 120), Mouse(99, 49, aspect: true, window));
        Assert.Equal((0, 0), Mouse(rect.X, rect.Y, aspect: true, window));
        // At scale 1 one window pixel is 2 mouse steps: the last pixel of the picture is 638, beyond it the edge 639.
        Assert.Equal((638, 199), Mouse(rect.X + 319, rect.Y + 239, aspect: true, window));
        Assert.Equal((639, 199), Mouse(rect.X + 320, rect.Y + 240, aspect: true, window));
    }

    private static (int X, int Y) Mouse(int x, int y, bool aspect, (int Width, int Height)? window = null)
    {
        var (width, height) = window ?? (1000, 800);
        var input = DesktopInput.Read([], [], [], true, false, false, x, y, width, height, 320, 200, aspect);
        return (input.MouseX, input.MouseY);
    }

    private static ScreenInput Read(Keys[] pressed, Keys[]? previous = null, ushort[]? typed = null, bool active = true,
        bool left = false, bool right = false) =>
        DesktopInput.Read(pressed, previous ?? [], typed ?? [], active, left, right, 0, 0, 1000, 800, 320, 200, true);
}
