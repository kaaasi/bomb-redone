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

    /// <summary>The ten lines of the player, read back from the pixels; nothing may touch the frame at x = 317.</summary>
    private static string[] Lines(Dictionary<TurnKey, string>? changed)
    {
        var font = BitmapFontSubstitute.Create();
        var screen = new KeyHelpScreen(font, new Surface(), PlayerControl.Keyboard, () => [], () => null, changed).Screen;
        return [.. Enumerable.Range(0, 10).Select(line =>
        {
            var text = "";
            for (var x = 43; x + 8 <= 317; x += 8)
                text += Enumerable.Range(32, 95).Select(c => (char)c).First(c => Enumerable.Range(0, 64)
                    .All(i => font.IsSet((byte)c, i % 8, i / 8) == (screen[x + i % 8, 27 + 10 * line + i / 8] != 0)));
            return text.TrimEnd();
        })];
    }

    [Fact]
    public void Without_a_changed_key_the_lines_are_those_of_the_original()
    {
        Assert.Equal(OriginalLines, Lines(null));
        Assert.Equal(OriginalLines, Lines([]));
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
    [InlineData(TurnKey.Direction, 9, "Player Status:Press player number")] // no line in the original
    public void A_changed_key_shows_in_its_line_only(TurnKey key, int line, string text)
    {
        var expected = OriginalLines.ToArray();
        expected[line] = text;
        Assert.Equal(expected, Lines(new Dictionary<TurnKey, string> { [key] = "K" }));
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
        all.Remove(TurnKey.PreviousWeapon);
        expected[7] = "Change Weapon:Num 0/Shift-Num 0";
        Assert.Equal(expected, Lines(all));
    }
}
