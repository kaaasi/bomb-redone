using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.Core.Tests.Save;

/// <summary>
/// Loading the saved games of DOSBox sessions 3, 5 and 6 (reference repository <c>original/spielstaende/</c>, never in this
/// repository) against the probe <c>tools/reverse-engineering/speichern.py</c> (<see cref="SaveProbeData.Loads"/>): RandSeed
/// after the load, and saving right after the load gives the file again (abnahme speichern (2), analyse/speichern.md SP1–SP3).
/// </summary>
public sealed class SaveImageOriginalTests
{
    internal static string PathOf(string name)
    {
        var gamedata = new DirectoryInfo(TestGameData.Load().RootDirectory);
        var resolved = gamedata.ResolveLinkTarget(returnFinalTarget: true) as DirectoryInfo ?? gamedata;
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("BOMB_SPIELSTAENDE"),
            resolved.Parent is { } parent ? Path.Combine(parent.FullName, "spielstaende") : null,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "referenz", "original", "spielstaende"),
        };
        foreach (var dir in candidates.Where(d => !string.IsNullOrEmpty(d)))
        {
            var path = Path.Combine(dir!, name);
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException($"{name} not found (BOMB_SPIELSTAENDE, spielstaende next to gamedata, " +
            "~/referenz/original/spielstaende). Load it with tools/claude/fetch-reference.sh (without arguments).");
    }

    public static TheoryData<int> LoadCases()
    {
        var data = new TheoryData<int>();
        foreach (var c in SaveProbeData.Loads)
            data.Add(c.Case);
        return data;
    }

    [GameDataTheory]
    [MemberData(nameof(LoadCases))]
    public void Loading_draws_like_the_probe_and_saving_gives_the_file_again(int @case)
    {
        var probe = SaveProbeData.Loads.Single(c => c.Case == @case);
        var bytes = File.ReadAllBytes(PathOf(probe.File + ".TWS"));
        var random = new TurboPascalRandom(probe.SeedBefore);

        var image = SaveImage.Load(SavedGame.Read(bytes), random);

        Assert.Equal(probe.SeedAfter, random.Seed);
        Assert.True(probe.SavedEqual);
        Assert.Equal(bytes, image.ToBytes());
    }

    [GameDataFact]
    public void Loaded_records_carry_the_values_of_the_file()
    {
        var game = SavedGame.Load(PathOf("s6-3-computer.TWS"));
        var image = SaveImage.Load(game, new TurboPascalRandom(0x12345678));

        Assert.Equal(game.Players.Count, image.Records.Count);
        for (var i = 1; i <= image.Records.Count; i++)
        {
            var stored = game.Players[i - 1];
            var player = image.Records[i];
            Assert.Equal(stored.Record.Name, player.Name);
            Assert.Equal(stored.Record.Score, player.Account.Score);
            Assert.Equal(stored.Record.GamesWon, player.Account.Wins);
            Assert.Equal((PlayerControl)stored.Control, player.Control);
            if (stored.Intelligence is { } intel)
            {
                Assert.Equal(intel.Kind, (int)player.Computer!.Kind);
                Assert.Equal(intel.Choice, player.Computer.Decision);
                Assert.Equal(i, player.Computer.Player);
            }
            else
            {
                Assert.Null(player.Computer);
            }
        }

        Assert.Equal(1, image.Globals.Game);
        Assert.Equal(-38, image.Globals.WindValue);
    }
}
