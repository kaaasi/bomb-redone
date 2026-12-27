using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>The settings of the remake (E3): rows, keys, mouse and layout.</summary>
public sealed class SettingsScreenTests
{
    private sealed class Control : ISettingsControl
    {
        public int Volume { get; set; } = 100;

        public bool FullScreen { get; set; }

        public bool AspectCorrection { get; set; } = true;

        public int Restored { get; private set; }

        public void RestoreDefaults() => Restored++;
    }

    private readonly Control _control = new();

    private SettingsScreen Open()
    {
        var background = new Surface();
        Array.Fill(background.Pixels, (byte)33);
        background.Palette[33] = 0xFF123456;
        var screen = new SettingsScreen(BitmapFontSubstitute.Create(), background, _control);
        screen.Update(TimeSpan.Zero, ScreenInput.None);
        return screen;
    }

    private static IScreen? Press(SettingsScreen screen, params ushort[] keys) =>
        screen.Update(TimeSpan.Zero, new ScreenInput(KeyPressed: true) { Keys = keys });

    private static int RowOf(SettingsScreen screen, string label)
    {
        var row = screen.Rows.ToList().FindIndex(r => r.Label.StartsWith(label, StringComparison.Ordinal));
        Assert.True(row >= 0, label);
        return row;
    }

    private static void Choose(SettingsScreen screen, string label)
    {
        for (var i = 0; i < 20; i++)
            Press(screen, BiosKey.Up);
        for (var i = RowOf(screen, label); i > 0; i--)
            Press(screen, BiosKey.Down);
        Assert.Equal(RowOf(screen, label), screen.Selection);
    }

    private static string Value(SettingsScreen screen, string label) => screen.Rows[RowOf(screen, label)].Value;

    private static IScreen? Click(SettingsScreen screen, MouseButtons button, int x, int y)
    {
        screen.Update(TimeSpan.Zero, new ScreenInput(Mouse: button) { MouseX = 2 * x, MouseY = y });
        return screen.Update(TimeSpan.Zero, new ScreenInput { MouseX = 2 * x, MouseY = y });
    }

    private static int YOf(SettingsScreen screen, string label) =>
        SettingsScreen.FirstRowTop + RowOf(screen, label) * SettingsScreen.RowPitch + 4;

    [Fact]
    public void The_volume_goes_in_steps_of_ten_from_0_to_100()
    {
        var screen = Open();
        Assert.Equal("100 %", Value(screen, "Volume"));
        Press(screen, BiosKey.Right);
        Assert.Equal(100, _control.Volume);
        for (var i = 0; i < 12; i++)
            Press(screen, BiosKey.Left);
        Assert.Equal((0, "0 %"), (_control.Volume, Value(screen, "Volume")));
        Press(screen, BiosKey.Space);
        Assert.Equal(10, _control.Volume);
        _control.Volume = 100;
        Press(screen, BiosKey.Enter);
        Assert.Equal(0, _control.Volume);
    }

    [Theory]
    [InlineData(BiosKey.Left)]
    [InlineData(BiosKey.Right)]
    [InlineData(BiosKey.Enter)]
    [InlineData(BiosKey.Space)]
    public void Full_screen_and_the_4_3_picture_switch_with_each_key(ushort key)
    {
        var screen = Open();
        Choose(screen, "Full Screen");
        Press(screen, key);
        Assert.True(_control.FullScreen);
        Assert.Equal("YES", Value(screen, "Full Screen"));
        Press(screen, key);
        Assert.False(_control.FullScreen);
        Choose(screen, "4:3 Picture");
        Press(screen, key);
        Assert.False(_control.AspectCorrection);
        Assert.Equal("NO", Value(screen, "4:3 Picture"));
    }

    /// <summary>F11 and F12 act on the window directly; the rows show it.</summary>
    [Fact]
    public void The_rows_show_what_changed_outside()
    {
        var screen = Open();
        _control.FullScreen = true;
        Assert.Equal("YES", Value(screen, "Full Screen"));
    }

    [Fact]
    public void Restore_and_leave_with_keys()
    {
        var screen = Open();
        Choose(screen, "Restore Defaults");
        Press(screen, BiosKey.Left, BiosKey.Right);
        Assert.Equal(0, _control.Restored);
        Assert.Same(screen, Press(screen, BiosKey.Enter));
        Assert.Equal(1, _control.Restored);
        Choose(screen, "Done");
        Assert.Null(Press(screen, BiosKey.Enter));
        Assert.Null(Press(Open(), BiosKey.Escape));
    }

    [Fact]
    public void The_selection_stays_on_the_rows()
    {
        var screen = Open();
        Press(screen, BiosKey.Up);
        Assert.Equal(0, screen.Selection);
        for (var i = 0; i < 30; i++)
            Press(screen, BiosKey.Down);
        Assert.Equal(screen.Rows.Count - 1, screen.Selection);
    }

    [Fact]
    public void The_mouse_changes_the_row_under_it_once_per_click()
    {
        var screen = Open();
        for (var i = 0; i < 3; i++)
            screen.Update(TimeSpan.Zero, new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 200, MouseY = YOf(screen, "Volume") });
        Assert.Equal(90, _control.Volume);
        Click(screen, MouseButtons.None, 100, 100);
        Click(screen, MouseButtons.Right, 100, YOf(screen, "Volume"));
        Assert.Equal(100, _control.Volume);
        Click(screen, MouseButtons.Left, 100, YOf(screen, "Full Screen"));
        Assert.True(_control.FullScreen);
        Assert.Same(screen, Click(screen, MouseButtons.Left, 10, YOf(screen, "Done")));
        Assert.Same(screen, Click(screen, MouseButtons.Left, 100, 5));
        Assert.Same(screen, Click(screen, MouseButtons.Left, 100, 190));
        Assert.Null(screen.Update(TimeSpan.Zero, new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 200, MouseY = YOf(screen, "Done") }));
    }

    /// <summary>The button that opened the settings may still be down.</summary>
    [Fact]
    public void A_mouse_button_held_from_before_does_not_count()
    {
        var screen = new SettingsScreen(BitmapFontSubstitute.Create(), new Surface(), _control);
        for (var i = 0; i < 3; i++)
            screen.Update(TimeSpan.Zero, new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 200, MouseY = YOf(screen, "Volume") });
        Assert.Equal(100, _control.Volume);
    }

    [Fact]
    public void The_menu_shows_around_the_panel_and_drawing_changes_nothing()
    {
        var screen = Open();
        var first = new Surface();
        var second = new Surface();
        screen.Draw(first);
        screen.Draw(second);
        Assert.Equal(first.Pixels, second.Pixels);
        Assert.Equal(0xFF123456, first.Palette[33]);
        Assert.Equal(33, first[SettingsScreen.PanelLeft - 3, 100]);
        Assert.Equal(33, first[SettingsScreen.PanelRight + 3, 100]);
        Assert.Equal(MenuGraphics.FrameFace, first[SettingsScreen.PanelLeft, SettingsScreen.PanelTop]);
    }
}
