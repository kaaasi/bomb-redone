using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Screens of the game sequence against a test double of the round.</summary>
public sealed class ScoreBattleFlowTests
{
    private sealed class DoubleRound : IBattleRound
    {
        public int Play(BattleRecords records, int game)
        {
            // Player 2 wins every round with 6000 points, so it shops; the others stay below the cheapest item.
            var winner = records.InOrder.Single(r => r.Name == "Player 2");
            foreach (var r in records.InOrder)
                r.Alive = r == winner;
            winner.Account.Score += 6000;
            return winner.Team;
        }
    }

    private static (ScoreBattleFlow Flow, BattleSequence Battle, List<string> Log) Flow(int games, bool teamPlay,
        Func<BattlePlayer, (int, int, int)>? color = null)
    {
        var records = new BattleRecords(Enumerable.Range(1, 3).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null,
                teamPlay ? 1 + (i % 2) : i)));
        var battle = new BattleSequence(records, games, teamPlay, new TurboPascalRandom(0x12345678), new DoubleRound(),
            ItemCatalog.Original);
        var log = new List<string>();
        var flow = new ScoreBattleFlow(ShopScreenTests.Fonts, battle, ItemCatalog.Original, false, color ?? (_ => (63, 0, 0)),
            t => $"Team {t}", () =>
            {
                log.Add("finished");
                return null;
            });
        return (flow, battle, log);
    }

    private static IScreen? Press(IScreen screen, ushort key) =>
        screen.Update(TimeSpan.FromMilliseconds(15), new ScreenInput(KeyPressed: true) { Keys = [key] });

    [Fact]
    public void Rating_shop_of_the_winner_and_next_round_until_the_end()
    {
        var (flow, battle, log) = Flow(2, teamPlay: false);
        var kinds = new List<string>();

        var screen = flow.Start();
        while (screen is not null)
        {
            kinds.Add($"{screen.GetType().Name} {battle.Game}");
            screen = Press(screen, screen is ShopScreen ? BiosKey.Escape : BiosKey.Enter);
        }

        Assert.Equal(["ScoreScreen 1", "ShopScreen 1", "ScoreScreen 2"], kinds);
        Assert.Equal(["finished"], log);
        Assert.Equal(BattleStepKind.Finished, battle.Current.Kind);
        Assert.Equal(1, battle.Records.NumberOf(battle.Records.InOrder.Single(r => r.Name == "Player 2")));
    }

    [Fact]
    public void The_shop_colours_the_name_with_entry_nineteen_plus_the_record_not_the_account()
    {
        // Player 2 (account 2) wins and is sorted onto record 1 by the rating, so the shop uses DAC entry 19 + 1 (#151).
        var (flow, battle, _) = Flow(2, teamPlay: false, r => r.Name == "Player 2" ? (10, 20, 30) : (40, 50, 60));

        var screen = flow.Start();
        Assert.IsType<ScoreScreen>(screen);
        var shop = Assert.IsType<ShopScreen>(Press(screen!, BiosKey.Enter));
        Assert.Equal(1, battle.Current.Record);
        Assert.Equal(2, shop.Shop.Account.Number);

        // The rating left entry 19 + 2 with the colour of record 2; the shop must not overwrite it with Player 2.
        Assert.Equal(new byte[] { 10, 20, 30 }, shop.Dac.Slice((ShopScreen.PlayerColorBase + 1) * 3, 3).ToArray());
        Assert.NotEqual(new byte[] { 10, 20, 30 }, shop.Dac.Slice((ShopScreen.PlayerColorBase + 2) * 3, 3).ToArray());
    }

    [Fact]
    public void Team_play_shows_the_team_status_screen_after_the_status_screen()
    {
        var (flow, battle, _) = Flow(1, teamPlay: true);

        var screen = flow.Start();
        Assert.IsType<ScoreScreen>(screen);
        screen = Press(screen!, BiosKey.Enter);
        Assert.IsType<ScoreTeamScreen>(screen);
        Assert.Null(Press(screen!, BiosKey.Enter));
        Assert.Equal(BattleStepKind.Finished, battle.Current.Kind);
    }

    [Fact]
    public void A_digit_opens_the_statistics_of_the_line_and_a_key_returns_to_the_status_screen()
    {
        var (flow, battle, _) = Flow(2, teamPlay: false);
        var rating = flow.Start();
        var before = ((ScoreScreen)rating!).Screen.Pixels.ToArray();

        var statistic = Press(rating, 0x0332); // '2'
        Assert.IsType<StatisticScreen>(statistic);
        Assert.NotEqual(before, ((ScoreScreen)rating).Screen.Pixels);
        // [ORIGINAL] O3:2B8A–2BB2: the key ends the statistics, it does not reach the status screen (buffer emptied).
        Assert.Same(rating, Press(statistic!, BiosKey.Enter));
        Assert.Equal(before, ((ScoreScreen)rating).Screen.Pixels);
        Assert.Equal(BattleStepKind.Rating, battle.Current.Kind);
    }

    [Fact]
    public void A_digit_opens_the_statistics_of_a_team_and_a_key_returns_to_the_team_status_screen()
    {
        var (flow, _, _) = Flow(1, teamPlay: true);
        var team = Press(flow.Start()!, BiosKey.Enter);
        Assert.IsType<ScoreTeamScreen>(team);

        var statistic = Press(team!, 0x0231); // '1'
        Assert.IsType<StatisticScreen>(statistic);
        Assert.Same(team, Press(statistic!, BiosKey.Space));
    }

    [Fact]
    public void Add_opens_the_dialog_raises_the_games_and_returns_to_the_status_screen()
    {
        var (flow, battle, kinds) = Flow(1, teamPlay: false);

        var screen = flow.Start();
        var dialog = Press(screen!, 0x1E61); // 'a'
        Assert.IsType<StatisticAddDialog>(dialog);
        Assert.Same(dialog, Press(dialog!, 0x0332)); // '2'
        Assert.Same(screen, Press(dialog!, BiosKey.Escape)); // Esc takes the number too (statistik.md ST8)

        Assert.Equal(3, battle.Games);
        Assert.Equal(3, ((ScoreScreen)screen!).GamesTotal);
        Assert.Equal(BattleStepKind.Rating, battle.Current.Kind);
        // The battle goes on: the shop of the winner and game 2.
        Assert.NotNull(Press(screen!, BiosKey.Enter));
        Assert.DoesNotContain("finished", kinds);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void After_the_last_game_with_all_computers_the_team_status_screen_has_buttons_unless_add_was_used(bool add,
        bool buttons)
    {
        var records = new BattleRecords(Enumerable.Range(1, 4).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Computer, null, 1 + (i % 2))));
        var battle = new BattleSequence(records, 1, true, new TurboPascalRandom(0x12345678), new DoubleRound(),
            ItemCatalog.Original);
        var flow = new ScoreBattleFlow(ShopScreenTests.Fonts, battle, ItemCatalog.Original, true, _ => (63, 0, 0),
            t => $"Team {t}", () => null);

        var rating = flow.Start()!;
        if (add)
        {
            var dialog = Press(rating, 0x1E61);
            Assert.Same(rating, Press(Press(dialog!, 0x0231)!, BiosKey.Enter)); // '1', Enter
        }

        var team = Press(rating, BiosKey.Enter);
        Assert.IsType<ScoreTeamScreen>(team);
        // [ORIGINAL] statistik.md ST11 (probe cases 17, 18): with buttons the team status screen waits for a key, without it
        // continues after 5 s.
        var after = team!.Update(TimeSpan.FromSeconds(6), ScreenInput.None);
        Assert.Equal(buttons, ReferenceEquals(after, team));
    }
    private static (ScoreBattleFlow Flow, BattleSequence Battle, MemorySaveStorage Files) SavingFlow(int games)
    {
        var records = new BattleRecords(Enumerable.Range(1, 3).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        var files = new MemorySaveStorage();
        var image = SaveImage.ForBattle(records, new SaveGlobals { GamesToPlay = games }, new byte[SaveImage.TeamTableSize]);
        var battle = new BattleSequence(records, games, false, new TurboPascalRandom(0x12345678), new DoubleRound(),
            ItemCatalog.Original) { Saving = new SaveSession(files), Image = image };
        var flow = new ScoreBattleFlow(ShopScreenTests.Fonts, battle, ItemCatalog.Original, false, _ => (63, 0, 0),
            t => $"Team {t}", () => null);
        return (flow, battle, files);
    }

    [Fact]
    public void Save_on_the_status_screen_opens_the_dialog_and_S_writes_GAME1_before_the_shop()
    {
        var (flow, battle, files) = SavingFlow(2);

        var screen = flow.Start();
        var dialog = Assert.IsType<SaveDialog>(Press(screen!, BiosKey.Char('s')));
        Assert.Equal(BattleStepKind.SaveDialog, battle.Current.Kind);
        Assert.IsType<ShopScreen>(Press(dialog, BiosKey.Char('s')));
        Assert.Equal(["write:GAME1"], files.Log);
        var saved = SavedGame.Read(files.Read("GAME1"));
        Assert.Equal(1, saved.Globals.CurrentGame);
        Assert.Equal(2, saved.Globals.GamesToPlay);
    }

    [Fact]
    public void Save_and_Quit_ends_the_program_and_keeps_the_file()
    {
        var (flow, _, files) = SavingFlow(2);

        var dialog = Press(flow.Start()!, BiosKey.Char('S'));
        Assert.Null(Press(dialog!, BiosKey.Char('q')));
        Assert.Equal(["write:GAME1"], files.Log);
    }

    [Fact]
    public void Without_a_save_session_Save_continues_like_Continue()
    {
        var (flow, battle, _) = Flow(2, teamPlay: false);

        Assert.IsType<ShopScreen>(Press(flow.Start()!, BiosKey.Char('s')));
        Assert.Equal(BattleStepKind.Shop, battle.Current.Kind);
    }
}
