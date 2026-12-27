using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The screens before the acceptance game of DOSBox session 9 (s9_01 … s9_03, docs/analyse/bildvergleich-s9.md §3) as in
/// <see cref="MenuScreensS8Tests"/>: main menu with 5 players and 3 games, Game Options with background Stars, the player
/// selection (Player 1 KEYBOARD, Player 2 MOUSE, Lobber, Rifleman, Twanger). Only the mouse pointer may differ. Pictures are
/// never committed (AGENTS.md 2.1).
/// </summary>
public sealed class MenuScreensS9Tests(ITestOutputHelper output)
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

    /// <summary>s9_01: Players 5, Games 3, the frame of Random(2) = 1, the marker on "Start" (entry 3); pointer at (160, 100).</summary>
    [GameDataFact]
    public void Main_menu_matches_s9_01()
    {
        var menu = Menu(1, new MenuSettings(Players: 5, Games: 3), (_, m) => m);
        for (var i = 0; i < 3; i++)
            menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        AssertPicture("s9_01_hauptmenue-players5-games3.png", menu, (160, 100));
    }

    /// <summary>s9_02: Game Options of standard.CFG with background changed to Stars, markers on "Background".</summary>
    [GameDataFact]
    public void Game_options_match_s9_02()
    {
        var settings = OptionsSettings.ForConfig(null);
        OptionsScreen? options = null;
        var menu = Menu(1, new MenuSettings(Players: 5, Games: 3),
            (choice, m) => choice == MenuChoice.GameOptions ? options = new OptionsScreen(m, settings) : m);
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Enter));
        for (var i = 0; i < 6; i++)
            options!.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        while (settings.Background != 1)
            options!.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        AssertPicture("s9_02_game-options-stars.png", options!, (160, 100));
    }

    /// <summary>
    /// s9_03: Player 1 KEYBOARD, Player 2 MOUSE, Player 3–5 Lobber, Rifleman, Twanger (names unchanged), markers on Player 5,
    /// players 6–10 dimmed; the pointer at (160, 100).
    /// </summary>
    [GameDataFact]
    public void Player_selection_matches_s9_03()
    {
        var roster = new PlayerRoster();
        roster[2].Control = PlayerControl.Mouse;
        string[] names = ["Lobber", "Rifleman", "Twanger"];
        for (var n = 3; n <= 5; n++)
        {
            roster[n].Control = PlayerControl.Computer;
            roster[n].Name = names[n - 3];
        }

        var menu = Menu(1, new MenuSettings(Players: 5, Games: 3), (_, m) => m);
        var screen = new PlayerSelectScreen(menu, roster, _ => 0, _ => null);
        for (var i = 0; i < 4; i++)
            screen.Update(TimeSpan.Zero, Keys(BiosKey.Right));
        AssertPicture("s9_03_spielerauswahl.png", screen, (160, 100));
    }
}
