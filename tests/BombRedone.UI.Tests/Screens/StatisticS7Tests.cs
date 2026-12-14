using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Statistics of Player 1 in DOSBox session 7, block B (s7_20, after game 22): the status screen of the saved lead-in
/// (s7-2-schild-vorlauf, saved right after the picture) with the statistics of line 1 (docs/analyse/statistik.md ST2, ST3).
/// The mouse cursor of the recording at (160, 100) is left out. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class StatisticS7Tests(ITestOutputHelper output)
{
    [GameDataFact]
    public void Statistics_of_player_1_match_s7_20()
    {
        var image = S7Saves.Load("s7-2-schild-vorlauf.TWS");
        var records = image.Records.InOrder.ToList();
        var rating = new ScoreScreen(S7Pictures.Fonts(),
            [.. records.Select(r => new ScoreLine(r.Account, S7Pictures.Color(r.Account.Number)))], image.Globals.Game,
            image.Globals.GamesToPlay, buttons: true, (_, _, _) => null);
        var statistic = ScoreBattleFlow.PlayerStatistic(S7Pictures.Fonts(), rating, records, 1, image.Globals.Game, null,
            r => S7Pictures.Color(r.Account.Number), () => rating);

        S7Pictures.AssertMenu("s7_20_b-statistik-p1.png", rating.Screen.Pixels, statistic.Dac.ToArray(), (160, 100), output);
    }
}
