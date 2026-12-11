using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Input of "Sound Options" (O2:09E7, docs/anforderungen/menue.md): keys, mouse lines, leaving.</summary>
public sealed class SoundOptionsScreenTests
{
    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static (MenuScreen Menu, SoundOptionsScreen Sound, SoundOptionsSettings Settings) Open()
    {
        var settings = new SoundOptionsSettings();
        var menu = new MenuScreen(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), new MenuSettings(),
            _ => 0, (choice, m) => choice == MenuChoice.SoundOptions ? new SoundOptionsScreen(m, settings) : m);
        var sound = Assert.IsType<SoundOptionsScreen>(menu.Update(TimeSpan.Zero, Keys(BiosKey.Enter)));
        return (menu, sound, settings);
    }

    [Theory]
    [InlineData(36, 60, 0)]
    [InlineData(104, 70, 0)]
    [InlineData(50, 71, 1)]
    [InlineData(50, 82, 1)]
    [InlineData(35, 60, 2)]
    [InlineData(105, 60, 2)]
    [InlineData(50, 57, 2)]
    [InlineData(50, 83, 2)]
    public void Lines_under_the_pointer_follow_O2_0BF1(int x, int y, int line)
    {
        Assert.Equal(line, SoundOptionsScreen.LineAt(x, y));
    }

    [GameDataFact]
    public void Right_sets_Left_clears_and_Space_toggles_the_selected_line()
    {
        var (_, sound, settings) = Open();
        sound.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        Assert.False(settings.Effect);
        sound.Update(TimeSpan.Zero, Keys(BiosKey.Right));
        Assert.True(settings.Effect);
        sound.Update(TimeSpan.Zero, Keys(BiosKey.Down, BiosKey.Space));
        Assert.Equal(1, sound.Selection);
        Assert.True(settings.Flying);
        sound.Update(TimeSpan.Zero, Keys(BiosKey.Down, BiosKey.Space));
        Assert.Equal(1, sound.Selection);  // O2:0B7A: Down only on line 0
        Assert.False(settings.Flying);
    }

    [GameDataFact]
    public void Esc_leaves_and_restores_the_covered_area()
    {
        var (menu, sound, settings) = Open();
        var before = sound.Menu.Screen.Pixels.ToArray();
        sound.Update(TimeSpan.Zero, Keys(BiosKey.Space));
        Assert.False(settings.Effect);
        Assert.Same(menu, sound.Update(TimeSpan.Zero, Keys(BiosKey.Escape)));
        for (var y = SoundOptionsScreen.SavedTop; y <= SoundOptionsScreen.SavedBottom; y++)
        {
            for (var x = SoundOptionsScreen.SavedLeft + 4; x <= SoundOptionsScreen.SavedRight; x++)
                Assert.NotEqual(14, menu.Screen[x, y]);  // no yellow value left
        }

        Assert.NotEqual(before, menu.Screen.Pixels.ToArray());
    }
}
