using System.Runtime.Versioning;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>A test with a folder that this user must not write to; an administrator (root) writes everywhere.</summary>
public sealed class ReadOnlyFolderFactAttribute : FactAttribute
{
    public ReadOnlyFolderFactAttribute()
    {
        if (OperatingSystem.IsWindows() || Environment.IsPrivilegedProcess)
            Skip = "Needs a system with file modes and a user without administrator rights.";
    }
}

/// <summary>The folder of the remake's own files next to the program (R8-D4).</summary>
public sealed class UserDataTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 25, 12, 0, 0);

    private readonly string _root = Directory.CreateTempSubdirectory("bomb-userdata-").FullName;
    private readonly StringWriter _errors = new();
    private readonly List<string> _shown = [];

    private string Own => Path.Combine(_root, UserData.FolderName);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    [Fact]
    public void The_folder_lies_next_to_the_program()
    {
        Assert.Equal("userdata", Path.GetFileName(UserData.Folder));
        Assert.Equal(Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory), Path.GetDirectoryName(UserData.Folder));
    }

    /// <summary>Recording, settings and report of one run, each of which creates the folder if it is the first.</summary>
    [Fact]
    public void All_files_of_a_run_go_there()
    {
        WindowSettings();
        Assert.Equal([WindowMemory.FileName], Files());
        Directory.Delete(Own, recursive: true);
        Recording();
        Assert.Equal(["2026-12-25_120000.bombrec"], Files());
        Directory.Delete(Own, recursive: true);
        Report();
        Assert.Equal(["report-2026-12-25_120000.txt"], Files());

        Recording();
        WindowSettings();
        Assert.Equal(3, Files().Length);
        Assert.Equal([Own], Directory.GetFileSystemEntries(_root));
        Assert.Equal("", _errors.ToString().Replace(_shown[0] + Environment.NewLine, ""));
    }

    /// <summary>The folder of the game is protected (like C:\Program Files): the run goes on, only without these files.</summary>
    [ReadOnlyFolderFact]
    [UnsupportedOSPlatform("windows")]
    public void In_a_protected_folder_the_run_goes_on_without_the_files()
    {
        var mode = File.GetUnixFileMode(_root);
        File.SetUnixFileMode(_root, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        try
        {
            Recording();
            WindowSettings();
            Report();
        }
        finally
        {
            File.SetUnixFileMode(_root, mode);
        }

        Assert.Empty(Directory.GetFileSystemEntries(_root));
        Assert.Contains("Keine Aufzeichnung: ", _errors.ToString());
        Assert.Contains("Fenstereinstellungen nicht gespeichert: ", _errors.ToString());
        Assert.Contains("Kein Fehlerprotokoll: ", _shown[0]);
        Assert.Contains("Simulated defect.", _shown[0]);
        Assert.DoesNotContain(_root, _shown[0]);
    }

    private string[] Files() => [.. Directory.GetFiles(Own).Select(f => Path.GetFileName(f)).Order(StringComparer.Ordinal)];

    /// <summary>A run up to its first update.</summary>
    private void Recording()
    {
        using var rig = new ReplayRig(withData: false) { Recordings = Own };
        using var run = rig.Start(new UnsteadyOutput(1), clock: Now);
        run.Update(ReplayRig.Frame, ScreenInput.None);
        Assert.True(run.IsRunning);
        _errors.Write(rig.Errors);
    }

    private void WindowSettings()
    {
        var memory = new WindowMemory(Own, false, _errors);
        Assert.Same(Desktop.WindowSettings.Default, memory.Load([], 0));
        memory.Save();
    }

    private void Report() => new ErrorReport(Own, new ProgramOptions(), _errors, new PrivateText([]), () => Now,
        (text, _) => _shown.Add(text)).Crashed(new InvalidOperationException("Simulated defect."));
}
