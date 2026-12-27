using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Key overview "Control List" (U431:1A63) with the substitute font: frame, sections, closing (docs/analyse/tastenhilfe.md §3).</summary>
public class KeyHelpScreenTests
{
    private readonly bool[] _held = new bool[Scancode.Count];
    private int _closed;

    private KeyHelpScreen Create(PlayerControl control, Surface? under = null) =>
        new(BitmapFontSubstitute.Create(), under ?? KeyHelpScreenOriginalTests.StartScreen(), control, () => _held, () =>
        {
            _closed++;
            return null;
        });

    private static int Count(Surface s, byte color, int x1, int y1, int x2, int y2)
    {
        var n = 0;
        for (var y = y1; y <= y2; y++)
            for (var x = x1; x <= x2; x++)
                if (s[x, y] == color)
                    n++;
        return n;
    }

    [Fact]
    public void Frame_covers_all_but_row_0_and_column_0()
    {
        var under = KeyHelpScreenOriginalTests.StartScreen();
        var help = Create(PlayerControl.Keyboard, under);
        for (var x = 0; x < 320; x++)
            Assert.Equal(under[x, 0], help.Screen[x, 0]);
        for (var y = 0; y < 200; y++)
            Assert.Equal(under[0, y], help.Screen[0, y]);
        Assert.Equal(KeyHelpScreen.FrameColor, help.Screen[1, 1]);
        Assert.Equal(KeyHelpScreen.FrameColor, help.Screen[319, 199]);
        Assert.Equal(0, help.Screen[2, 2]);
        Assert.Equal(KeyHelpScreen.FrameColor, help.Screen[3, 100]);
        Assert.Equal(KeyHelpScreen.FrameColor, help.Screen[317, 100]);
        Assert.Equal(0, help.Screen[318, 198]);
    }

    [Fact]
    public void Keyboard_and_computer_indent_by_43_mouse_by_19()
    {
        var keyboard = Create(PlayerControl.Keyboard).Screen;
        var mouse = Create(PlayerControl.Mouse).Screen;
        // "Fire:" (colour 2) on the row y = 31 (cells 27..34)
        Assert.Equal(0, Count(keyboard, KeyHelpScreen.LabelColor, 4, 27, 42, 34));
        Assert.True(Count(keyboard, KeyHelpScreen.LabelColor, 43, 27, 82, 34) > 10);
        Assert.True(Count(mouse, KeyHelpScreen.LabelColor, 19, 27, 58, 34) > 10);
        Assert.True(Count(keyboard, KeyHelpScreen.KeyColor, 83, 27, 160, 34) > 10);
    }

    [Fact]
    public void Computer_shows_one_line_and_other_controls_only_the_any_time_keys()
    {
        var computer = Create(PlayerControl.Computer).Screen;
        Assert.True(Count(computer, KeyHelpScreen.HeadingColor, 11, 17, 90, 24) > 10);   // "Computer:"
        Assert.True(Count(computer, KeyHelpScreen.LabelColor, 43, 27, 200, 34) > 10);    // "You Have No Control"
        Assert.Equal(0, Count(computer, KeyHelpScreen.LabelColor, 4, 37, 316, 126));
        var none = Create(PlayerControl.None).Screen;
        Assert.Equal(0, Count(none, KeyHelpScreen.HeadingColor, 4, 17, 316, 126));
        Assert.True(Count(none, KeyHelpScreen.HeadingColor, 11, 127, 90, 134) > 10);     // "Any Time:"
    }

    [Fact]
    public void Line_at_y_201_is_not_drawn()
    {
        // "Mass Kill: Ctrl-M" lies at y = 201: the cell would start at row 197 and is clipped as a whole.
        var screen = Create(PlayerControl.Keyboard).Screen;
        Assert.Equal(0, Count(screen, KeyHelpScreen.LabelColor, 4, 196, 316, 199));
        Assert.Equal(0, Count(screen, KeyHelpScreen.KeyColor, 4, 196, 316, 199));
    }

    [Theory]
    [InlineData(Scancode.Esc, MouseButtons.None)]
    [InlineData(Scancode.Enter, MouseButtons.None)]
    [InlineData(Scancode.Space, MouseButtons.None)]
    [InlineData(0, MouseButtons.Left)]
    [InlineData(0, MouseButtons.Right)]
    public void Closes_after_press_and_release(int key, MouseButtons buttons)
    {
        var help = Create(PlayerControl.Keyboard);
        _held[Scancode.N] = true;                     // other keys do nothing
        Assert.Same(help, help.Update(TimeSpan.FromMilliseconds(20), ScreenInput.None));
        if (key != 0)
            _held[key] = true;
        Assert.Same(help, help.Update(TimeSpan.FromMilliseconds(20), new ScreenInput(Mouse: buttons)));
        Assert.Same(help, help.Update(TimeSpan.FromMilliseconds(20), new ScreenInput(Mouse: buttons)));
        Assert.Equal(0, _closed);
        Array.Clear(_held);
        Assert.Null(help.Update(TimeSpan.FromMilliseconds(20), ScreenInput.None));
        Assert.Equal(1, _closed);
    }

    [Fact]
    public void Draw_keeps_the_palette_of_the_screen_below()
    {
        var under = KeyHelpScreenOriginalTests.StartScreen();
        under.Palette[13] = 0xFF123456;
        var help = Create(PlayerControl.Mouse, under);
        var target = new Surface();
        help.Draw(target);
        Assert.Equal(0xFF123456, target.Palette[13]);
        Assert.Equal(help.Screen.Pixels, target.Pixels);
    }

    private static readonly string[] OriginalLines =
    [
        "Fire:Space Bar", "Increase Power:Cursor Up", "Decrease Power:Cursor Down", "Fast Increase Power:Page Up",
        "Fast Decrease Power:Page Down", "Turret Left:Cursor Left", "Turret Right:Cursor Right", "Change Weapon:Tab/Shift-Tab",
        "Activate Guidace System:H or V", "Player Status:Press player number",
    ];

    private static Surface Picture(Dictionary<TurnKey, string>? changed, PlayerControl control = PlayerControl.Keyboard) =>
        new KeyHelpScreen(BitmapFontSubstitute.Create(), new Surface(), control, () => [], () => null, changed).Screen;

    /// <summary>The text from <paramref name="x"/> on in the cells below <paramref name="top"/>, read back from the pixels.</summary>
    private static string TextAt(Surface screen, int x, int top)
    {
        var font = BitmapFontSubstitute.Create();
        var text = "";
        for (; x + 8 <= 317; x += 8)
            text += Enumerable.Range(32, 95).Select(c => (char)c).First(c => Enumerable.Range(0, 64)
                .All(i => font.IsSet((byte)c, i % 8, i / 8) == (screen[x + i % 8, top + i / 8] != 0)));
        return text.TrimEnd();
    }

    /// <summary>The ten lines of the player; nothing may touch the frame at x = 317.</summary>
    private static string[] Lines(Dictionary<TurnKey, string>? changed)
    {
        var screen = Picture(changed);
        return [.. Enumerable.Range(0, 10).Select(line => TextAt(screen, 43, 27 + 10 * line))];
    }

    /// <summary>The line of the heading "Keyboard:".</summary>
    private static string Heading(Dictionary<TurnKey, string>? changed) => TextAt(Picture(changed), 11, 17);

    [Fact]
    public void Without_a_changed_key_the_lines_are_those_of_the_original()
    {
        Assert.Equal(OriginalLines, Lines(null));
        Assert.Equal(OriginalLines, Lines([]));
        Assert.Equal("Keyboard:", Heading(null));
        Assert.Equal("Keyboard:", Heading([]));
    }

    /// <summary>Each changed key shows in its line and nowhere else.</summary>
    [Theory]
    [InlineData(TurnKey.Fire, 0, "Fire:K or Enter")]
    [InlineData(TurnKey.PowerUp, 1, "Increase Power:K")]
    [InlineData(TurnKey.PowerDown, 2, "Decrease Power:K")]
    [InlineData(TurnKey.FastPowerUp, 3, "Fast Increase Power:K")]
    [InlineData(TurnKey.FastPowerDown, 4, "Fast Decrease Power:K")]
    [InlineData(TurnKey.TurretLeft, 5, "Turret Left:K")]
    [InlineData(TurnKey.TurretRight, 6, "Turret Right:K")]
    [InlineData(TurnKey.NextWeapon, 7, "Change Weapon:K/Shift-K")]
    [InlineData(TurnKey.PreviousWeapon, 7, "Change Weapon:Tab/K")]
    [InlineData(TurnKey.GuidanceH, 8, "Activate Guidance:K or V")]
    [InlineData(TurnKey.GuidanceV, 8, "Activate Guidance:H or K")]
    public void A_changed_key_shows_in_its_line_only(TurnKey key, int line, string text)
    {
        var expected = OriginalLines.ToArray();
        expected[line] = text;
        var changed = new Dictionary<TurnKey, string> { [key] = "K" };
        Assert.Equal(expected, Lines(changed));
        Assert.Equal("Keyboard:", Heading(changed));
    }

    /// <summary>
    /// The key for the direction has no line in the original: changed it stands right of the heading in the colours of the
    /// lines, and nothing else changes.
    /// </summary>
    [Theory]
    [InlineData("K")]
    [InlineData("Num 0")]
    public void A_changed_direction_stands_right_of_the_heading(string name)
    {
        var changed = new Dictionary<TurnKey, string> { [TurnKey.Direction] = name };
        Assert.Equal(OriginalLines, Lines(changed));
        Assert.Equal("Keyboard: Change Direction: " + name, Heading(changed));

        var original = Picture(null);
        var screen = Picture(changed);
        var keyLeft = 91 + 8 * "Change Direction: ".Length;
        for (var y = 0; y < 200; y++)
        {
            for (var x = 0; x < 320; x++)
            {
                if (y is < 17 or > 24 || x < 91 || x >= keyLeft + 8 * name.Length)
                    Assert.Equal(original[x, y], screen[x, y]);
                else
                    Assert.Contains(screen[x, y], new byte[] { 0, x < keyLeft ? KeyHelpScreen.LabelColor : KeyHelpScreen.KeyColor });
            }
        }

        foreach (var control in new[] { PlayerControl.Mouse, PlayerControl.Computer, PlayerControl.None })
            Assert.Equal(Picture(null, control).Pixels, Picture(changed, control).Pixels);
    }

    [Fact]
    public void Some_changed_keys_show_together_with_the_direction()
    {
        var changed = new Dictionary<TurnKey, string>
        {
            [TurnKey.Direction] = "Home", [TurnKey.Fire] = "F", [TurnKey.TurretLeft] = "A",
        };
        var expected = OriginalLines.ToArray();
        (expected[0], expected[5]) = ("Fire:F or Enter", "Turret Left:A");
        Assert.Equal(expected, Lines(changed));
        Assert.Equal("Keyboard: Change Direction: Home", Heading(changed));
    }

    [Fact]
    public void All_changed_keys_fit_with_the_longest_names()
    {
        var all = TurnKeys.All.ToDictionary(k => k, _ => "Num 0");
        string[] expected =
        [
            "Fire:Num 0 or Enter", "Increase Power:Num 0", "Decrease Power:Num 0", "Fast Increase Power:Num 0",
            "Fast Decrease Power:Num 0", "Turret Left:Num 0", "Turret Right:Num 0", "Change Weapon:Num 0/Num 0",
            "Activate Guidance:Num 0 or Num 0", "Player Status:Press player number",
        ];
        Assert.Equal(expected, Lines(all));
        Assert.Equal("Keyboard: Change Direction: Num 0", Heading(all));
        all.Remove(TurnKey.PreviousWeapon);
        expected[7] = "Change Weapon:Num 0/Shift-Num 0";
        Assert.Equal(expected, Lines(all));
    }
}
