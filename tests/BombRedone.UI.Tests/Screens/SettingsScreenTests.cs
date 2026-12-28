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

        public bool RememberOptions { get; set; }

        public int Restored { get; private set; }

        public Dictionary<TurnKey, string> Changed { get; } = [];

        public IReadOnlyDictionary<TurnKey, string> ChangedKeys => Changed;

        /// <summary>What the next question for the key says.</summary>
        public string? Answer { get; set; }

        /// <summary>Choices started and asked for.</summary>
        public List<string> Log { get; } = [];

        public void RestoreKeys() => Changed.Clear();

        public void StartChoice() => Log.Add("start");

        public bool Gamepad { get; set; }

        public PadBindings PadButtons { get; set; } = PadBindings.Original;

        public void RestorePadButtons() => PadButtons = PadBindings.Original;

        public string? ChoosePadButton(PadAction action)
        {
            Log.Add(action.ToString());
            if (Answer is not null)
                PadButtons = PadButtons.With(action, UI.Screens.PadButtons.LeftTrigger);
            return Answer;
        }

        public string? ChooseKey(TurnKey action)
        {
            Log.Add(action.ToString());
            if (Answer == "")
                Changed[action] = "K";
            return Answer;
        }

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
        var rows = screen.Rows.ToList();
        var row = rows.FindIndex(r => r.Label == label);
        if (row < 0)
            row = rows.FindIndex(r => r.Label.StartsWith(label, StringComparison.Ordinal));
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

    [Fact]
    public void The_gamepad_is_switched_and_its_buttons_are_chosen_on_a_page_of_their_own()
    {
        var screen = Open();
        Choose(screen, "Gamepad");
        Press(screen, BiosKey.Enter);
        Assert.True(_control.Gamepad);
        Assert.Equal("YES", Value(screen, "Gamepad"));
        Choose(screen, "Gamepad Buttons");
        Press(screen, BiosKey.Enter);
        Assert.Equal("Gamepad in a Turn", screen.Title);
        Assert.Equal(["Left", "Right", "Up", "Down", "RT", "LT", "RB", "LB", "A", "X", "Y", "B", "Back", "Start", "", ""],
            screen.Rows.Select(r => r.Value));

        Choose(screen, "Fire");
        Press(screen, BiosKey.Enter);
        Assert.Contains("Press the button", screen.BottomLine);
        _control.Answer = "Exchanged: Fast Decrease Power";
        Press(screen, BiosKey.Down);
        Assert.Equal(("LT", "A"), (Value(screen, "Fire"), Value(screen, "Fast Decrease")));
        Assert.Equal((_control.Answer, RowOf(screen, "Fire")), (screen.BottomLine, screen.Selection));
        Assert.Equal(["start", "Fire"], _control.Log);

        // The rows are nearer to each other than on the other pages.
        Click(screen, MouseButtons.Left, 100, SettingsScreen.FirstRowTop + 14 * SettingsScreen.PadRowPitch + 4);
        Assert.Equal("A", Value(screen, "Fire"));
        Press(screen, BiosKey.Escape);
        Assert.Equal(("Settings", RowOf(screen, "Gamepad Buttons")), (screen.Title, screen.Selection));
    }

    [Fact]
    public void The_page_of_the_gamepad_fits_into_the_panel()
    {
        var screen = Open();
        Choose(screen, "Gamepad Buttons");
        Press(screen, BiosKey.Enter);
        const int columns = (SettingsScreen.PanelRight - SettingsScreen.PanelLeft - 15) / 8;
        Assert.All(screen.Rows, r => Assert.True(r.Label.Length + 6 <= columns, r.Label));
        Assert.True(SettingsScreen.FirstRowTop + screen.Rows.Count * SettingsScreen.PadRowPitch <= 178);
        Assert.True(screen.BottomLine.Length <= columns);
        Assert.All(PadBindings.Actions, a => Assert.True(("Exchanged: " + PadBindings.Label(a)).Length <= columns));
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
    public void The_switches_switch_with_each_key(ushort key)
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
        Choose(screen, "Remember Game Options");
        Press(screen, key);
        Assert.True(_control.RememberOptions);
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

    private SettingsScreen OpenKeys()
    {
        var screen = Open();
        Choose(screen, "Keys");
        Press(screen, BiosKey.Enter);
        Assert.Equal("Keys in a Turn", screen.Title);
        return screen;
    }

    [Fact]
    public void The_keys_page_lists_every_key_and_goes_back_to_its_row()
    {
        var screen = OpenKeys();
        Assert.Equal(["Left", "Right", "Up", "Down", "PgUp", "PgDn", "Tab", "Shift-Tab", "Space/Enter", "I", "H", "V", "", ""],
            screen.Rows.Select(r => r.Value));
        _control.Changed[TurnKey.NextWeapon] = "B";
        _control.Changed[TurnKey.Fire] = "F";
        Assert.Equal(("B", "Shift-B", "F/Enter"), (Value(screen, "Next"), Value(screen, "Previous"), Value(screen, "Fire")));
        Choose(screen, "Original Keys");
        Press(screen, BiosKey.Enter);
        Assert.Equal("Tab", Value(screen, "Next"));
        Assert.Same(screen, Press(screen, BiosKey.Escape));
        Assert.Equal(("Settings", RowOf(screen, "Keys")), (screen.Title, screen.Selection));
        Press(screen, BiosKey.Enter);
        Choose(screen, "Back");
        Press(screen, BiosKey.Enter);
        Assert.Equal("Settings", screen.Title);
    }

    [Fact]
    public void A_new_key_moves_nothing_on_the_screen()
    {
        var screen = OpenKeys();
        Choose(screen, "Increase Power");
        Press(screen, BiosKey.Left, BiosKey.Right);
        Assert.Empty(_control.Log);
        Press(screen, BiosKey.Enter, BiosKey.Down);
        Assert.Equal(["start"], _control.Log);
        Assert.Contains("Press the new key", screen.BottomLine);
        Press(screen);
        _control.Answer = "";
        // The new key may be one that the screen uses itself.
        Press(screen, BiosKey.Down, BiosKey.Escape);

        Assert.Equal("K", Value(screen, "Increase Power"));
        Assert.Equal((RowOf(screen, "Increase Power"), "Keys in a Turn"), (screen.Selection, screen.Title));
        Assert.Equal(["start", "PowerUp", "PowerUp"], _control.Log);
        Press(screen, BiosKey.Down);
        Assert.Equal(3, _control.Log.Count);
        Assert.Equal(RowOf(screen, "Decrease Power"), screen.Selection);
    }

    [Fact]
    public void A_refused_key_says_why_until_the_next_input()
    {
        var screen = OpenKeys();
        Press(screen, BiosKey.Enter);
        _control.Answer = "This key cannot be used.";
        Press(screen, BiosKey.Down);
        Assert.Equal(_control.Answer, screen.BottomLine);
        Press(screen);
        Assert.Equal(_control.Answer, screen.BottomLine);
        Press(screen, BiosKey.Down);
        Assert.Contains("Esc: back", screen.BottomLine);
    }

    [Fact]
    public void A_click_starts_the_choice_and_the_next_one_gives_up()
    {
        var screen = OpenKeys();
        Click(screen, MouseButtons.Left, 100, YOf(screen, "Fire"));
        Assert.Contains("Press the new key", screen.BottomLine);
        Click(screen, MouseButtons.Left, 100, YOf(screen, "Back"));
        Assert.Contains("Esc: back", screen.BottomLine);
        Assert.Equal("Keys in a Turn", screen.Title);
    }

    /// <summary>All texts lie inside the panel: 8 pixels a character, label left and value right.</summary>
    [Fact]
    public void Texts_fit_into_the_panel()
    {
        foreach (var key in TurnKeys.All)
            _control.Changed[key] = "Space";
        _control.Changed.Remove(TurnKey.PreviousWeapon);
        foreach (var screen in new[] { Open(), OpenKeys() })
        {
            const int columns = (SettingsScreen.PanelRight - SettingsScreen.PanelLeft - 15) / 8;
            Assert.All(screen.Rows, r => Assert.True(r.Label.Length + 1 + r.Value.Length <= columns, r.Label));
            Assert.True(SettingsScreen.FirstRowTop + screen.Rows.Count * SettingsScreen.RowPitch <= 178);
            Assert.True(screen.BottomLine.Length <= columns);
        }

        Assert.All(TurnKeys.All, k => Assert.True(("Used already: " + TurnKeys.Label(k)).Length <= 33));
    }
}
