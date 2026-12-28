namespace BombRedone.Desktop.Tests;

/// <summary>Tests that change the current folder and the folder of the program run alone.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ProcessFoldersCollection
{
    public const string Name = "ProcessFolders";
}

/// <summary>A theory with folders whose names hold a line break; Windows does not allow them.</summary>
public sealed class LineBreakTheoryAttribute : TheoryAttribute
{
    public LineBreakTheoryAttribute()
    {
        if (OperatingSystem.IsWindows())
            Skip = "Windows allows no line break in the name of a folder.";
    }
}

/// <summary>The report as the program sets it up: it knows the folders the paths in its messages begin with (#466).</summary>
[Collection(ProcessFoldersCollection.Name)]
public sealed class ErrorReportFoldersTests : IDisposable
{
    private const string BaseDirectoryKey = "APP_CONTEXT_BASE_DIRECTORY";

    private readonly string _root = Directory.CreateTempSubdirectory("bomb-folders-").FullName;
    private readonly string _current = Directory.GetCurrentDirectory();
    private readonly object? _base = AppContext.GetData(BaseDirectoryKey);

    /// <summary>Fixes the folder of the remake's own files before a test changes that of the program.</summary>
    public ErrorReportFoldersTests() => Assert.NotEmpty(UserData.Folder);

    public void Dispose()
    {
        Directory.SetCurrentDirectory(_current);
        AppContext.SetData(BaseDirectoryKey, _base);
        Directory.Delete(_root, recursive: true);
    }

    /// <summary>
    /// A line break in the folder of the replay, of the program or in the current one ends no path: neither in a message on
    /// the console, nor in that of an error, nor in its stack trace.
    /// </summary>
    [LineBreakTheory]
    [InlineData("replay")]
    [InlineData("program")]
    [InlineData("current")]
    public void The_program_knows_the_folders_of_its_messages(string known)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "Umbruch\nFiktiver Privat")).FullName;
        string[] args = ["--report"];
        if (known == "replay")
            args = [.. args, "--replay", Path.Combine(folder, "fehlend.bombrec")];
        else if (known == "program")
            AppContext.SetData(BaseDirectoryKey, folder + Path.DirectorySeparatorChar);
        else
        {
            Directory.SetCurrentDirectory(folder);
            folder = Directory.GetCurrentDirectory(); // without symbolic links
        }

        var own = Path.Combine(_root, UserData.FolderName);
        var report = ErrorReport.ForProgram(ProgramOptions.Parse(args), own, (_, _) => { });
        report.Errors.WriteLine($"Console: not in {folder}/gamedata");

        report.Crashed(new TracedException($"Message: not in {folder}/gamedata",
            $"   at A.B() in {folder}/src/C.cs:line 3\n   at A.C()"));

        var text = File.ReadAllText(Assert.Single(Directory.GetFiles(own)));
        Assert.DoesNotContain("Umbruch", text);
        Assert.DoesNotContain("Privat", text);
        var end = Environment.NewLine;
        Assert.Contains($"  Console: not in …{end}", text);
        Assert.Contains($"TracedException: Message: not in …{end}   at A.B() in C.cs:line 3{end}   at A.C(){end}", text);
    }

    /// <summary>No error about a file, whose message is treated differently.</summary>
    private sealed class TracedException(string message, string trace) : Exception(message)
    {
        public override string StackTrace => trace;
    }
}
