using BombRedone.Core.Numerics;
using BombRedone.Core.Save;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// <see cref="FolderSaveStorage"/> against a temporary folder (#302, step A): writing, reading, the list, names without
/// case like DOS, and the failures a load can meet (SP-R3: the file is gone between choosing and reading).
/// </summary>
public sealed class FolderSaveStorageTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-saves-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string FileIn(string name) => Path.Combine(_folder, name);

    [Fact]
    public void Write_creates_the_name_in_upper_case_with_TWS_and_Read_returns_the_bytes()
    {
        var storage = new FolderSaveStorage(_folder);

        storage.Write("game1", [1, 2, 3]);

        Assert.Equal(["GAME1.TWS"], Directory.GetFiles(_folder).Select(Path.GetFileName));
        Assert.Equal([1, 2, 3], File.ReadAllBytes(FileIn("GAME1.TWS")));
        Assert.Equal([1, 2, 3], storage.Read("Game1"));
    }

    [Fact]
    public void Names_lists_the_TWS_files_of_the_folder_without_extension_and_nothing_else()
    {
        File.WriteAllBytes(FileIn("BOSS.TWS"), [0]);
        File.WriteAllBytes(FileIn("game2.tws"), [0]);
        File.WriteAllBytes(FileIn("BOMB.CFG"), [0]);
        File.WriteAllBytes(FileIn("NOTE.TWS.TXT"), [0]);
        Directory.CreateDirectory(FileIn("DIR.TWS"));

        var names = new FolderSaveStorage(_folder).Names();

        Assert.Equal(["BOSS", "game2"], names.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void An_empty_folder_has_no_names()
    {
        var storage = new FolderSaveStorage(_folder);

        Assert.Empty(storage.Names());
        Assert.Empty(new SaveSession(storage).LoadChoices());
    }

    [Fact]
    public void Names_are_found_without_case_like_DOS()
    {
        File.WriteAllBytes(FileIn("game2.tws"), [7]);
        var storage = new FolderSaveStorage(_folder);

        Assert.True(storage.Exists("GAME2"));
        Assert.True(storage.Exists("Game2"));
        Assert.False(storage.Exists("GAME3"));
        Assert.Equal([7], storage.Read("GAME2"));
    }

    [Fact]
    public void Writing_an_existing_name_in_other_case_replaces_that_file()
    {
        File.WriteAllBytes(FileIn("game2.tws"), [7]);
        var storage = new FolderSaveStorage(_folder);

        storage.Write("GAME2", [8, 9]);

        Assert.Equal(["game2.tws"], Directory.GetFiles(_folder).Select(Path.GetFileName));
        Assert.Equal([8, 9], File.ReadAllBytes(FileIn("game2.tws")));
    }

    [Fact]
    public void Delete_removes_the_file_and_a_missing_file_is_no_error()
    {
        File.WriteAllBytes(FileIn("boss.tws"), [0]);
        File.WriteAllBytes(FileIn("BOMB.CFG"), [0]);
        var storage = new FolderSaveStorage(_folder);

        storage.Delete("BOSS");
        storage.Delete("BOSS");
        storage.Delete("GAME1");

        Assert.Equal(["BOMB.CFG"], Directory.GetFiles(_folder).Select(Path.GetFileName));
    }

    [Fact]
    public void Reading_a_missing_file_throws_FileNotFoundException()
    {
        var e = Assert.Throws<FileNotFoundException>(() => new FolderSaveStorage(_folder).Read("GAME1"));
        Assert.Equal("GAME1.TWS", e.Message);
    }

    /// <summary>
    /// SP-R3: the load dialog listed the file, then it is gone before it is read. The storage throws an IOException,
    /// which <see cref="SaveSession.Load"/> turns into <see cref="SaveReadException"/> (decision R4-B4).
    /// </summary>
    [Fact]
    public void A_file_gone_between_listing_and_reading_becomes_a_SaveReadException()
    {
        File.WriteAllBytes(FileIn("GAME1.TWS"), [0]);
        var session = new SaveSession(new FolderSaveStorage(_folder));
        Assert.Equal(["GAME1"], session.LoadChoices());
        File.Delete(FileIn("GAME1.TWS"));

        var e = Assert.Throws<SaveReadException>(() => session.Load("GAME1", new TurboPascalRandom(1)));

        Assert.Equal("GAME1", e.Name);
        Assert.IsType<FileNotFoundException>(e.InnerException);
    }

    [Fact]
    public void A_missing_folder_throws_DirectoryNotFoundException_on_every_access()
    {
        var storage = new FolderSaveStorage(FileIn("gone"));

        Assert.Throws<DirectoryNotFoundException>(() => storage.Names());
        Assert.Throws<DirectoryNotFoundException>(() => storage.Exists("GAME1"));
        Assert.Throws<DirectoryNotFoundException>(() => storage.Read("GAME1"));
        Assert.Throws<DirectoryNotFoundException>(() => storage.Write("GAME1", [0]));
        Assert.Throws<DirectoryNotFoundException>(() => storage.Delete("GAME1"));
    }

    [Theory]
    [InlineData("SUB/GAME1")]
    [InlineData("GA\0ME")]
    public void A_name_with_a_folder_or_a_forbidden_character_is_refused(string name)
    {
        var storage = new FolderSaveStorage(_folder);

        Assert.Throws<ArgumentException>(() => storage.Exists(name));
        Assert.Throws<ArgumentException>(() => storage.Read(name));
        Assert.Throws<ArgumentException>(() => storage.Write(name, [0]));
        Assert.Throws<ArgumentException>(() => storage.Delete(name));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }

    [Fact]
    public void Null_and_empty_arguments_are_refused()
    {
        var storage = new FolderSaveStorage(_folder);

        Assert.Throws<ArgumentNullException>(() => new FolderSaveStorage(null!));
        Assert.Throws<ArgumentException>(() => new FolderSaveStorage(""));
        Assert.Throws<ArgumentNullException>(() => storage.Exists(null!));
        Assert.Throws<ArgumentNullException>(() => storage.Write("GAME1", null!));
    }

    /// <summary>A save written through <see cref="SaveSession"/> goes to NAME.TWS and is offered by the load dialog.</summary>
    [Fact]
    public void Boss_save_and_named_save_land_in_the_folder_and_are_offered_sorted()
    {
        var session = new SaveSession(new FolderSaveStorage(_folder));
        File.WriteAllBytes(FileIn("game1.tws"), [0]);

        Assert.Equal("GAME2", session.OpenDialog());
        session.Storage.Write(session.Name, [1]);
        session.Storage.Write(SaveSession.BossName, [2]);

        Assert.Equal(["BOSS", "GAME1", "GAME2"], session.LoadChoices());
        Assert.Equal([1], File.ReadAllBytes(FileIn("GAME2.TWS")));
        Assert.Equal([2], File.ReadAllBytes(FileIn("BOSS.TWS")));
    }
}
