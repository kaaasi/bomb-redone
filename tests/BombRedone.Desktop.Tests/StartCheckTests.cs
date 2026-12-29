using System.Security.Cryptography;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// First screen of a program run (R7-D3 = A, R7-D5 = C): the game with matching original files, otherwise the message,
/// never a crash.
/// </summary>
public sealed class StartCheckTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-start-").FullName;
    private readonly StringWriter _errors = new();
    private int _flows;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private GameFlow CreateFlow(GameData data)
    {
        _flows++;
        return new GameFlow(() => data, () => new DateTime(2026, 12, 16, 12, 0, 0), () => new SoundRecorder(),
            () => new bool[Scancode.Count], _ => _folder, 'C', _errors);
    }

    [Fact]
    public void Version_is_that_of_the_release_and_in_the_window_title()
    {
        Assert.Equal("0.9.0", StartCheck.Version);
        Assert.Equal("Bomb Redone 0.9.0", StartCheck.WindowTitle);
        Assert.Equal("1.2.0", StartCheck.Format(new Version(1, 2)));
    }

    [Fact]
    public void Without_original_files_the_message_comes_and_a_key_ends_the_program()
    {
        var (flow, first) = StartCheck.Create(() => throw new DirectoryNotFoundException("none"), CreateFlow, _errors);

        Assert.Null(flow);
        Assert.Equal(0, _flows);
        var screen = Assert.IsType<MissingOriginalsScreen>(first);
        Assert.Contains("Tank Wars 3.2", _errors.ToString());
        var host = new ScreenHost(screen);
        host.Draw(new Surface());
        host.Update(TimeSpan.FromMilliseconds(16), ScreenInput.None);
        Assert.True(host.IsRunning);
        host.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Escape] });
        Assert.False(host.IsRunning);
    }

    /// <summary>#500: the message names the folder, although the search has found none.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Without_the_folder_or_BOMB_EXE_the_message_names_the_expected_folder(bool folderExists)
    {
        var expected = Path.Combine(_folder, GameData.FolderName);
        if (folderExists)
            File.WriteAllBytes(Path.Combine(Directory.CreateDirectory(expected).FullName, "BOMB.OVR"), [1]);

        var (flow, first) = StartCheck.Create(() => throw new DirectoryNotFoundException("none"), CreateFlow, _errors,
            expectedFolder: expected);

        Assert.Null(flow);
        var lines = Assert.IsType<MissingOriginalsScreen>(first).Lines.Select(l => l.Text).ToList();
        var start = lines.IndexOf("was found. Expected folder:") + 1;
        Assert.NotEqual(0, start);
        Assert.Equal(expected, string.Concat(lines.Skip(start).TakeWhile(l => l.Length > 0).Select(l => l[1..])));
    }

    /// <summary>The place docs/spielen.md names: next to the program.</summary>
    [Fact]
    public void The_expected_folder_is_next_to_the_program()
    {
        Assert.Equal(Path.Combine(AppContext.BaseDirectory, "gamedata"), GameData.ExpectedFolder);

        StartCheck.Create(() => throw new DirectoryNotFoundException("none"), CreateFlow, _errors);

        Assert.EndsWith("gamedata", _errors.ToString().ReplaceLineEndings("\n").Split("Expected folder:\n")[1].Split("\n\n")[0]
            .Replace("\n ", "", StringComparison.Ordinal), StringComparison.Ordinal);
    }

    [Fact]
    public void Synthetic_files_with_wrong_checksums_show_the_message_without_starting_the_game()
    {
        foreach (var name in GameDataCheck.RequiredFiles)
            File.WriteAllBytes(Path.Combine(_folder, name), [1, 2, 3]);

        var (flow, first) = StartCheck.Create(() => new GameData(_folder), CreateFlow, _errors);

        Assert.Null(flow);
        Assert.Equal(0, _flows);
        var screen = Assert.IsType<MissingOriginalsScreen>(first);
        Assert.Equal(4, screen.Lines.Count(l => l.Text.EndsWith("not Tank Wars 3.2", StringComparison.Ordinal)));
    }

    [Fact]
    public void A_wrong_reference_font_file_falls_back_to_the_substitute_font()
    {
        // P3-2: a file with the reference name but another checksum must not crash the start; the message still comes.
        var (flow, first) = StartCheck.Create(() => throw new DirectoryNotFoundException("none"), CreateFlow, _errors,
            loadFont: () => throw new FormatException("wrong font file"));

        Assert.Null(flow);
        var screen = Assert.IsType<MissingOriginalsScreen>(first);
        Assert.Contains("Tank Wars 3.2", screen.PlainText);
        Assert.Contains("Tank Wars 3.2", _errors.ToString());
    }

    [Fact]
    public void Matching_files_start_the_game()
    {
        var expected = new Dictionary<string, string>();
        foreach (var name in GameDataCheck.RequiredFiles)
        {
            byte[] bytes = [(byte)name.Length, 7];
            File.WriteAllBytes(Path.Combine(_folder, name), bytes);
            expected[name] = Convert.ToHexStringLower(SHA256.HashData(bytes));
        }

        var (flow, first) = StartCheck.Create(() => new GameData(_folder), CreateFlow, _errors, expected);

        Assert.NotNull(flow);
        Assert.Same(flow.KeyHelp, first);
        Assert.Equal(1, _flows);
    }

    [GameDataFact]
    public void Original_files_start_the_game()
    {
        var data = TestGameData.Load();

        var (flow, first) = StartCheck.Create(() => data, CreateFlow, _errors);

        Assert.NotNull(flow);
        Assert.Same(flow.KeyHelp, first);
        Assert.DoesNotContain("Tank Wars 3.2", _errors.ToString());
    }
}
