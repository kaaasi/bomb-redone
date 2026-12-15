using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 8, blocks B and E (issue #318 no. 2, docs/analyse/bildvergleich-s8.md): the status screens at which the
/// games were saved, the dialog "SAVE GAME" after S and the shop of block E, each from the loaded saved game (it holds the
/// status screen it was saved at). Only the mouse cursor of the recording (11 × 16 at (160, 100)) is left out. Pictures are
/// never committed (AGENTS.md 2.1).
/// </summary>
public sealed class StatusS8Tests(ITestOutputHelper output)
{
    private static readonly (int, int) Centre = (160, 100);

    private void AssertDialog(string picture, IScreen status)
    {
        var dialog = S8Pictures.Press(status, StatisticProbeTests.Key("S"))!;
        Assert.IsType<SaveDialog>(dialog);
        S7Pictures.AssertMenu(picture, S8Pictures.Pixels(dialog), ((SaveDialog)dialog).Dac.ToArray(), Centre, output);
    }

    /// <summary>Block E: status after game 1 (s8_71) and after game 2 (s8_78), each with its dialog (s8_72, s8_79, GAME1).</summary>
    [GameDataTheory]
    [InlineData("s8-3-vorlauf-a.TWS", "s8_71_e-wertung-1.png", "s8_72_e-save-dialog-1.png")]
    [InlineData("s8-4-vorlauf-b.TWS", "s8_78_e-wertung-2.png", "s8_79_e-save-dialog-2.png")]
    public void Status_and_save_dialog_of_block_E_match(string save, string status, string dialog)
    {
        var loaded = S8Pictures.Load(save);
        Assert.IsType<ScoreScreen>(loaded.First);
        S8Pictures.Assert(status, loaded.First, Centre, output);
        AssertDialog(dialog, loaded.First);
    }

    /// <summary>Block E: the shop of Player 1 after game 2 with 4000 dollars, Incinerator chosen and bought (s8_80 .. s8_82).</summary>
    [GameDataFact]
    public void Shop_of_block_E_matches_s8_80_to_s8_82()
    {
        var screen = S8Pictures.Press(S8Pictures.Load("s8-4-vorlauf-b.TWS").First, BiosKey.Enter)!;
        Assert.IsType<ShopScreen>(screen);
        S7Pictures.AssertMenu("s8_80_e-einkauf.png", S8Pictures.Pixels(screen), ((ShopScreen)screen).Dac.ToArray(), null, output);
        screen = S8Pictures.Press(screen, BiosKey.Space)!;
        S7Pictures.AssertMenu("s8_81_e-einkauf-auswahl.png", S8Pictures.Pixels(screen), ((ShopScreen)screen).Dac.ToArray(), null, output);
        screen = S8Pictures.Press(screen, StatisticProbeTests.Key("P"))!;
        S7Pictures.AssertMenu("s8_82_e-einkauf-gekauft.png", S8Pictures.Pixels(screen), ((ShopScreen)screen).Dac.ToArray(), null, output);
    }

    /// <summary>
    /// Block B: the single status after game 2 (s8_35), the team status before S (s8_36) and the dialog (s8_37, GAME2) from
    /// s8-2-teams (saved at the team status: loading shows the single status first, Enter the team status), loaded as GAME2,
    /// the name the recording proposed.
    /// </summary>
    [GameDataFact]
    public void Status_screens_of_block_B_match_s8_35_to_s8_37()
    {
        var loaded = S8Pictures.Load("s8-2-teams.TWS", "GAME2");
        S8Pictures.Assert("s8_35_b-wertung-2.png", loaded.First, Centre, output);
        var team = S8Pictures.Press(loaded.First, BiosKey.Enter)!;
        Assert.IsType<ScoreTeamScreen>(team);
        S8Pictures.Assert("s8_36_b-teamwertung-2.png", team, Centre, output);
        AssertDialog("s8_37_b-save-dialog.png", team);
    }

    /// <summary>Block D1: the status of s7-1-ton after loading ("1 Game Played out of 10", s8_45).</summary>
    [GameDataFact]
    public void Status_of_s7_1_ton_matches_s8_45() =>
        S8Pictures.Assert("s8_45_d1-wertung-geladen.png", S8Pictures.Load("s7-1-ton.TWS", "BOSS").First, Centre, output);
}
