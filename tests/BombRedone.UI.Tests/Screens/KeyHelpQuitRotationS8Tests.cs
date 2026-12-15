using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Finding of DOSBox session 8, block C (issue #357, docs/analyse/bildvergleich-s8.md): while the quit query of Ctrl+Q is
/// open the palette rotation goes on (video s8_104), while the key overview of F1 is open it stands (s8_92, s8_97, s8_101).
/// [ORIGINAL] U431:0C98 does not call UC79:001E (docs/analyse/tastenhilfe.md §4), U431:1A63 does (§3).
/// </summary>
public class KeyHelpQuitRotationS8Tests
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(20);
    private readonly bool[] _held = new bool[Scancode.Count];
    private readonly RotatingScreen _game = new();
    private TimeSpan _rotated;

    /// <summary>A game whose colour 9 shows how far its rotation ran.</summary>
    private sealed class RotatingScreen : IScreen
    {
        public int Updates { get; private set; }

        public uint Colour { get; set; } = 1;

        public IScreen? Update(TimeSpan elapsed, ScreenInput input)
        {
            Updates++;
            return this;
        }

        public void Draw(Surface surface)
        {
            surface.Pixels.AsSpan().Fill(9);
            surface.Palette[9] = Colour;
        }
    }

    private KeyHelpKeyScreen Create()
    {
        var boss = new BossKeyScreen(_game, BossFont.FromBitmapFont(BitmapFontSubstitute.Create()), () => null);
        return new KeyHelpKeyScreen(boss, BitmapFontSubstitute.Create(), () => _held, () => PlayerControl.Keyboard,
            rotate: elapsed =>
            {
                _rotated += elapsed;
                _game.Colour++;
            })
        { Enabled = true };
    }

    [Fact]
    public void The_rotation_goes_on_while_the_quit_query_is_open()
    {
        var host = Create();
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(Tick, ScreenInput.None);
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanQ] = false;
        Assert.NotNull(host.Quit);
        var updates = _game.Updates;

        for (var i = 0; i < 5; i++)
            host.Update(Tick, ScreenInput.None);

        // The game stands still, only its rotation runs; the query shows in the palette of the moment.
        Assert.Equal(updates, _game.Updates);
        Assert.Equal(5 * Tick, _rotated);
        var surface = new Surface();
        host.Draw(surface);
        Assert.Equal(host.Quit!.Screen.Pixels, surface.Pixels);
        Assert.Equal(_game.Colour, surface.Palette[9]);
    }

    [Fact]
    public void The_rotation_stands_while_the_key_overview_is_open()
    {
        var host = Create();
        host.Update(Tick, new ScreenInput(true) { Keys = [KeyHelpKeyScreen.F1] });
        Assert.NotNull(host.Help);
        var colour = _game.Colour;

        for (var i = 0; i < 5; i++)
            host.Update(Tick, ScreenInput.None);

        Assert.Equal(TimeSpan.Zero, _rotated);
        var surface = new Surface();
        host.Draw(surface);
        Assert.Equal(colour, surface.Palette[9]);
    }
}
