using BombRedone.Core.Save;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Dialog "Select Game to Load:" (O3:4D97) with synthetic fonts: order, keys, mouse, no files.</summary>
public sealed class LoadDialogTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private sealed class Next : IScreen
    {
        public IScreen? Update(TimeSpan elapsed, ScreenInput input) => this;

        public void Draw(Surface surface)
        {
        }
    }

    private static (LoadDialog Dialog, List<string> Chosen) Open(params string[] names)
    {
        var files = new MemorySaveStorage();
        foreach (var name in names)
            files.Write(name, [0]);
        var menu = new MenuScreen(Fonts, new MenuSettings(), _ => 1, (_, m) => m);
        var chosen = new List<string>();
        var dialog = new LoadDialog(menu, new SaveSession(files), name =>
        {
            chosen.Add(name);
            return new Next();
        });
        return (dialog, chosen);
    }

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static ScreenInput Mouse(int x, int y, MouseButtons buttons = MouseButtons.Left) =>
        new(Mouse: buttons) { MouseX = 2 * x, MouseY = y };

    [Fact]
    public void Names_are_sorted_and_the_arrows_wrap_around()
    {
        var (dialog, _) = Open("GAME2", "BOSS", "GAME1");
        Assert.Equal(["BOSS", "GAME1", "GAME2"], dialog.Names);
        Assert.Equal("BOSS", dialog.Current);
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        Assert.Equal("GAME2", dialog.Current);
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Right, BiosKey.Right));
        Assert.Equal("GAME1", dialog.Current);
    }

    [Theory]
    [InlineData(BiosKey.Enter)]
    [InlineData(BiosKey.Space)]
    public void Enter_and_Space_choose(ushort key)
    {
        var (dialog, chosen) = Open("GAME1", "GAME2");
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Right));
        Assert.IsType<Next>(dialog.Update(TimeSpan.Zero, Keys(key)));
        Assert.Equal(["GAME2"], chosen);
    }

    [Fact]
    public void The_mouse_steps_once_per_click_and_OK_chooses()
    {
        var (dialog, chosen) = Open("A", "B", "C");
        dialog.Update(TimeSpan.Zero, Mouse(210, 105));
        dialog.Update(TimeSpan.Zero, Mouse(210, 105));
        Assert.Equal("B", dialog.Current);
        dialog.Update(TimeSpan.Zero, ScreenInput.None);
        dialog.Update(TimeSpan.Zero, Mouse(160, 105, MouseButtons.Right));
        Assert.Equal("C", dialog.Current);
        dialog.Update(TimeSpan.Zero, ScreenInput.None);
        dialog.Update(TimeSpan.Zero, Mouse(108, 105));
        Assert.Equal("B", dialog.Current);
        dialog.Update(TimeSpan.Zero, ScreenInput.None);
        Assert.IsType<Next>(dialog.Update(TimeSpan.Zero, Mouse(160, 120)));
        Assert.Equal(["B"], chosen);
    }

    [Fact]
    public void Without_files_a_key_ends_the_program()
    {
        var (dialog, chosen) = Open();
        Assert.Null(dialog.Current);
        Assert.Same(dialog, dialog.Update(TimeSpan.Zero, ScreenInput.None));
        Assert.Null(dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('x'))));
        Assert.Empty(chosen);
    }
}
