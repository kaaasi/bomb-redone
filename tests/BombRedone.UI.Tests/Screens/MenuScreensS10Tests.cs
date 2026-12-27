using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The screens before the round of DOSBox session 10 (s10_01 … s10_03, docs/analyse/bildvergleich-s10.md §2) as in
/// <see cref="MenuScreensS9Tests"/>: main menu with 2 players and 1 game, Game Options with background Stars, the player
/// selection (Player 1 KEYBOARD, Player 2 COMPUTER "Mr. Stupid"). Only the mouse pointer may differ. Pictures are never
/// committed (AGENTS.md 2.1).
/// </summary>
public sealed class MenuScreensS10Tests(ITestOutputHelper output)
{
    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static MenuScreen Menu(int pick, MenuSettings settings, Func<MenuChoice, MenuScreen, IScreen?> choose) =>
        new(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), settings, _ => pick, choose);

    /// <summary>All pixels equal except the pointer (12 × 19 from the first difference, which must be at <paramref name="pointer"/>).</summary>
    private void AssertPicture(string name, IScreen screen, (int X, int Y) pointer)
    {
        var (pixels, _) = S7Pictures.Read(name);
        var surface = new Surface();
        screen.Draw(surface);
        var first = Enumerable.Range(0, pixels.Length).First(i => pixels[i] != surface.Pixels[i]);
        SettingsButton.TakeOut(surface, screen);
        var diff = SaveDialogPictureTests.Differences(pixels, surface, pointer);
        output.WriteLine($"{name}: first difference ({first % 320},{first / 320}), {diff.Count} pixels outside the pointer " +
            string.Join(" ", diff.Take(12).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
        Assert.Equal(pointer, (first % 320, first / 320));
        Assert.Empty(diff);
    }

    /// <summary>
    /// s10_01: Players 2 (start value), Games 1 (start value 10, Left on "Games" walks it down to 1, README), the frame of
    /// Random(2) = 0 (s9: 1), the marker on "Games"; pointer at (160, 100).
    /// </summary>
    [GameDataFact]
    public void Main_menu_matches_s10_01()
    {
        var menu = Menu(0, new MenuSettings(Players: 2, Games: 1), (_, m) => m);
        for (var i = 0; i < 3; i++)
            menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        AssertPicture("s10_01_hauptmenue-players2-games1.png", menu, (160, 100));
    }

    /// <summary>s10_02: Game Options of standard.CFG with background changed to Stars, markers on "Background".</summary>
    [GameDataFact]
    public void Game_options_match_s10_02()
    {
        var settings = OptionsSettings.ForConfig(null);
        OptionsScreen? options = null;
        var menu = Menu(0, new MenuSettings(Players: 2, Games: 1),
            (choice, m) => choice == MenuChoice.GameOptions ? options = new OptionsScreen(m, settings) : m);
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Enter));
        for (var i = 0; i < 6; i++)
            options!.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        while (settings.Background != 1)
            options!.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        AssertPicture("s10_02_game-options-stars.png", options!, (160, 100));
    }

    /// <summary>
    /// s10_03: Player 1 KEYBOARD, Player 2 COMPUTER "Mr. Stupid", markers on Player 2, players 3–10 dimmed; the pointer at
    /// (160, 100).
    /// </summary>
    [GameDataFact]
    public void Player_selection_matches_s10_03()
    {
        var roster = new PlayerRoster();
        roster[2].Control = PlayerControl.Computer;
        roster[2].Name = "Mr. Stupid";
        var menu = Menu(0, new MenuSettings(Players: 2, Games: 1), (_, m) => m);
        var screen = new PlayerSelectScreen(menu, roster, _ => 0, _ => null);
        screen.Update(TimeSpan.Zero, Keys(BiosKey.Right));
        AssertPicture("s10_03_spielerauswahl.png", screen, (160, 100));
    }
}
