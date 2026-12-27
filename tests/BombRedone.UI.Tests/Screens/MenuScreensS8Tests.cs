using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Main menu, "Game Options" and the player selection of DOSBox session 8 (blocks A, B, C, E; docs/analyse/bildvergleich-s8.md
/// §7) as in <see cref="OptionsSelectS7Tests"/>: the frame of Random(2) the recording shows (the test names it), the
/// settings of standard.CFG changed by keys as recorded; only the mouse pointer (12 × 19 at its place) may differ. The
/// palette is not compared here (the rotation runs; OptionsSelectS7Tests covers the DAC of these screens). Pictures are
/// never committed (AGENTS.md 2.1).
/// </summary>

public sealed class MenuScreensS8Tests(ITestOutputHelper output)
{
    private static readonly (int X, int Y) Pointer = (160, 100);

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static MenuScreen Menu(int pick, MenuSettings settings, Func<MenuChoice, MenuScreen, IScreen?> choose) =>
        new(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), settings, _ => pick, choose);

    private void AssertPicture(string name, IScreen screen, (int X, int Y) pointer)
    {
        var (pixels, _) = S7Pictures.Read(name);
        var surface = new Surface();
        screen.Draw(surface);
        SettingsButton.TakeOut(surface, screen);
        var diff = SaveDialogPictureTests.Differences(pixels, surface, pointer);
        output.WriteLine($"{name}: {diff.Count} pixels outside the pointer " +
            string.Join(" ", diff.Take(12).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
        Assert.Empty(diff);
    }

    /// <summary>
    /// The main menu with the number of players and games of the block and the marker on the entry the recording left it
    /// at: s8_28 (block B, 4 players, 10 games, marker on entry 3), s8_66 (block E, 2/20, entry 4), s8_86 and s8_87 (block C,
    /// program start, before and after F1: the any-time keys are off outside a round, F1 changes nothing).
    /// </summary>
    [GameDataTheory]
    [InlineData("s8_28_b-menue.png", 1, 4, 10, 2)]
    [InlineData("s8_66_e-menue.png", 0, 2, 20, 3)]
    [InlineData("s8_86_c-menue-vor-f1.png", 0, 2, 10, 0)]
    [InlineData("s8_87_c-menue-nach-f1.png", 0, 2, 10, 0)]
    public void Main_menu_matches(string picture, int pick, int players, int games, int downs)
    {
        var menu = Menu(pick, new MenuSettings(Players: players, Games: games), (_, m) => m);
        for (var i = 0; i < downs; i++)
            menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        AssertPicture(picture, menu, Pointer);
    }

    private OptionsScreen Options(int pick, OptionsSettings settings)
    {
        OptionsScreen? options = null;
        var menu = Menu(pick, new MenuSettings(), (choice, m) => choice == MenuChoice.GameOptions ? options = new OptionsScreen(m, settings) : m);
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        menu.Update(TimeSpan.Zero, Keys(BiosKey.Enter));
        for (var i = 0; i < 6; i++)
            options!.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        while (settings.Background != 1)
            options!.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        return options!;
    }

    /// <summary>s8_65 (block E): background changed to Stars, markers on "Background".</summary>
    [GameDataFact]
    public void Game_options_of_block_E_match_s8_65() =>
        AssertPicture("s8_65_e-game-options.png", Options(0, OptionsSettings.ForConfig(null)), Pointer);

    /// <summary>
    /// s8_27 (block B): background Stars, Wind Force Norm → None (Left), Team Play NO → YES (Right; Space draws the same),
    /// markers on "Team Play". With Left on Team Play (still NO) 33 pixels differ.
    /// </summary>
    [GameDataFact]
    public void Game_options_of_block_B_match_s8_27()
    {
        var settings = OptionsSettings.ForConfig(null);
        var options = Options(1, settings);
        options.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        options.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        while (settings.Wind != 0)
            options.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        options.Update(TimeSpan.Zero, Keys(BiosKey.Down));
        options.Update(TimeSpan.Zero, Keys(BiosKey.Right));
        Assert.True(settings.TeamPlay);
        AssertPicture("s8_27_b-game-options.png", options, Pointer);
    }

    /// <summary>
    /// The player selection with the markers on Player 1: s8_01 (block A, Player 1–3 KEYBOARD), s8_29 (block B, 1–4), s8_67
    /// (block E, 1–2); s8_88 (block C: Player 2 MOUSE, Player 3 Mr. Stupid, markers on Player 3, the pointer moved by the
    /// mouse player to (159, 89)).
    /// </summary>
    [GameDataTheory]
    [InlineData("s8_01_a-spielerauswahl.png", 1, 3, 0, false)]
    [InlineData("s8_29_b-spielerauswahl.png", 1, 4, 0, false)]
    [InlineData("s8_67_e-spielerauswahl.png", 0, 2, 0, false)]
    [InlineData("s8_88_c-spielerauswahl.png", 0, 3, 2, true)]
    public void Player_selection_matches(string picture, int pick, int players, int rights, bool blockC)
    {
        var roster = new PlayerRoster();
        if (blockC)
        {
            roster[2].Control = PlayerControl.Mouse;
            roster[3].Name = ComputerOpponents.Names[1];
            roster[3].Control = PlayerControl.Computer;
        }

        var menu = Menu(pick, new MenuSettings(Players: players), (_, m) => m);
        var screen = new PlayerSelectScreen(menu, roster, _ => 0, _ => null);
        for (var i = 0; i < rights; i++)
            screen.Update(TimeSpan.Zero, Keys(BiosKey.Right));
        AssertPicture(picture, screen, blockC ? (159, 89) : Pointer);
    }
}
