using System.Security.Cryptography;
using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.Core.Tests.Save;

/// <summary>
/// Load from the main menu and the way back into the game sequence against the probe (<see cref="SaveProbeData.MenuLoads"/>,
/// <see cref="SaveProbeData.Resumes"/>, <see cref="SaveProbeData.FileCases"/>; docs/analyse/speichern.md SP3, SP4, SP8, SP9;
/// abnahme speichern (2), (3)).
/// </summary>
public sealed class LoadProbeTests
{
    private static byte[] Stand(string name) => File.ReadAllBytes(SaveImageOriginalTests.PathOf(name + ".TWS"));

    public static TheoryData<int> MenuCases()
    {
        var data = new TheoryData<int>();
        foreach (var c in SaveProbeData.MenuLoads)
            data.Add(c.Case);
        return data;
    }

    /// <summary>
    /// Main menu "L": the menu frame draws Random(2) (O2:3B96, runde.md §4), the load dialog takes the first name and the
    /// loader draws per computer; RandSeed and the save name at the entry of O3:7847 as in the probe.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(MenuCases))]
    public void Loading_from_the_main_menu_enters_the_game_sequence_with_the_seed_of_the_probe(int @case)
    {
        var probe = SaveProbeData.MenuLoads.Single(c => c.Case == @case);
        var storage = new MemorySaveStorage();
        storage.Write(probe.Name, Stand(probe.File));
        var session = new SaveSession(storage);
        var random = new TurboPascalRandom(probe.Seed);

        _ = random.Next(2);
        var image = session.Load(session.LoadChoices()[0], random);

        Assert.Equal(probe.EntrySeed, random.Seed);
        Assert.Equal(probe.Name, session.Name);
        Assert.False(session.Autosave);
        Assert.NotNull(image);
    }

    private sealed class CapturingRound : IBattleRound
    {
        public SaveImage? Image { get; set; }

        public uint Seed { get; private set; }

        public string Order { get; private set; } = "";

        public string RecordsSha { get; private set; } = "";

        public TurboPascalRandom? Random { get; set; }

        public int Play(BattleRecords records, int game)
        {
            Seed = Random!.Seed;
            Order = string.Join(",", records.InOrder.Select(r => r.Name));
            var bytes = records.InOrder.SelectMany((r, i) => Image!.RecordBytes(r, i + 1)).ToArray();
            RecordsSha = Convert.ToHexStringLower(SHA256.HashData(bytes));
            records[1].Alive = true;
            records[1].Account.Score += 1500;
            records[1].Account.Wins++;
            return 1;
        }
    }

    /// <summary>
    /// Case 35 (s5-5, game 14 of 15): rating of the saved game, shop (the computer buys by itself), then the shuffle of
    /// game 15: RandSeed, order and the bytes of all records at the round as in the probe.
    /// </summary>
    [GameDataFact]
    public void After_loading_the_next_round_starts_like_the_probe()
    {
        var probe = SaveProbeData.Resumes.Single();
        var storage = new MemorySaveStorage();
        storage.Write("GAME4", Stand(probe.File));
        var session = new SaveSession(storage);
        var random = new TurboPascalRandom(probe.Seed);
        _ = random.Next(2);
        var image = session.Load("GAME4", random);
        var round = new CapturingRound { Image = image, Random = random };
        var battle = BattleSequence.FromSave(image, session, random, round, ItemCatalog.Original);

        var steps = new List<(BattleStepKind, int)>();
        var step = battle.Resume();
        while (step.Kind != BattleStepKind.Finished)
        {
            steps.Add((step.Kind, step.Game));
            step = battle.Continue();
        }

        Assert.Equal((BattleStepKind.Rating, 14), steps[0]);
        Assert.Contains((BattleStepKind.Rating, 15), steps);
        Assert.Equal(probe.RoundSeed, round.Seed);
        Assert.Equal(probe.Order, round.Order);
        Assert.Equal(probe.RecordsSha, round.RecordsSha);
        // SP11: the end of the battle deletes the loaded file.
        Assert.False(storage.Exists("GAME4"));
    }

    [GameDataFact]
    public void The_load_dialog_offers_the_names_sorted_and_rejects_a_wrong_header()
    {
        var storage = new MemorySaveStorage();
        storage.Write("GAME2", Stand("s5-2-dialog"));
        storage.Write("GAME1", Stand("s5-1-grundfall"));
        storage.Write("BOSS", Stand("s5-7-boss"));
        var session = new SaveSession(storage);

        Assert.Equal(["BOSS", "GAME1", "GAME2"], session.LoadChoices());
        Assert.Equal("BOSS", SaveProbeData.FileCases.Single(c => c.Case == 18).Name);
        Assert.Equal("GAME2", SaveProbeData.FileCases.Single(c => c.Case == 20).Name);

        storage.Write("GAME3", "Kein Spielstand"u8.ToArray());
        var error = Assert.Throws<SavedGameException>(() => session.Load("GAME3", new TurboPascalRandom(1)));
        Assert.Equal(SavedGameError.InvalidHeader, error.Error);
        Assert.Equal(0, SaveProbeData.FileCases.Single(c => c.Case == 24).Halt);
        Assert.Empty(new SaveSession(new MemorySaveStorage()).LoadChoices());
    }
}
