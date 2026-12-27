using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// "Game Options" and the player selection against the pictures of DOSBox session 7 (issue #318 no. 2, spur abgleich-s8,
/// docs/analyse/bildvergleich-s8.md section 2): s7_16, s7_48, s7_81, s7_107 (options of standard.CFG, background changed to
/// Stars) and s7_108 (Player 1–2 KEYBOARD, Player 3–8 Mr. Stupid). The menu frame is the one of the main menu (Random(2),
/// the test names the pick of the recording); the mouse pointer of the recording is the only difference allowed. Pictures
/// are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class OptionsSelectS7Tests(ITestOutputHelper output)
{
    /// <summary>The pointer of the recording: where the program put it (160, 100), not moved in these blocks.</summary>
    private static readonly (int X, int Y) Pointer = (160, 100);

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static MenuScreen Menu(int pick, MenuSettings settings, Func<MenuChoice, MenuScreen, IScreen?> choose) =>
        new(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), settings, _ => pick, choose);

    /// <summary>
    /// Game Options opened from the main menu (Down, Enter on "Game Options") with the settings of standard.CFG (= BOMBCFG
    /// defaults, background RND), then Down to "Background" and Left until "Stars" (O2:1B13–1B58; the picture does not show
    /// whether Left or Space was used, each change clears the value with the same bar). The markers stay on "Background".
    /// </summary>
    [GameDataTheory]
    [InlineData("s7_16_b-game-options.png", 0)]
    [InlineData("s7_48_c-game-options.png", 1)]
    [InlineData("s7_81_d-game-options.png", 1)]
    [InlineData("s7_107_e-game-options.png", 0)]
    public void Game_options_with_background_Stars_match(string picture, int pick)
    {
        var settings = OptionsSettings.ForConfig(null);
        OptionsScreen? options = null;
        var menu = Menu(pick, new MenuSettings(),
            (choice, m) => choice == MenuChoice.GameOptions ? options = new OptionsScreen(m, settings) : m);
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Enter));
        Assert.NotNull(options);
        for (var i = 0; i < 6; i++)
            options.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        while (settings.Background != 1)
            options.Update(TimeSpan.Zero, Keys(BiosKey.Left));

        Assert.Equal(6, options.Selection);
        AssertPicture(picture, options);
    }

    /// <summary>
    /// The selection of eight players after choosing Mr. Stupid for Player 3–8 (the markers on the box of Player 8, the
    /// last one changed); Player 9 and 10 are not playing.
    /// </summary>
    [GameDataFact]
    public void Player_selection_with_six_Mr_Stupid_matches_s7_108()
    {
        var roster = new PlayerRoster();
        var menu = Menu(0, new MenuSettings(Players: 8), (_, m) => m);
        for (var n = 3; n <= 8; n++)
        {
            roster[n].Name = ComputerOpponents.Names[1];
            roster[n].Control = PlayerControl.Computer;
        }

        var screen = new PlayerSelectScreen(menu, roster, _ => 0, _ => null);
        for (var i = 0; i < 7; i++)
            screen.Update(TimeSpan.Zero, Keys(BiosKey.Right));

        Assert.Equal(7, screen.Selection);
        AssertPicture("s7_108_e-spielerauswahl.png", screen);
    }

    /// <summary>
    /// All pixels equal except the pointer (first difference at <see cref="Pointer"/>, 12 × 19 as in
    /// <see cref="SaveDialogPictureTests"/>); the colours of the picture outside the rotated range 30..59 have the DAC of
    /// the screen.
    /// </summary>
    private void AssertPicture(string name, IScreen screen)
    {
        var (pixels, palette) = S7Pictures.Read(name);
        var surface = new Surface();
        screen.Draw(surface);
        SettingsButton.TakeOut(surface, screen);
        var first = Enumerable.Range(0, pixels.Length).First(i => pixels[i] != surface.Pixels[i]);
        var diff = SaveDialogPictureTests.Differences(pixels, surface, Pointer);
        output.WriteLine($"{name}: first difference ({first % 320},{first / 320}), {diff.Count} outside the pointer " +
            string.Join(" ", diff.Take(12).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
        Assert.Equal(Pointer, (first % 320, first / 320));
        Assert.Empty(diff);

        var colours = pixels.Select(p => (int)p).Distinct().Where(c => c is < 30 or >= 60).Order().ToList();
        var wrong = colours.Where(c =>
        {
            var rgba = surface.Palette[c];
            return palette[3 * c] != (byte)rgba || palette[3 * c + 1] != (byte)(rgba >> 8) || palette[3 * c + 2] != (byte)(rgba >> 16);
        }).ToList();
        output.WriteLine($"{name}: colours {string.Join(",", colours)}; DAC differs for {string.Join(",", wrong)}");
        Assert.Empty(wrong);
    }
}
