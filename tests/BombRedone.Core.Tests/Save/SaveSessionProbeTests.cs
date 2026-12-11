using System.Security.Cryptography;
using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.Core.Tests.Save;

/// <summary>
/// Dialog "SAVE GAME", autosave and the end of the battle against the probe (<see cref="SaveProbeData.FileCases"/>; the
/// inputs are those of CASES in tools/reverse-engineering/speichern.py, docs/analyse/speichern.md SP5–SP12).
/// </summary>
public sealed class SaveSessionProbeTests
{
    private const uint Seed = 0x12345678;

    private static byte[] Stand(string name) => File.ReadAllBytes(SaveImageOriginalTests.PathOf(name + ".TWS"));

    private static string Sha(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>Storage that logs every write with the SHA-256 of the bytes as written (the probe's format).</summary>
    private sealed class RecordingStorage : ISaveStorage
    {
        private readonly MemorySaveStorage _inner = new();

        public List<string> Operations { get; } = [];

        public IReadOnlyList<string> Names() => _inner.Names();

        public bool Exists(string name) => _inner.Exists(name);

        public byte[] Read(string name) => _inner.Read(name);

        public void Write(string name, byte[] data)
        {
            _inner.Write(name, data);
            Operations.Add($"write:{name.ToUpperInvariant()}.TWS:{Sha(data)}");
        }

        public void Delete(string name)
        {
            _inner.Delete(name);
            Operations.Add($"delete:{name.ToUpperInvariant()}.TWS");
        }

        public void Seed(string name, byte[] data) => _inner.Write(name, data);
    }

    public static TheoryData<int, string, string, string, string[]> DialogCases() => new()
    {
        { 25, "s5-1-grundfall", SaveSession.NoName, "GAME1=s5-2-dialog", ["S"] },
        { 26, "s5-1-grundfall", "GAME1", "GAME1=s5-2-dialog", ["S"] },
        { 27, "s5-1-grundfall", SaveSession.NoName, "", ["A", "C"] },
        { 28, "s5-1-grundfall", SaveSession.NoName, "", ["A", "A", "S"] },
        { 29, "s5-1-grundfall", SaveSession.NoName, "", ["N:XYZ", "S"] },
        { 30, "s6-3-computer", SaveSession.NoName, "GAME1=s5-1-grundfall,GAME2=s5-2-dialog", ["Q"] },
    };

    [GameDataTheory]
    [MemberData(nameof(DialogCases))]
    public void The_dialog_proposes_names_and_saves_like_the_probe(int @case, string stand, string name, string files,
        string[] keys)
    {
        var probe = SaveProbeData.FileCases.Single(c => c.Case == @case);
        var storage = new RecordingStorage();
        foreach (var f in files.Split(',', StringSplitOptions.RemoveEmptyEntries))
            storage.Seed(f.Split('=')[0], Stand(f.Split('=')[1]));
        var image = SaveImage.Load(SavedGame.Read(Stand(stand)), new TurboPascalRandom(Seed));
        var session = new SaveSession(storage) { Name = name };

        session.OpenDialog();
        foreach (var key in keys)
        {
            switch (key)
            {
                case "S" or "Q": session.Save(image); break;
                case "A": session.ToggleAutosave(); break;
                case "C": break;
                default: session.Rename(key[2..]); break;
            }
        }

        Assert.Equal(probe.Files, string.Join("|", storage.Operations));
        Assert.Equal(probe.Name, session.Name);
        Assert.Equal(probe.Autosave, session.Autosave);
    }

    /// <summary>
    /// Boss key (probe cases 31–34, SP13, SP14): Esc saves BOSS, Space returns without a file; with too little memory Space
    /// saves BOSS as well. The save name stays.
    /// </summary>
    [GameDataTheory]
    [InlineData(31, "s5-7-boss", true)]
    [InlineData(32, "s5-7-boss", false)]
    [InlineData(33, "s5-7-boss", true)]
    [InlineData(34, "s6-4-teams", true)]
    public void The_boss_key_saves_BOSS_like_the_probe(int @case, string stand, bool saves)
    {
        var probe = SaveProbeData.FileCases.Single(c => c.Case == @case);
        var storage = new RecordingStorage();
        var image = SaveImage.Load(SavedGame.Read(Stand(stand)), new TurboPascalRandom(Seed));
        var session = new SaveSession(storage);

        if (saves)
            session.SaveBoss(image);

        Assert.Equal(probe.Files, string.Join("|", storage.Operations));
        Assert.Equal(probe.Name, session.Name);
    }

    /// <summary>Test double of the round O4[0] as in the probe: only the result of the round, by name.</summary>
    private sealed class RoundDouble(params (int Winner, (string Name, bool Alive, int Score, int Wins)[] Players)[] rounds)
        : IBattleRound
    {
        private readonly Queue<(int Winner, (string Name, bool Alive, int Score, int Wins)[] Players)> _rounds = new(rounds);

        public int Play(BattleRecords records, int game)
        {
            var (winner, players) = _rounds.Dequeue();
            foreach (var (name, alive, score, wins) in players)
            {
                var p = records.InOrder.Single(r => r.Name == name);
                p.Alive = alive;
                p.Account.Score += score;
                p.Account.Wins += wins;
            }

            return winner;
        }
    }

    /// <remarks>
    /// Case 42 (#277): the winner of game 1 stands on place 2 after the shuffle and the records start with energy 50/60, so
    /// the autosave of game 1 holds the order before the sort (SP10) and that of game 2 the energy 100 of the rating (SP12).
    /// </remarks>
    [GameDataTheory]
    [InlineData(40)]
    [InlineData(41)]
    [InlineData(42)]
    public void Autosave_dialog_from_the_rating_and_the_end_of_the_battle_write_and_delete_like_the_probe(int @case)
    {
        var probe = SaveProbeData.FileCases.Single(c => c.Case == @case);
        var random = new TurboPascalRandom(Seed);
        var image = SaveImage.Load(SavedGame.Read(Stand("s5-1-grundfall")), random);
        image.Globals = image.Globals with { Game = 1, GamesToPlay = 2 };
        var storage = new RecordingStorage();
        var autosave = @case is 40 or 42;
        var session = new SaveSession(storage) { Name = autosave ? "GAME2" : SaveSession.NoName, Autosave = autosave };
        var round = @case == 42
            ? new RoundDouble((1, [("Player 1", true, 1500, 1)]), (2, [("Player 2", true, 2000, 1)]))
            : new RoundDouble((2, [("Player 2", true, 1500, 1)]), (1, [("Player 1", true, 2000, 1)]));
        if (@case == 42)
        {
            // The "set" of case 42: energy +21h of record 1 = 50, of record 2 = 60 (file order of the saved game).
            for (var i = 0; i < 2; i++)
            {
                var record = image.Records.InOrder[i];
                image.SetRoundFields(record, image.RoundFields(record) with { Energy = 50 + 10 * i });
            }
        }

        random.SetSeed(Seed);
        var battle = new BattleSequence(image.Records, 2, image.Globals.TeamPlay, random, round, ItemCatalog.Original,
            image.Globals.ComputersBuy) { Saving = session, Image = image };

        var step = battle.Start();
        var first = true;
        while (step.Kind != BattleStepKind.Finished)
        {
            if (step.Kind == BattleStepKind.Rating && @case == 41 && first)
            {
                first = false;
                battle.RequestSaveDialog();
            }
            else if (step.Kind == BattleStepKind.SaveDialog)
            {
                session.OpenDialog();
                session.Save(image);
            }

            step = battle.Continue();
        }

        Assert.Equal(probe.Files, string.Join("|", storage.Operations));
        Assert.Equal(probe.Name, session.Name);
    }
}
