using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Formats;

namespace BombRedone.Core.Tests.Save;

/// <summary>Save name, proposal and storage without original data (docs/analyse/speichern.md SP5, SP6, SP11).</summary>
public sealed class SaveSessionTests
{
    [Fact]
    public void The_proposal_is_the_first_free_game_number_only_without_a_name()
    {
        var storage = new MemorySaveStorage();
        storage.Write("GAME1", [1]);
        storage.Write("game3", [3]);
        var session = new SaveSession(storage);

        Assert.Equal("GAME2", session.OpenDialog());
        storage.Write("GAME2", [2]);
        Assert.Equal("GAME2", session.OpenDialog());
    }

    [Fact]
    public void Names_are_upper_case_and_at_most_eight_characters()
    {
        var session = new SaveSession(new MemorySaveStorage());

        session.Rename("schlacht12");

        Assert.Equal("SCHLACHT", session.Name);
        session.Rename("ga me  ");
        Assert.Equal("GA ME", session.Name);
        session.Rename("  ");
        Assert.Equal("", session.Name);
        Assert.Throws<ArgumentException>(() => session.Rename("game_1"));
    }

    [Fact]
    public void The_end_of_the_battle_deletes_the_file_of_the_name_unless_it_is_the_placeholder()
    {
        var storage = new MemorySaveStorage();
        storage.Write("GAME1", [1]);
        var session = new SaveSession(storage);

        session.EndOfBattle();
        Assert.True(storage.Exists("GAME1"));

        session.Name = "GAME1";
        session.EndOfBattle();
        Assert.False(storage.Exists("GAME1"));
        Assert.Equal(["write:GAME1", "delete:GAME1"], storage.Log);
    }

    [Fact]
    public void Reset_restores_the_state_of_the_main_menu()
    {
        var session = new SaveSession(new MemorySaveStorage()) { Name = "X", Autosave = true };

        session.Reset();

        Assert.Equal((SaveSession.NoName, false), (session.Name, session.Autosave));
    }

    private sealed class FixedRound(int winner, string winnerName) : IBattleRound
    {
        public int Play(BattleRecords records, int game)
        {
            var p = records.InOrder.Single(r => r.Name == winnerName);
            p.Account.Score += 1000;
            p.Account.Wins++;
            return winner;
        }
    }

    private static (BattleSequence Battle, MemorySaveStorage Storage, SaveSession Session) Battle(bool teamPlay, int games)
    {
        var players = Enumerable.Range(1, 3).Select(n =>
            new BattlePlayer(new PlayerAccount(n, "P" + n), PlayerControl.Keyboard, null, teamPlay ? 1 + n % 2 : n)).ToArray();
        var records = new BattleRecords(players);
        var storage = new MemorySaveStorage();
        var session = new SaveSession(storage) { Name = "AUTO", Autosave = true };
        var image = SaveImage.ForBattle(records, new SaveGlobals { TeamPlay = teamPlay, GamesToPlay = games },
            new byte[SaveImage.TeamTableSize]);
        var battle = new BattleSequence(records, games, teamPlay, new TurboPascalRandom(5), new FixedRound(0, "P3"),
            ItemCatalog.Original) { Saving = session, Image = image };
        return (battle, storage, session);
    }

    [Fact]
    public void The_autosave_holds_the_records_before_the_sort_of_the_rating_and_the_end_deletes_it()
    {
        var (battle, storage, _) = Battle(teamPlay: false, games: 1);
        var step = battle.Start();
        var saved = SavedGame.Read(storage.Read("AUTO"));
        string[] order = [.. saved.Players.Select(p => p.Record.Name)];
        Assert.Equal(BattleStepKind.Rating, step.Kind);
        Assert.Equal("P3", battle.Records[1].Name);
        Assert.Equal(1, saved.Globals.CurrentGame);
        while (step.Kind != BattleStepKind.Finished)
            step = battle.Continue();

        Assert.NotEqual("P3", order[0]);
        Assert.Equal(["write:AUTO", "delete:AUTO"], storage.Log);
        Assert.False(storage.Exists("AUTO"));
    }

    [Fact]
    public void Save_on_a_rating_opens_the_dialog_after_it_once()
    {
        var (battle, _, _) = Battle(teamPlay: true, games: 2);
        var kinds = new List<BattleStepKind>();

        var step = battle.Start();
        battle.RequestSaveDialog();
        while (step.Kind != BattleStepKind.Wipe)
        {
            kinds.Add(step.Kind);
            step = battle.Continue();
            if (step.Kind == BattleStepKind.TeamRating && kinds.Count == 2)
                battle.RequestSaveDialog();
        }

        // No shop: nobody has money left over (BattleRecords.ShopVisits).
        Assert.Equal([BattleStepKind.Rating, BattleStepKind.SaveDialog, BattleStepKind.TeamRating, BattleStepKind.SaveDialog],
            kinds);
        Assert.Throws<InvalidOperationException>(battle.RequestSaveDialog);
    }

    [Fact]
    public void The_rating_sets_the_energy_of_every_record_to_100()
    {
        var (battle, _, _) = Battle(teamPlay: false, games: 1);
        battle.Image!.SetRoundFields(battle.Records[1], new SaveRoundFields(1, 2, 3, 4, 1, 37, 5));

        battle.Start();

        Assert.All(battle.Records.InOrder, p => Assert.Equal(100, battle.Image.RoundFields(p).Energy));
    }

    [Fact]
    public void A_loaded_battle_resumes_at_the_rating_without_shuffle_and_round()
    {
        var (battle, storage, session) = Battle(teamPlay: false, games: 3);
        session.Autosave = false;
        battle.Image!.Globals = battle.Image.Globals with { Game = 2, GamesToPlay = 3 };
        var bytes = battle.Image.ToBytes();
        storage.Write("GAME7", bytes);
        var random = new TurboPascalRandom(99);
        var loaded = new SaveSession(storage).Load("GAME7", random);
        var resumed = BattleSequence.FromSave(loaded, session, random, new FixedRound(0, "P1"), ItemCatalog.Original);

        var step = resumed.Resume();

        Assert.Equal(new BattleStep(BattleStepKind.Rating, 2), step);
        Assert.Equal(99u, random.Seed);
        Assert.Equal(3, resumed.Games);
        Assert.Throws<InvalidOperationException>(() => resumed.Resume());
    }

    public static TheoryData<string> ReadFailures => ["missing", "locked", "denied"];

    [Theory]
    [MemberData(nameof(ReadFailures))]
    public void A_file_that_cannot_be_read_any_more_is_a_save_read_failure(string failure)
    {
        // docs/analyse/speichern.md SP15, decision R4-B4: listed, but gone or locked when read.
        var storage = new FailingReadStorage(failure switch
        {
            "missing" => new FileNotFoundException("GAME1.TWS"),
            "locked" => new IOException("locked"),
            _ => new UnauthorizedAccessException("denied"),
        });
        var session = new SaveSession(storage);

        var e = Assert.Throws<SaveReadException>(() => session.Load("game1", new TurboPascalRandom(1)));

        Assert.Equal("GAME1", e.Name);
        Assert.NotNull(e.InnerException);
        Assert.Equal("GAME1", session.Name);
    }

    [Fact]
    public void A_missing_file_in_memory_is_a_save_read_failure_and_a_wrong_header_stays_a_format_error()
    {
        var storage = new MemorySaveStorage();
        storage.Write("BAD", new byte[2000]);
        var session = new SaveSession(storage);

        Assert.Throws<SaveReadException>(() => session.Load("GONE", new TurboPascalRandom(1)));
        Assert.Throws<SavedGameException>(() => session.Load("BAD", new TurboPascalRandom(1)));
    }

    private sealed class FailingReadStorage(Exception failure) : ISaveStorage
    {
        public IReadOnlyList<string> Names() => ["GAME1"];

        public bool Exists(string name) => true;

        public byte[] Read(string name) => throw failure;

        public void Write(string name, byte[] data) => throw new NotSupportedException();

        public void Delete(string name) => throw new NotSupportedException();
    }
}

