using BombRedone.Core.Playfield;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Team setup of DOSBox session 8, block B (s8_30, docs/analyse/bildvergleich-s8.md §7): four players, Player 1–2 in team 1,
/// Player 3–4 in team 2, markers on Player 4. Two findings of the picture: (1) outside the panel the screen is the menu
/// buffer DS:E5BC (background and header, the boxes of the player selection are gone): the wipe UCC8:0AC0 at the end of
/// the selection (O2:5ACB–5AE3, end state the whole buffer, docs/anforderungen/spielerauswahl.md §8) runs before the team
/// setup; (2) the barrels are 7 pixels high: U431:07BA with Real48 gives Trunc(Sin(Rad(90)) · 8) = 7
/// (<see cref="Playfield.BarrelOffset"/>). Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class TeamSetupS8Tests(ITestOutputHelper output)
{
    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    [GameDataFact]
    public void Team_setup_matches_s8_30()
    {
        var gameData = TestGameData.Load();
        var menu = new MenuScreen(MenuFonts.Load(gameData, BitmapFontSubstitute.Create()), new MenuSettings(Players: 4), _ => 1,
            (_, m) => m);
        var roster = new Core.Setup.PlayerRoster();
        var teams = new PlayerSelectTeams(new OptionsSettings { TeamPlay = true }, BgiFontLibrary.Load(gameData)[BgiFontLibrary.Tiny]);
        IScreen screen = new PlayerSelectScreen(menu, roster, _ => 0, _ => null, teams);
        // S starts (O2:584E: Esc, G, P, S choose START); the team setup follows once the buttons are up.
        screen = screen.Update(TimeSpan.Zero, Keys(BiosKey.Char('S')))!;
        for (var i = 0; i < 5 && screen is PlayerSelectScreen; i++)
            screen = screen.Update(TimeSpan.Zero, ScreenInput.None)!;
        var setup = Assert.IsType<PlayerSelectTeamScreen>(screen);
        foreach (var moves in new[] { 1, 1, 2 })
        {
            setup.Update(TimeSpan.Zero, Keys(BiosKey.Down));
            for (var i = 0; i < moves; i++)
                setup.Update(TimeSpan.Zero, Keys(BiosKey.Left));
        }

        Assert.Equal([1, 1, 2, 2], Enumerable.Range(1, 4).Select(p => roster[p].Team));
        var (pixels, _) = S7Pictures.Read("s8_30_b-teamauswahl.png");
        var surface = new Surface();
        setup.Draw(surface);
        // The pointer of the recording stands over the tank of Player 4 (first pixel (160, 100)).
        var diff = SaveDialogPictureTests.Differences(pixels, surface, (160, 100));
        output.WriteLine($"s8_30: {diff.Count} pixels outside the pointer " +
            string.Join(" ", diff.Take(12).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
        Assert.Empty(diff);
    }

    /// <summary>[ORIGINAL] U431:07BA at angle 90: the barrel ends 7 pixels above the tank (Real48, not exact trigonometry).</summary>
    [Fact]
    public void Barrel_of_the_team_setup_is_that_of_the_playfield()
    {
        var surface = new Surface();
        PlayerSelectTeamScreen.DrawTank(surface, 150, 81, 20);
        Assert.Equal(Playfield.BarrelOffset(90), (0, 7));
        Assert.Equal(20, surface[150, 74]);
        Assert.Equal(0, surface[150, 73]);
    }
}
