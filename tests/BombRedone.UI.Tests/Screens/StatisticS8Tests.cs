using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 8, blocks A and B (docs/analyse/bildvergleich-s8.md §4): statistics of a player (keys and mouse), the dialog
/// "# TO ADD:" and the statistics of a team, each at the status screen of the loaded saved game (s8-1-statistik,
/// s8-2-teams; "S" leaves the status screen at once, so the recording took the statistics after loading). Only the mouse
/// cursor of the recording (11 × 16 at its first pixel) is left out. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class StatisticS8Tests(ITestOutputHelper output)
{
    private static readonly (int, int) Centre = (160, 100);

    private static ushort Key(string name) => StatisticProbeTests.Key(name);

    [GameDataFact]
    public void Loaded_status_screen_matches_s8_08_and_the_one_before_saving_s8_06()
    {
        var a = S8Pictures.Load("s8-1-statistik.TWS");
        Assert.IsType<ScoreScreen>(a.First);
        S8Pictures.Assert("s8_08_a-wertung-geladen.png", a.First, Centre, output);
        // The saved game holds the status screen it was saved at (S leaves it at once, docs/analyse/speichern.md SP5).
        S8Pictures.Assert("s8_06_a-wertung-3.png", a.First, Centre, output);
    }

    [GameDataTheory]
    [InlineData("1", "s8_09_a-statistik-taste-1.png")]
    [InlineData("2", "s8_11_a-statistik-taste-2.png")]
    [InlineData("3", "s8_12_a-statistik-taste-3.png")]
    public void Statistics_by_key_match_the_pictures(string key, string picture)
    {
        var rating = S8Pictures.Load("s8-1-statistik.TWS").First;
        var statistic = S8Pictures.Press(rating, Key(key))!;
        Assert.IsType<StatisticScreen>(statistic);
        S8Pictures.Assert(picture, statistic, Centre, output);
        // Space closes the statistics, the status screen is as before (s8_10).
        var back = S8Pictures.Press(statistic, BiosKey.Space)!;
        Assert.Same(rating, back);
        S8Pictures.Assert("s8_10_a-statistik-zu.png", back, Centre, output);
    }

    /// <summary>
    /// A click on line n opens the statistics of line n; the cursor of the picture is where the button was pressed
    /// (ScoreScreen.Click, O3:6379: line n between y = top + 12 + 10n and + 10).
    /// </summary>
    [GameDataTheory]
    [InlineData(199, 95, "s8_13_a-statistik-maus-1.png", "s8_09_a-statistik-taste-1.png")]
    [InlineData(199, 105, "s8_14_a-statistik-maus-2.png", "s8_11_a-statistik-taste-2.png")]
    [InlineData(199, 114, "s8_15_a-statistik-maus-3.png", "s8_12_a-statistik-taste-3.png")]
    public void Statistics_by_mouse_match_the_pictures(int x, int y, string picture, string sameAsKey)
    {
        var rating = S8Pictures.Load("s8-1-statistik.TWS").First;
        var statistic = S8Pictures.Click(rating, x, y)!;
        Assert.IsType<StatisticScreen>(statistic);
        S8Pictures.Assert(picture, statistic, (x, y), output);
        S8Pictures.Assert(sameAsKey, statistic, Centre, output);
    }

    [GameDataFact]
    public void Team_status_screen_after_the_loaded_rating_matches_s8_38_and_s8_39()
    {
        var b = S8Pictures.Load("s8-2-teams.TWS");
        Assert.IsType<ScoreScreen>(b.First);
        S8Pictures.Assert("s8_38_b-wertung-geladen.png", b.First, Centre, output);
        var team = S8Pictures.Press(b.First, BiosKey.Enter)!;
        Assert.IsType<ScoreTeamScreen>(team);
        S8Pictures.Assert("s8_39_b-teamwertung-geladen.png", team, Centre, output);
    }

    [GameDataTheory]
    [InlineData("1", "s8_40_b-teamstatistik-1.png")]
    [InlineData("2", "s8_41_b-teamstatistik-2.png")]
    [InlineData("3", "s8_42_b-teamstatistik-3-leer.png")]
    [InlineData("4", "s8_43_b-teamstatistik-4-leer.png")]
    public void Team_statistics_match_the_pictures(string key, string picture)
    {
        var b = S8Pictures.Load("s8-2-teams.TWS");
        var team = S8Pictures.Press(b.First, BiosKey.Enter)!;
        var statistic = S8Pictures.Press(team, Key(key))!;
        Assert.IsType<StatisticScreen>(statistic);
        S8Pictures.Assert(picture, statistic, Centre, output);
        var back = S8Pictures.Press(statistic, BiosKey.Space)!;
        Assert.Same(team, back);
        S8Pictures.Assert("s8_44_b-teamwertung-danach.png", back, Centre, output);
    }

    /// <summary>
    /// The dialog "# TO ADD:" five times at the same status screen as recorded (A; 1 Enter; A, 5 Enter; A, Enter; A, 1 2 3
    /// Left Del Enter; A, 7 Esc): the dialog and the status screen after it with the new total (15 → 16 → 21 → 21 → 21 → 28). The dialog
    /// turns the mouse off (O3:626A), so its pictures have no cursor; the status screen shows it again where the clicks of
    /// s8_15 left it (199, 114).
    /// </summary>
    [GameDataFact]
    public void Add_dialog_matches_s8_16_to_s8_26()
    {
        var a = S8Pictures.Load("s8-1-statistik.TWS");
        var rating = a.First;
        var games = new List<int>();

        IScreen Step(IScreen screen, string[] keys, string before, string after, string? opened = null)
        {
            var dialog = S8Pictures.Press(screen, Key("A"))!;
            Assert.IsType<StatisticAddDialog>(dialog);
            if (opened is not null)
                S8Pictures.Assert(opened, dialog, null, output);
            foreach (var key in keys[..^1])
                dialog = S8Pictures.Press(dialog, Key(key))!;
            S8Pictures.Assert(before, dialog, null, output);
            var back = S8Pictures.Press(dialog, Key(keys[^1]))!;
            Assert.Same(screen, back);
            S8Pictures.Assert(after, back, (199, 114), output);
            games.Add(a.Battle.Games);
            return back;
        }

        rating = Step(rating, ["1", "Enter"], "s8_17_a-add-1.png", "s8_18_a-add-1-danach.png", "s8_16_a-add-leer.png");

        rating = Step(rating, ["5", "Enter"], "s8_19_a-add-5.png", "s8_20_a-add-5-danach.png");
        rating = Step(rating, ["Enter"], "s8_21_a-add-leer-2.png", "s8_22_a-add-leer-danach.png");
        rating = Step(rating, ["1", "2", "3", "Left", "Del", "Enter"], "s8_23_a-add-ungueltig.png", "s8_24_a-add-ungueltig-danach.png");
        Step(rating, ["7", "Esc"], "s8_25_a-add-7-vor-esc.png", "s8_26_a-add-esc-danach.png");
        Assert.Equal([16, 21, 21, 21, 28], games);
    }

    /// <summary>
    /// Finding of block A (issue #357): S leaves the status screen at once. The remake opens the dialog "SAVE GAME" (s8_07)
    /// instead of the status screen; after it the battle goes on (ScoreBattleFlow: Save continues like any other key,
    /// [ORIGINAL] O3:5AAF sets the flag and leaves the loop, docs/analyse/speichern.md SP5).
    /// </summary>
    [GameDataFact]
    public void S_leaves_the_status_screen_for_the_save_dialog_s8_07()
    {
        var a = S8Pictures.Load("s8-1-statistik.TWS");
        var dialog = S8Pictures.Press(a.First, Key("S"))!;
        Assert.IsType<SaveDialog>(dialog);
        S7Pictures.AssertMenu("s8_07_a-save-dialog.png", S8Pictures.Pixels(dialog), ((SaveDialog)dialog).Dac.ToArray(), Centre, output);
    }
}
