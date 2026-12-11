using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Boss key F10 and boss screen with a synthetic font (no original data): layout of the prompt and cursor, keys, the
/// interrupted screen gets no time while the boss screen shows.
/// </summary>
public sealed class BossScreenTests
{
    /// <summary>Every character a full block in its rows 2..11 (as the "C" of the BIOS font).</summary>
    private static BossFont BlockFont()
    {
        var rows = new byte[256 * BossFont.CellHeight];
        for (var c = 0; c < 256; c++)
        {
            for (var y = 2; y <= 11; y++)
                rows[c * BossFont.CellHeight + y] = 0xFF;
        }

        return new BossFont(rows);
    }

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: keys.Length > 0) { Keys = keys };

    /// <summary>Counts its updates and stays.</summary>
    private sealed class CountingScreen : IScreen
    {
        public int Updates { get; private set; }

        public List<ScreenInput> Inputs { get; } = [];

        public IScreen? Update(TimeSpan elapsed, ScreenInput input)
        {
            Updates++;
            Inputs.Add(input);
            return this;
        }

        public void Draw(Surface surface) => surface.Clear(1);
    }

    [Fact]
    public void The_prompt_stands_in_row_2_and_the_cursor_after_it()
    {
        var boss = new BossScreen(BlockFont(), null, () => null);
        var surface = new Surface(BossScreen.Width, BossScreen.Height);

        boss.Draw(surface);

        Assert.Equal(@"C:\>", boss.Prompt);
        Assert.Equal((4, 1), boss.Cursor);
        Assert.True(boss.CursorVisible);
        for (var y = 0; y < BossScreen.Height; y++)
        {
            for (var x = 0; x < BossScreen.Width; x++)
            {
                var text = x < 32 && y is >= 18 and <= 27;
                var cursor = x is >= 32 and < 40 && y is 29 or 30;
                Assert.Equal(text || cursor ? 7 : 0, surface[x, y]);
            }
        }
    }

    [Fact]
    public void The_text_colours_are_those_of_mode_3()
    {
        var surface = new Surface(BossScreen.Width, BossScreen.Height);
        new BossScreen(BlockFont(), null, () => null).Draw(surface);

        Assert.Equal(0xFF000000u, surface.Palette[0]);
        Assert.Equal(0xFFAAAAAAu, surface.Palette[7]);
        Assert.Equal(0xFF0055AAu, surface.Palette[6]);
        Assert.Equal(0xFFFFFFFFu, surface.Palette[15]);
    }

    [Theory]
    [InlineData('d', @"D:\>")]
    [InlineData('C', @"C:\>")]
    public void The_drive_letter_comes_from_the_caller(char drive, string prompt) =>
        Assert.Equal(prompt, new BossScreen(BlockFont(), null, () => null, drive).Prompt);

    [Fact]
    public void The_cursor_blinks_with_8_frames_on_and_8_off()
    {
        var boss = new BossScreen(BlockFont(), null, () => null);
        var frame = TimeSpan.FromTicks((BossScreen.BlinkHalfPeriod.Ticks + 7) / 8);

        var states = new List<bool>();
        for (var i = 0; i < 32; i++)
        {
            states.Add(boss.CursorVisible);
            boss.Update(frame, ScreenInput.None);
        }

        Assert.Equal(Enumerable.Range(0, 32).Select(i => i / 8 % 2 == 0), states);
        var surface = new Surface(BossScreen.Width, BossScreen.Height);
        boss.Update(TimeSpan.FromTicks(BossScreen.BlinkHalfPeriod.Ticks), ScreenInput.None);
        boss.Draw(surface);
        Assert.Equal(boss.CursorVisible ? 7 : 0, surface[32, 29]);
    }

    [Fact]
    public void Drawing_needs_the_text_mode_surface() =>
        Assert.Throws<ArgumentException>(() => new BossScreen(BlockFont(), null, () => null).Draw(new Surface()));

    [Fact]
    public void Space_returns_to_the_interrupted_screen_and_other_keys_do_nothing()
    {
        var interrupted = new CountingScreen();
        var saved = 0;
        var boss = new BossScreen(BlockFont(), interrupted, () => { saved++; return null; });

        Assert.Same(boss, boss.Update(TimeSpan.Zero, Keys(BiosKey.Enter, BiosKey.Char('x'), BossKeyScreen.F10)));
        Assert.Same(interrupted, boss.Update(TimeSpan.Zero, Keys(BiosKey.Space)));
        Assert.Equal(0, saved);
    }

    [Fact]
    public void Esc_saves_and_comes_before_space()
    {
        var saved = 0;
        var after = new CountingScreen();
        var boss = new BossScreen(BlockFont(), new CountingScreen(), () => { saved++; return after; });

        Assert.Same(after, boss.Update(TimeSpan.Zero, Keys(BiosKey.Space, BiosKey.Escape)));
        Assert.Equal(1, saved);
    }

    [Fact]
    public void F10_interrupts_the_game_until_space()
    {
        var game = new CountingScreen();
        var key = new BossKeyScreen(game, BlockFont(), () => null);

        Assert.Same(key, key.Update(TimeSpan.FromSeconds(1), Keys(BiosKey.Char('a'))));
        Assert.Equal(1, game.Updates);
        Assert.Null(key.Boss);

        Assert.Same(key, key.Update(TimeSpan.FromSeconds(1), Keys(BiosKey.Char('b'), BossKeyScreen.F10)));
        Assert.NotNull(key.Boss);
        Assert.Same(key, key.Update(TimeSpan.FromSeconds(1), Keys(BiosKey.Enter)));
        Assert.Equal(1, game.Updates);

        var surface = new Surface(BossScreen.Width, BossScreen.Height);
        key.Draw(surface);
        Assert.Equal(7, surface[0, 18]);

        Assert.Same(key, key.Update(TimeSpan.FromSeconds(1), Keys(BiosKey.Space)));
        Assert.Null(key.Boss);
        Assert.Equal(1, game.Updates);
        Assert.Same(game, key.Inner);

        key.Update(TimeSpan.FromSeconds(1), Keys(BiosKey.Char('c')));
        Assert.Equal(2, game.Updates);
        Assert.Equal([BiosKey.Char('c')], game.Inputs[^1].Keys);
        var normal = new Surface();
        key.Draw(normal);
        Assert.Equal(1, normal[0, 0]);
    }

    [Fact]
    public void Esc_on_the_boss_screen_saves_and_ends()
    {
        var saved = 0;
        var key = new BossKeyScreen(new CountingScreen(), BlockFont(), () => { saved++; return null; });

        key.Update(TimeSpan.Zero, Keys(BossKeyScreen.F10));
        Assert.Null(key.Update(TimeSpan.Zero, Keys(BiosKey.Escape)));
        Assert.Equal(1, saved);
    }

    [Fact]
    public void The_game_ending_ends_the_boss_key_screen()
    {
        var key = new BossKeyScreen(new EndingScreen(), BlockFont(), () => null);
        Assert.Null(key.Update(TimeSpan.Zero, ScreenInput.None));
    }

    [Fact]
    public void The_stand_in_doubles_the_rows_of_the_8x8_font()
    {
        var font = BossFont.FromBitmapFont(BitmapFontSubstitute.Create());
        var small = BitmapFontSubstitute.Create().GetRows((byte)'C');
        var rows = font.GetRows((byte)'C');

        Assert.False(font.IsReference);
        for (var y = 0; y < BossFont.CellHeight; y++)
            Assert.Equal(small[y / 2], rows[y]);
    }

    [Fact]
    public void A_wrong_reference_file_is_an_error()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            File.WriteAllBytes(Path.Combine(dir.FullName, BossFont.ReferenceFileName), new byte[4096]);
            Assert.Throws<FormatException>(() => BossFont.Load([dir.FullName], BitmapFontSubstitute.Create()));
            Assert.False(BossFont.Load([Path.Combine(dir.FullName, "none")], BitmapFontSubstitute.Create()).IsReference);
        }
        finally
        {
            dir.Delete(recursive: true);
        }
    }

    private sealed class EndingScreen : IScreen
    {
        public IScreen? Update(TimeSpan elapsed, ScreenInput input) => null;

        public void Draw(Surface surface)
        {
        }
    }
}
