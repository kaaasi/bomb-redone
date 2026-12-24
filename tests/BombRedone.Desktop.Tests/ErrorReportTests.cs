using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using BombRedone.Core.Save;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>A test that starts the program; on Windows its message box would wait for a click.</summary>
public sealed class ProcessFactAttribute : FactAttribute
{
    public ProcessFactAttribute()
    {
        if (OperatingSystem.IsWindows())
            Skip = "The message box of the program waits for a click.";
    }
}

/// <summary>The error report (E15) without a window.</summary>
public sealed class ErrorReportTests : IDisposable
{
    private static readonly DateTime Now = new(2026, 12, 24, 19, 5, 12);

    private readonly string _root = Directory.CreateTempSubdirectory("bomb-report-").FullName;
    private readonly StringWriter _console = new();
    private readonly List<(string Text, bool Crash)> _shown = [];

    private string Own => Path.Combine(_root, "BombRedone");

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private ErrorReport Report(string? folder = null, params string[] args) => new(folder ?? Own, args, _console,
        new PrivateText(["jan.kasper", "JK-RECHNER"]), () => Now, (text, crash) => _shown.Add((text, crash)));

    private string[] Reports(string? folder = null) =>
        Directory.Exists(folder ?? Own) ? Directory.GetFiles(folder ?? Own, "report-*") : [];

    private string OnlyReport(string? folder = null) => File.ReadAllText(Assert.Single(Reports(folder)));

    private void Put(string name)
    {
        Directory.CreateDirectory(Own);
        File.WriteAllText(Path.Combine(Own, name), name);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Defect(int depth, string message)
    {
        if (depth > 0)
            Defect(depth - 1, message);
        else
            throw new InvalidOperationException(message);
        GC.KeepAlive(message); // no tail call
    }

    private static Exception Thrown(int depth = 0, string message = "Simulated defect.")
    {
        try
        {
            Defect(depth, message);
        }
        catch (InvalidOperationException e)
        {
            return e;
        }

        throw new UnreachableException();
    }

    [Fact]
    public void A_crash_leaves_a_report_and_tells_where()
    {
        var report = Report();
        report.Graphics(() => "Test graphics");
        report.Sound("Test speaker");
        report.Errors.WriteLine("Keine Aufzeichnung: voll");

        report.Crashed(new TypeInitializationException("Outer", Thrown()));

        var text = OnlyReport();
        Assert.Equal("report-2026-12-24_190512.txt", Path.GetFileName(Reports()[0]));
        foreach (var part in new[]
                 {
                     "Absturz", "2026-12-24 19:05:12", RecordingHeader.CurrentBuild, RuntimeInformation.OSDescription,
                     "Test graphics", "Test speaker", "Aufzeichnung:   keine", "Hauptfaden", "Keine Aufzeichnung: voll",
                     "System.TypeInitializationException: ", "Verursacht durch: System.InvalidOperationException: Simulated defect.",
                     $"{nameof(ErrorReportTests)}.{nameof(Defect)}(", " in ErrorReportTests.cs:line ",
                 })
            Assert.Contains(part, text);
        var (message, crash) = Assert.Single(_shown);
        Assert.True(crash);
        Assert.Contains(Reports()[0], message);
        Assert.Contains(message, _console.ToString());
        Assert.StartsWith("Keine Aufzeichnung: voll", _console.ToString());
    }

    [Fact]
    public void An_error_on_another_thread_is_marked_and_does_not_touch_the_window()
    {
        var report = Report();
        var hidden = 0;
        report.HideWindow = () => hidden++;
        var thread = new Thread(() => report.Crashed(Thrown()));
        thread.Start();
        thread.Join();

        Assert.Contains("Hintergrundfaden", OnlyReport());
        Assert.Equal(0, hidden);
    }

    [Fact]
    public void Only_the_first_error_counts_and_the_window_is_hidden_before_the_message()
    {
        var order = new List<string>();
        ErrorReport? report = null;
        report = new ErrorReport(Own, [], _console, new PrivateText([]), () => Now, (_, _) =>
        {
            order.Add("message");
            // While the message waits, the window may still get events that fail.
            report!.Crashed(new InvalidOperationException("second"));
        });
        report.HideWindow = () => order.Add("hidden");

        report.Crashed(Thrown());

        Assert.Equal(["hidden", "message"], order);
        Assert.DoesNotContain("second", OnlyReport());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_run_without_a_crash_leaves_a_report_only_if_asked(bool asked)
    {
        var report = Report(null, asked ? ["--REPORT"] : ["report", "SKIP"]);
        report.Finished();

        Assert.Equal(asked ? 1 : 0, _shown.Count);
        if (!asked)
        {
            Assert.Empty(Reports());
            Assert.Equal("", _console.ToString());
            return;
        }

        Assert.False(_shown[0].Crash);
        Assert.Contains("Ende ohne Absturz", OnlyReport());
        Assert.DoesNotContain("Fehler:", OnlyReport());
    }

    /// <summary>The name comes from the program run itself, also with recordings of the same second lying there.</summary>
    [Fact]
    public void The_report_names_the_recording_of_the_run()
    {
        using var rig = new ReplayRig(withData: false);
        var report = Report(rig.Recordings);
        Directory.CreateDirectory(rig.Recordings);
        File.WriteAllText(Path.Combine(rig.Recordings, "2026-12-24_190512.bombrec"), "older");
        using (rig.Start(new UnsteadyOutput(1), now: report.Clock))
            report.Crashed(Thrown());

        Assert.Contains("Aufzeichnung:   2026-12-24_190512_2.bombrec" + Environment.NewLine, OnlyReport(rig.Recordings));
        Assert.Contains("2026-12-24_190512_2.bombrec", _shown[0].Text);
    }

    /// <summary>A defect in the middle of a battle: the report names the recording that replays it.</summary>
    [GameDataFact]
    public void A_defect_in_a_battle_is_reported_with_its_recording()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s6-3-computer");
        var report = Report(rig.Recordings);
        var player = new RandomPlayer(7) { Loads = true };
        using var run = rig.Start(new UnsteadyOutput(1) { FailAt = 60_000 }, player.Held, now: report.Clock);
        var recording = Path.GetFileName(rig.OnlyRecording);
        var error = Assert.Throws<InvalidOperationException>((Action)(() =>
        {
            for (var i = 1; ; i++)
            {
                run.Update(ReplayRig.Frame, player.Next(i, run.Flow!));
                run.Picture();
            }
        }));

        report.Crashed(error);

        var text = OnlyReport(rig.Recordings);
        Assert.Contains("Simulated defect.", text);
        Assert.Contains(nameof(UnsteadyOutput) + ".Note(", text);
        Assert.Contains(nameof(PlaybackLoop) + ".Update(", text);
        Assert.Contains(recording, text);
        Assert.DoesNotContain(rig.Game, text);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_replay_reports_only_if_asked(bool asked)
    {
        Put("2026-12-24_190000.bombrec");
        var path = @"C:\Users\jan.kasper\AppData\Local\BombRedone\2026-12-24_190000.bombrec";
        var report = Report(null, asked ? ["--replay", path, "--report"] : ["--replay", path]);
        report.Crashed(Thrown());

        Assert.Contains("Simulated defect.", _shown[0].Text);
        if (!asked)
        {
            Assert.Empty(Reports());
            Assert.Contains("--report", _shown[0].Text);
            return;
        }

        Assert.Contains("Wiedergabe von: 2026-12-24_190000.bombrec", OnlyReport());
    }

    [Fact]
    public void A_replay_deletes_no_report()
    {
        for (var i = 0; i < ReportFiles.Kept; i++)
            Put($"report-2026-12-01_1200{i:00}.txt");
        var before = Reports().Order().ToList();

        Report(null, "--replay", "x.bombrec", "--report").Crashed(Thrown());

        Assert.Equal(before, Reports().Order());
        Assert.Contains("Kein Fehlerprotokoll", _shown[0].Text);
    }

    [Fact]
    public void The_last_ten_stay_and_nothing_else_is_deleted()
    {
        for (var i = 0; i < 14; i++)
            Put($"report-2026-12-01_1200{i:00}.txt");
        string[] others = ["report-2026-12-01_120000 kept.txt", "my report-2026-12-01_120000.txt", "window.json",
            "window.json.77.tmp", .. Enumerable.Range(10, 12).Select(i => $"2026-11-01_1200{i}.bombrec")];
        foreach (var name in others)
            Put(name);

        Report().Crashed(Thrown());

        var left = Directory.GetFiles(Own).Select(f => Path.GetFileName(f)!).ToHashSet();
        Assert.Superset(others.ToHashSet(), left);
        left.ExceptWith(others);
        Assert.Equal([.. Enumerable.Range(5, 9).Select(i => $"report-2026-12-01_1200{i:00}.txt"), "report-2026-12-24_190512.txt"],
            left.Order(StringComparer.Ordinal));
    }

    [Fact]
    public void Recordings_and_window_settings_leave_the_reports_alone()
    {
        for (var i = 0; i < 10; i++)
        {
            Put($"report-2026-12-01_1200{i:00}.txt");
            Put($"2026-12-01_1200{i:00}.bombrec");
        }

        foreach (var file in Directory.GetFiles(Own))
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-9));

        RecordingFiles.Create(Own, Now).Dispose();
        new WindowMemory(Own, false, _console).Save();

        Assert.Equal(10, Reports().Length);
        Assert.Equal(10, Directory.GetFiles(Own, "*.bombrec").Length);
    }

    [Fact]
    public void Two_reports_of_one_second_both_stay()
    {
        Report().Crashed(Thrown());
        Report().Crashed(Thrown());
        Assert.Equal(["report-2026-12-24_190512.txt", "report-2026-12-24_190512_2.txt"],
            Reports().Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));
    }

    /// <summary>Endless recursion, huge messages and many of them: the parts that matter are still there.</summary>
    [Fact]
    public void A_report_stays_below_its_limit()
    {
        var report = Report();
        var huge = string.Concat(Enumerable.Repeat("äö 'ü' ", 40_000));
        for (var i = 0; i < 1_000; i++)
            report.Errors.WriteLine(huge);
        var errors = Enumerable.Range(0, 100).Select(_ => Thrown(1_500, huge));

        report.Crashed(new AggregateException("Many.", errors));

        Assert.InRange(new FileInfo(Assert.Single(Reports())).Length, 1, ReportFiles.MaxBytes);
        var text = OnlyReport();
        Assert.Contains("[900 weitere]", text);
        Assert.Contains("System.AggregateException", text);
        Assert.Contains("Aufrufe ausgelassen]", text);
    }

    [Fact]
    public void The_file_is_cut_between_characters()
    {
        var path = ReportFiles.Write(Own, Now, new string('€', ReportFiles.MaxBytes), mayDelete: true);
        Assert.InRange(new FileInfo(path).Length, ReportFiles.MaxBytes - 4, ReportFiles.MaxBytes);
        var text = File.ReadAllText(path, new UTF8Encoding(false, throwOnInvalidBytes: true));
        Assert.EndsWith("€" + Environment.NewLine + "[gekürzt]" + Environment.NewLine, text);
    }

    /// <summary>Nothing that fails in the report gets out, and the message still names the first error.</summary>
    [Fact]
    public void A_report_that_cannot_be_written_does_not_hide_the_error()
    {
        File.WriteAllText(Own, "a file where the folder should be");
        Report().Crashed(Thrown());
        Report(null, "--report").Finished();

        Assert.Contains("Simulated defect.", _shown[0].Text);
        Assert.All(_shown, s => Assert.Contains("Kein Fehlerprotokoll: ", s.Text));
    }

    [Fact]
    public void Failing_parts_leave_gaps_only()
    {
        var report = new ErrorReport(Own, [], new BrokenWriter(), new PrivateText([]), () => Now, (_, _) => throw new IOException());
        report.Graphics(() => throw new InvalidOperationException());
        report.HideWindow = () => throw new InvalidOperationException();

        report.Crashed(new BrokenException());

        Assert.Contains("Grafikgerät:    unbekannt", OnlyReport());
        Assert.Contains(typeof(BrokenException).FullName!, OnlyReport());
        new ErrorReport(null, [], _console, new PrivateText([]), () => Now, (text, _) => _shown.Add((text, true))).Crashed("no exception");
        Assert.Contains("Kein Fehlerprotokoll", _shown[0].Text);
    }

    private sealed class BrokenException : Exception
    {
        public override string Message => throw new InvalidOperationException();

        public override string StackTrace => throw new InvalidOperationException();
    }

    private sealed class BrokenWriter : TextWriter
    {
        public override Encoding Encoding => Encoding.UTF8;

        public override void WriteLine(string? value) => throw new IOException();
    }

    [Theory]
    [InlineData(@"Access to the path 'C:\Users\jan.kasper\AppData\Local\BombRedone\window.json' is denied.",
        @"Access to the path '…\window.json' is denied.")]
    [InlineData(@"Original data folder not found: C:\Users\Jan Kasper", "Original data folder not found: …")]
    [InlineData(@"Original file missing in D:\Spiele von Jan\gamedata: BOMB.EXE", @"Original file missing in …\gamedata: BOMB.EXE")]
    [InlineData(@"'C:\Users\Jan O'Brien\Desktop\a.dll' or", @"'…\a.dll' or")]
    [InlineData(@"\\JK-RECHNER\Users\Jan\x.txt", @"…\x.txt")]
    [InlineData(@"\\?\C:\Users\JANKAS~1\x.txt", @"…\x.txt")]
    [InlineData("C:/Users/Jan/x.txt", @"…\x.txt")]
    [InlineData("Could not find '/home/jan k/.local/x.txt'.", "Could not find '…/x.txt'.")]
    [InlineData("in /home/jan", "in …")]
    [InlineData("Jan.Kasper's Kopfhörer (jk-rechner)", "…'s Kopfhörer (…)")]
    [InlineData("Saved game JAN cannot be read: Could not find file 'C:\\x\\JAN.TWS'.",
        "Saved game … cannot be read: Could not find file '…\\….TWS'.")]
    [InlineData("BOMB.CFG version tag 0102030405 is not release 3.2 (0A0B).", "BOMB.CFG version tag … is not release 3.2 (0A0B).")]
    [InlineData("Player count 77 at offset 32 is outside 1..10.", "Player count … at offset 32 is outside 1..10.")]
    [InlineData("Intel(R) UHD Graphics 630/PCIe/SSE2", "Intel(R) UHD Graphics 630/PCIe/SSE2")]
    [InlineData("OpenAL Soft on Lautsprecher (Realtek(R) Audio)", "OpenAL Soft on Lautsprecher (Realtek(R) Audio)")]
    [InlineData("A tank at 8 / 16, 50/50 and/or C: none", "A tank at 8 / 16, 50/50 and/or C: none")]
    public void Private_parts_are_left_out(string text, string expected) =>
        Assert.Equal(expected, new PrivateText(["jan.kasper", "JK-RECHNER"]).Clean(text));

    /// <summary>The messages of the real readers; the save name and the values in the files stay out.</summary>
    [Fact]
    public void Contents_of_saved_games_and_configuration_are_left_out()
    {
        var text = new PrivateText([]);
        var config = Assert.Throws<GameConfigException>(() => GameConfig.Read([.. Enumerable.Repeat((byte)0xAB, 5_000)]));
        Assert.Contains("ABABABABAB", config.Message);
        Assert.DoesNotContain("ABABABABAB", text.CleanMessage(config, config.Message));

        var save = new SaveReadException("ANNA", new IOException("locked"));
        Assert.Equal("Saved game … cannot be read: locked", text.CleanMessage(save, save.Message));

        var key = Record.Exception(() => new Dictionary<string, int>()["Anna O'Neil"]);
        Assert.Equal("The given key … was not present in the dictionary.", text.CleanMessage(key!, key!.Message));

        var value = new ArgumentOutOfRangeException("money", 4711, "Too much.");
        Assert.DoesNotContain("4711", text.CleanMessage(value, value.Message));
        Assert.Contains("(Parameter 'money')", text.CleanMessage(value, value.Message));
        Assert.DoesNotContain("Anna", text.CleanLine("The replay deviates from the recording in update 7: X The given key 'Anna' was"));
    }

    /// <summary>The start check breaks the folder into lines, so that no part of it looks like a folder.</summary>
    [Fact]
    public void The_folder_in_the_message_of_the_start_check_is_left_out()
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "Users", "Jan Kasper mit einem sehr langen Namen", "gamedata")).FullName;
        var report = Report(null, "--report");
        var (flow, _) = StartCheck.Create(() => new GameData(folder), _ => throw new UnreachableException(), report.Errors);
        Assert.Null(flow);
        report.Finished();

        Assert.Contains("Folder:", _console.ToString());
        var text = OnlyReport();
        foreach (var part in new[] { "Jan", "Kasper", "sehr", "Namen", "bomb-report" })
            Assert.DoesNotContain(part, text);
        Assert.Contains("BOMB.EXE   missing", text);
        Assert.Contains("BOMB2.RAW  missing", text);
    }

    [Theory]
    [InlineData(@"   at BombRedone.Core.Jan.Run(String[] args) in C:\Users\Jan\src\Core\Jan.cs:line 12",
        "   at BombRedone.Core.Jan.Run(String[] args) in Jan.cs:line 12")]
    [InlineData("   at A.B() in /home/jan/a b/C.cs:line 3", "   at A.B() in C.cs:line 3")]
    [InlineData("   at A.B()", "   at A.B()")]
    [InlineData("Text of Jan", "Text of …")]
    public void Calls_keep_their_names_and_lose_their_folders(string line, string expected) =>
        Assert.Equal(expected, new PrivateText(["jan"]).CleanFrame(line));

    /// <summary>Everything of a real crash on this computer.</summary>
    [Fact]
    public void A_report_does_not_name_this_user_and_computer()
    {
        var report = new ErrorReport(Own, [], _console, PrivateText.OfThisComputer(), () => Now, (_, _) => { });
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        report.Errors.WriteLine($"{Environment.UserName} an {Environment.MachineName}: {profile}{Path.DirectorySeparatorChar}x.txt");
        report.Crashed(Thrown(message: $"Not in {_root}: {Environment.UserName}"));

        var text = OnlyReport();
        Assert.DoesNotContain(profile, text);
        Assert.DoesNotContain(_root, text);
        Assert.Contains("  … an …: …", text);
        Assert.Contains($": Not in …{Path.DirectorySeparatorChar}{Path.GetFileName(_root)}: …", text);
    }

    /// <summary>
    /// The real program without its window library, an error before there is a window: the report is there, and the runtime
    /// still prints the error and ends the program with the exit code of a crash.
    /// </summary>
    [ProcessFact]
    public void The_program_reports_an_error_before_its_window_and_still_crashes()
    {
        var program = Directory.CreateDirectory(Path.Combine(_root, "program")).FullName;
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "BombRedone*"))
        {
            if (Path.GetExtension(file) is ".dll" or ".pdb" || file.EndsWith("BombRedone.runtimeconfig.json", StringComparison.Ordinal))
                File.Copy(file, Path.Combine(program, Path.GetFileName(file)));
        }

        var data = Directory.CreateDirectory(Path.Combine(_root, "home", "Library", "Application Support")).FullName;
        var dotnet = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet"));
        var start = new ProcessStartInfo(dotnet, [Path.Combine(program, "BombRedone.dll")])
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = program,
        };
        start.Environment["XDG_DATA_HOME"] = data;
        start.Environment["HOME"] = Path.Combine(_root, "home");
        start.Environment["DOTNET_DbgEnableMiniDump"] = "0";
        using var process = Process.Start(start)!;
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = process.StandardError.ReadToEnd();
        Assert.True(process.WaitForExit(60_000));

        Assert.Equal(134, process.ExitCode); // SIGABRT, as without a report
        Assert.Equal("", output.Result);
        var own = Path.Combine(data, "BombRedone");
        var text = OnlyReport(own);
        Assert.Contains("System.IO.FileNotFoundException: ", text);
        Assert.Contains("MonoGame.Framework", text);
        Assert.Contains("Program.<Main>$(", text);
        Assert.Contains(Reports(own)[0], errors);
        Assert.Contains("Unhandled exception. System.IO.FileNotFoundException: ", errors);
    }
}
