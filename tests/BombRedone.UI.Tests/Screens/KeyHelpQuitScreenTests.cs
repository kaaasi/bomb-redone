using System.Security.Cryptography;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Quit query of Ctrl+Q (U431:0C98) and the message "Game Aborted......" (U431:0C38); docs/analyse/tastenhilfe.md §4.</summary>
public class KeyHelpQuitScreenTests
{
    private readonly bool[] _held = new bool[Scancode.Count];
    private int _quit, _back;

    private KeyHelpQuitScreen Create(BitmapFont? font = null) =>
        new(font ?? BitmapFontSubstitute.Create(), KeyHelpScreenOriginalTests.StartScreen(), () => _held, () =>
        {
            _quit++;
            return null;
        }, () =>
        {
            _back++;
            return null;
        });

    [GameDataFact]
    public void Query_is_equal_to_the_probe()
    {
        _ = TestGameData.Load();
        var path = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException("Reference font missing (tools/claude/fetch-reference.sh).");
        var query = Create(BitmapFontSource.ReadReference(path));
        Assert.Equal("7392f96bd5fb1cb93924afc313053b1e552f7778cb8cb6944ded6864e4da47ae",
            Convert.ToHexStringLower(SHA256.HashData(query.Screen.Pixels)));
    }

    [Fact]
    public void Box_is_black_with_two_outlines_and_the_rest_stays()
    {
        var under = KeyHelpScreenOriginalTests.StartScreen();
        var query = Create();
        Assert.Equal(under[84, 88], query.Screen[84, 88]);
        Assert.Equal(KeyHelpQuitScreen.FrameColor, query.Screen[85, 88]);
        Assert.Equal(KeyHelpQuitScreen.FrameColor, query.Screen[235, 112]);
        Assert.Equal(0, query.Screen[86, 89]);
        Assert.Equal(KeyHelpQuitScreen.FrameColor, query.Screen[87, 100]);
        Assert.Equal(under[236, 113], query.Screen[236, 113]);
    }

    [Fact]
    public void Y_quits_at_once()
    {
        var query = Create();
        _held[0x1E] = true;                                  // A: nothing
        Assert.Same(query, query.Update(TimeSpan.FromMilliseconds(20), ScreenInput.None));
        _held[Scancode.Y] = true;
        query.Update(TimeSpan.FromMilliseconds(20), ScreenInput.None);
        Assert.Equal((1, 0), (_quit, _back));
    }

    [Fact]
    public void N_returns_at_once_with_the_screen_below()
    {
        var query = Create();
        _held[Scancode.N] = true;
        query.Update(TimeSpan.FromMilliseconds(20), ScreenInput.None);
        Assert.Equal((0, 1), (_quit, _back));
        Assert.Equal(KeyHelpScreenOriginalTests.StartScreen().Pixels, query.Screen.Pixels);
    }

    [Fact]
    public void Y_is_tested_before_N()
    {
        var query = Create();
        _held[Scancode.Y] = _held[Scancode.N] = true;
        query.Update(TimeSpan.FromMilliseconds(20), ScreenInput.None);
        Assert.Equal((1, 0), (_quit, _back));
    }

    [Fact]
    public void Message_is_the_line_of_the_original()
    {
        Assert.Equal("  Game Aborted......", KeyHelpQuitScreen.AbortMessage.Text);
        Assert.All(KeyHelpQuitScreen.AbortMessage.Colors, c => Assert.Equal(7, c));
        Assert.Equal(1, KeyHelpQuitScreen.AbortExitCode);
    }
}
