using System.Security.Cryptography;
using BombRedone.Tests.Support;

namespace BombRedone.Formats.Tests;

/// <summary>
/// Start check of the original files (R7-D3 = A, R7-D5 = C): only BOMB.EXE, BOMB.OVR, BOMB1.RAW and BOMB2.RAW count.
/// Synthetic files stand in for the originals; their checksums replace those of release 3.2.
/// </summary>
public sealed class GameDataCheckTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("bomb-check-");

    public void Dispose() => _dir.Delete(recursive: true);

    private readonly Dictionary<string, string> _expected = [];

    /// <summary>Writes a synthetic stand-in and records its checksum as the expected one.</summary>
    private void Put(string name, byte content, string? fileName = null)
    {
        byte[] bytes = [content, 1, 2, 3];
        File.WriteAllBytes(Path.Combine(_dir.FullName, fileName ?? name), bytes);
        _expected[name] = Convert.ToHexStringLower(SHA256.HashData(bytes));
    }

    private void PutAll()
    {
        Put("BOMB.EXE", 10);
        Put("BOMB.OVR", 11);
        Put("BOMB1.RAW", 12);
        Put("BOMB2.RAW", 13);
    }

    private GameData Data => new(_dir.FullName);

    [Fact]
    public void Required_files_are_the_four_files_of_decision_R7_D5()
    {
        Assert.Equal(["BOMB.EXE", "BOMB.OVR", "BOMB1.RAW", "BOMB2.RAW"], GameDataCheck.RequiredFiles);
        Assert.Equal(GameDataCheck.RequiredFiles, GameDataCheck.RequiredSha256.Keys);
        Assert.All(GameDataCheck.RequiredSha256.Values, v => Assert.Matches("^[0-9a-f]{64}$", v));
        Assert.All(GameDataCheck.RequiredFiles, f => Assert.Contains(f, GameData.PackageFiles));
    }

    [Fact]
    public void Matching_files_pass()
    {
        PutAll();
        Assert.Empty(GameDataCheck.Verify(Data, _expected));
    }

    [Fact]
    public void Names_are_matched_ignoring_case()
    {
        PutAll();
        File.Move(Path.Combine(_dir.FullName, "BOMB.OVR"), Path.Combine(_dir.FullName, "bomb.ovr"));
        Assert.Empty(GameDataCheck.Verify(Data, _expected));
    }

    [Fact]
    public void A_missing_file_is_reported()
    {
        PutAll();
        File.Delete(Path.Combine(_dir.FullName, "BOMB2.RAW"));

        Assert.Equal([new GameDataProblem(GameDataProblemKind.FileMissing, "BOMB2.RAW")], GameDataCheck.Verify(Data, _expected));
    }

    [Fact]
    public void A_wrong_checksum_is_reported()
    {
        PutAll();
        File.WriteAllBytes(Path.Combine(_dir.FullName, "BOMB.OVR"), [99]);

        Assert.Equal([new GameDataProblem(GameDataProblemKind.ChecksumMismatch, "BOMB.OVR")],
            GameDataCheck.Verify(Data, _expected));
    }

    [Fact]
    public void Every_problem_is_reported_in_the_order_of_the_files()
    {
        Put("BOMB.EXE", 10);
        Put("BOMB.OVR", 11);
        Put("BOMB1.RAW", 12);
        _expected["BOMB2.RAW"] = new string('0', 64);
        File.WriteAllBytes(Path.Combine(_dir.FullName, "BOMB.EXE"), [7]);

        Assert.Equal(
            [
                new GameDataProblem(GameDataProblemKind.ChecksumMismatch, "BOMB.EXE"),
                new GameDataProblem(GameDataProblemKind.FileMissing, "BOMB2.RAW"),
            ],
            GameDataCheck.Verify(Data, _expected));
    }

    [Fact]
    public void Files_that_are_not_read_are_not_checked()
    {
        PutAll();
        // Missing: BOMB.DOC, BOMBCFG.EXE and the rest of the package; deviating: BOMB.TXT, BOMB.CFG and a saved game.
        File.WriteAllBytes(Path.Combine(_dir.FullName, "BOMB.TXT"), [1]);
        File.WriteAllBytes(Path.Combine(_dir.FullName, "BOMB.CFG"), [2]);
        File.WriteAllBytes(Path.Combine(_dir.FullName, "QWERTYUI.TWS"), [3]);

        Assert.Empty(GameDataCheck.Verify(Data, _expected));
        Assert.NotEmpty(Data.MissingPackageFiles());
    }

    [Fact]
    public void Synthetic_files_fail_against_the_checksums_of_release_3_2()
    {
        PutAll();

        var problems = GameDataCheck.Verify(Data);

        Assert.Equal(GameDataCheck.RequiredFiles, problems.Select(p => p.FileName));
        Assert.All(problems, p => Assert.Equal(GameDataProblemKind.ChecksumMismatch, p.Kind));
    }

    [Fact]
    public void A_missing_folder_becomes_a_problem_not_an_exception()
    {
        var result = GameDataCheck.Run(() => throw new DirectoryNotFoundException("none"));

        Assert.False(result.IsValid);
        Assert.Null(result.Data);
        Assert.Equal([new GameDataProblem(GameDataProblemKind.FolderMissing, GameData.FolderName)], result.Problems);
    }

    [Fact]
    public void Run_returns_the_located_data()
    {
        PutAll();

        var result = GameDataCheck.Run(() => Data, _expected);

        Assert.True(result.IsValid);
        Assert.Equal(_dir.FullName, result.Data!.RootDirectory);
    }

    [GameDataFact]
    public void Original_files_of_release_3_2_pass()
    {
        var data = TestGameData.Load();

        Assert.Empty(GameDataCheck.Verify(data));
        Assert.True(GameDataCheck.Run(() => data).IsValid);
    }
}
