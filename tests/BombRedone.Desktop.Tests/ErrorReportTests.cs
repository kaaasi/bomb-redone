using System.Diagnostics;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using System.Text;
using BombRedone.Core.Numerics;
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

    private string Own => Path.Combine(_root, UserData.FolderName);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    private ErrorReport Report(string? folder = null, params string[] args) => new(folder ?? Own,
        ProgramOptions.Parse(args), _console, new PrivateText(["jan.kasper", "JK-RECHNER"]), () => Now, (text, crash) => _shown.Add((text, crash)));

    private string[] Reports(string? folder = null) =>
        Directory.Exists(folder ?? Own) ? Directory.GetFiles(folder ?? Own, "report-*") : [];

    private string OnlyReport(string? folder = null) => File.ReadAllText(Assert.Single(Reports(folder)));

    private void Put(string name)
    {
        Directory.CreateDirectory(Own);
        File.WriteAllText(Path.Combine(Own, name), name);
    }

    /// <summary>Runs on a thread of its own, so that a report that waits for ever fails the test instead of stopping all.</summary>
    private static void WithinLimit(Action act)
    {
        Exception? failed = null;
        var thread = new Thread(() => failed = Record.Exception(act)) { IsBackground = true };
        thread.Start();
        Assert.True(thread.Join(TimeSpan.FromSeconds(30)), "The report does not come to an end.");
        if (failed is not null)
            ExceptionDispatchInfo.Throw(failed);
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
        Assert.Contains("Fehlerprotokoll: " + Path.Combine("userdata", "report-2026-12-24_190512.txt") + Environment.NewLine, message);
        Assert.Contains("neben BombRedone.exe", message);
        Assert.DoesNotContain(_root, message);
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
        WithinLimit(() =>
        {
            ErrorReport? report = null;
            report = new ErrorReport(Own, new ProgramOptions(), _console, new PrivateText([]), () => Now, (_, _) =>
            {
                order.Add("message");
                // While the message waits, the window may still get events that fail; once is enough to see what happens.
                if (order.Count(o => o == "message") == 1)
                    report!.Crashed(new InvalidOperationException("second"));
            });
            report.HideWindow = () => order.Add("hidden");
            report.Crashed(Thrown());
        });

        Assert.Equal(["hidden", "message"], order);
        Assert.DoesNotContain("second", OnlyReport());
    }

    /// <summary>
    /// The first handler that returns lets the runtime end the program, also while the message of the other one still shows.
    /// </summary>
    [Fact]
    public void A_second_thread_that_crashes_waits_for_the_message_of_the_first()
    {
        using var shows = new ManualResetEventSlim();
        using var closed = new ManualResetEventSlim();
        var report = new ErrorReport(Own, new ProgramOptions(), _console, new PrivateText([]), () => Now, (_, _) =>
        {
            shows.Set();
            closed.Wait(TimeSpan.FromSeconds(30));
        });
        var first = new Thread(() => report.Crashed(Thrown())) { IsBackground = true };
        var second = new Thread(() => report.Crashed(new InvalidOperationException("second"))) { IsBackground = true };
        first.Start();
        Assert.True(shows.Wait(TimeSpan.FromSeconds(30)));
        second.Start();
        var returned = second.Join(TimeSpan.FromMilliseconds(500));
        closed.Set();

        Assert.False(returned, "The second thread did not wait.");
        Assert.True(first.Join(TimeSpan.FromSeconds(30)));
        Assert.True(second.Join(TimeSpan.FromSeconds(30)));
        Assert.DoesNotContain("second", OnlyReport());
    }

    /// <summary>The main thread must not end the program with its own exit code while another thread crashes, nor after it.</summary>
    [Fact]
    public void The_end_of_the_program_does_not_overtake_a_crash()
    {
        var report = Report();
        report.Crashed(Thrown());
        var returned = false;
        var main = new Thread(() =>
        {
            try
            {
                report.Finished();
                returned = true;
            }
            catch (ThreadInterruptedException)
            {
                // The end of the test.
            }
        }) { IsBackground = true };
        main.Start();
        var ended = main.Join(TimeSpan.FromMilliseconds(500));
        main.Interrupt();

        Assert.True(main.Join(TimeSpan.FromSeconds(30)));
        Assert.False(ended || returned, "The end of the program did not wait.");
        Assert.Single(_shown);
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
        using (var run = rig.Start(new UnsteadyOutput(1), clock: Now))
        {
            // Another game of the same second.
            using var other = rig.Start(new UnsteadyOutput(1), clock: Now);
            report.Recording(run.RecordingName);
            report.Crashed(Thrown());
        }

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
        using var run = rig.Start(new UnsteadyOutput(1) { FailAt = 60_000 }, player.Held);
        var recording = Path.GetFileName(rig.OnlyRecording);
        report.Recording(run.RecordingName);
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
        // The runtime may inline any other method into its caller, so the calls are those of the error itself.
        Assert.Contains($"{nameof(UnsteadyOutput)}.{nameof(UnsteadyOutput.Fail)}(", text);
        var calls = error.StackTrace!.Split('\n', StringSplitOptions.TrimEntries);
        Assert.True(calls.Length > 1);
        Assert.Equal(calls.Select(WithoutFolder), text.Split('\n', StringSplitOptions.TrimEntries).Where(l => l.StartsWith("at ")));
        Assert.Contains(recording, text);
        Assert.DoesNotContain(rig.Game, text);
    }

    private static string WithoutFolder(string call)
    {
        var file = call.LastIndexOf(") in ", StringComparison.Ordinal) + ") in ".Length;
        return file < ") in ".Length ? call : call[..file] + call[(call.LastIndexOfAny(['/', '\\']) + 1)..];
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

    [Theory]
    [InlineData(@"C:\Users\Jan", "…")]
    [InlineData("/srv/Hans' Spiele/a b.bombrec", "a b.bombrec")]
    [InlineData("a.bombrec", "a.bombrec")]
    public void A_replay_is_named_without_its_folder(string path, string expected)
    {
        Report(null, "--replay", path, "--report").Finished();
        Assert.Contains("Wiedergabe von: " + expected + Environment.NewLine, OnlyReport());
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

        RecordingTests.CreateRecording(Own, Now);
        new WindowMemory(Own, false, _console).Save();

        Assert.Equal(10, Reports().Length);
        Assert.Equal(10, Directory.GetFiles(Own, "*.bombrec").Length);
    }

    /// <summary>#463 P3-2: after a clock that was fast the last ten reports stay, not the ten of the wrong time.</summary>
    [Fact]
    public void After_the_clock_was_set_back_the_new_reports_stay()
    {
        for (var i = 0; i < 10; i++)
            Put($"report-2099-01-01_1200{i:00}.txt");
        for (var i = 0; i < 3; i++)
            Report().Crashed(Thrown());

        Assert.Equal([.. Enumerable.Range(3, 7).Select(i => $"report-2099-01-01_1200{i:00}.txt"),
            "report-2099-01-01_120009_2.txt", "report-2099-01-01_120009_3.txt", "report-2099-01-01_120009_4.txt"],
            Reports().Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));
        Assert.Contains("Zeitpunkt:      2026-12-24 19:05:12", File.ReadAllText(Path.Combine(Own, "report-2099-01-01_120009_4.txt")));
    }

    /// <summary>#463 P3-3: a forgotten file name does not swallow the parameter for the report.</summary>
    [Fact]
    public void A_replay_without_a_file_is_reported_as_such()
    {
        Report(null, "--replay", "--report").Finished();
        Assert.Contains("Wiedergabe von: (keine Datei angegeben)" + Environment.NewLine, OnlyReport());
    }

    /// <summary>Ten later starts have deleted the recording of this run: the report does not name it.</summary>
    [Fact]
    public void A_recording_that_is_gone_is_not_named()
    {
        var report = Report();
        report.Recording("2026-12-24_190512.bombrec");
        report.Crashed(Thrown());
        Assert.Contains("Aufzeichnung:   keine", OnlyReport());
    }

    [Fact]
    public void Two_reports_of_one_second_both_stay()
    {
        Report().Crashed(Thrown());
        Report().Crashed(Thrown());
        Assert.Equal(["report-2026-12-24_190512.txt", "report-2026-12-24_190512_2.txt"],
            Reports().Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));
    }

    /// <summary>A disk that is full after some bytes: no fragment stays, and no older report is lost for it.</summary>
    [Fact]
    public void A_failed_write_leaves_the_files_as_they_were()
    {
        for (var i = 0; i < ReportFiles.Kept; i++)
            Put($"report-2026-12-01_1200{i:00}.txt");
        var before = Reports().Order().ToList();
        var opened = 0;

        for (var i = 0; i < 3; i++)
        {
            var error = Assert.Throws<IOException>(() => ReportFiles.Write(Own, Now, "text", mayDelete: true, path =>
            {
                opened++;
                return new FullDisk(path);
            }));
            Assert.Equal("No space left on device", error.Message);
        }

        Assert.Equal(3, opened);
        Assert.Equal(before, Reports().Order());
    }

    private sealed class FullDisk(string path) : FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 0)
    {
        public override void Write(ReadOnlySpan<byte> buffer)
        {
            base.Write(buffer[..3]);
            throw new IOException("No space left on device");
        }
    }

    /// <summary>Another game takes the name between the look into the folder and the creation of the file.</summary>
    [Fact]
    public void A_name_taken_at_the_same_moment_is_left_alone()
    {
        var path = ReportFiles.Write(Own, Now, "mine", mayDelete: true, name =>
        {
            if (!name.EndsWith("_3.txt", StringComparison.Ordinal))
                File.WriteAllText(name, ""); // the other game has not written yet
            return new FileStream(name, FileMode.CreateNew, FileAccess.Write);
        });

        Assert.Equal("report-2026-12-24_190512_3.txt", Path.GetFileName(path));
        Assert.Equal("mine", File.ReadAllText(path));
        Assert.Equal(3, Reports().Length);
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
        Assert.All(_shown, s => Assert.DoesNotContain(_root, s.Text));
    }

    [Fact]
    public void Failing_parts_leave_gaps_only()
    {
        var report = new ErrorReport(Own, new ProgramOptions(), new BrokenWriter(), new PrivateText([]), () => Now, (_, _) => throw new IOException());
        report.Graphics(() => throw new InvalidOperationException());
        report.HideWindow = () => throw new InvalidOperationException();

        report.Crashed(new BrokenException());

        Assert.Contains("Grafikgerät:    unbekannt", OnlyReport());
        Assert.Contains(typeof(BrokenException).FullName!, OnlyReport());
        Report().Crashed("no exception");
        Assert.Contains("Fehlerprotokoll: ", _shown[0].Text);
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
    [InlineData(@"Original data folder not found: D:\Jörg Müller", "Original data folder not found: …")]
    [InlineData(@"Original data folder not found: D:\Jörg Müller\", "Original data folder not found: …")]
    [InlineData("Original data folder not found: /Jörg Müller", "Original data folder not found: …")]
    [InlineData(@"Original file missing in D:\Spiele von Jan\gamedata: BOMB.EXE", "Original file missing in …: BOMB.EXE")]
    [InlineData("Original file missing in /srv/Jörg: Spiele: BOMB.EXE", "Original file missing in …: BOMB.EXE")]
    [InlineData(@"Access to the path 'D:\Jörg Müller' is denied.", "Access to the path '…' is denied.")]
    [InlineData(@"Access to the path 'D:\dr.müller' is denied.", "Access to the path '…' is denied.")]
    [InlineData("Could not find file '/srv/Hans' Spiele/fehlt.bombrec'.", "Could not find file '…/fehlt.bombrec'.")]
    [InlineData("Could not find file '/srv/'Hans' 'n' Franz'/fehlt.bombrec'.", "Could not find file '…/fehlt.bombrec'.")]
    [InlineData("Could not find file '/srv/Hans \"Jörg\" Müller/fehlt.bombrec'.", "Could not find file '…/fehlt.bombrec'.")]
    [InlineData("Access to the path '/srv/Hans' \"Spiele\"' is denied.", "Access to the path '…' is denied.")]
    [InlineData(@"D:\Hans' Spiele\gamedata\BOMB.EXE", @"…\BOMB.EXE")]
    [InlineData(@"'D:\Hans' Spiele\a b.dll' or 'E:\Franz' Spiele\c.dll' is missing", @"'…\a b.dll' or '…\c.dll' is missing")]
    [InlineData(@"""D:\Jörg Müller\x.txt"" is missing", @"""…\x.txt"" is missing")]
    [InlineData(@"\\?\UNC\nas-mueller\jörg\x.txt", @"…\x.txt")]
    [InlineData(@"in \\?\unc\nas-mueller\jörg", "in …")]
    [InlineData(@"\\?\Volume{12}\jörg\x.txt", @"…\x.txt")]
    [InlineData("//nas-mueller/jörg/x.txt", "…/x.txt")]
    [InlineData("file:///home/anna/x.txt", "file:…/x.txt")]
    [InlineData("file:///D:/J%C3%B6rg/x.txt", "file:…/x.txt")]
    [InlineData("file://nas-mueller/anna", "file:…")]
    [InlineData("See https://aka.ms/dotnet/x for more.", "See https://aka.ms/dotnet/x for more.")]
    [InlineData("/srv/Jörg/libSDL2.so: cannot open shared object file: No such file", "…/libSDL2.so: cannot open shared object file: No such file")]
    [InlineData("An item with the same key has already been added. Key: Anna Meier", "An item with the same key has already been added. Key: …")]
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

    /// <summary>
    /// Names as the editor of the save dialog takes them: letters, digits and blanks, up to 8 characters; blanks at the end are
    /// dropped. Files in the folder may have any name.
    /// </summary>
    public static TheoryData<string> SaveNames => ["ANNA", "ANNA MEY", "  ANNA", " A  B  C", "A B C D", "ANNA    ", "0123 789",
        "ABCDEFGH", "IJKLMNOP", "QRSTUVWX", "YZ012345", "6789", "", "        ", "Anna's", "Anna' M", "J. Mey", "Jörg (2)", "Mey.TWS"];

    [Theory]
    [MemberData(nameof(SaveNames))]
    public void Names_of_saved_games_are_left_out(string entered)
    {
        var folder = Directory.CreateDirectory(Path.Combine(_root, "Hans' Spiele")).FullName;
        var session = new SaveSession(new FolderSaveStorage(folder));
        if (entered.All(c => char.IsAsciiLetterOrDigit(c) || c == ' '))
            session.Rename(entered);
        else
            _ = Record.Exception(() => session.Load(entered, new TurboPascalRandom(1)));
        var name = session.Name;
        // The file is gone, it is locked, and it cannot be written.
        var gone = Assert.Throws<SaveReadException>(() => session.Load(name, new TurboPascalRandom(1)));
        var path = Path.Combine(folder, name + ".TWS");
        Directory.CreateDirectory(path);
        var denied = Assert.ThrowsAny<UnauthorizedAccessException>(() => File.WriteAllBytes(path, [1]));
        Assert.Contains(path, denied.Message);
        var full = new IOException($"No space left on device : '{path}'");
        var report = Report();
        report.Errors.WriteLine(gone.Message);
        report.Errors.WriteLine(new SaveReadException(name, denied).Message);
        report.Errors.WriteLine("The replay deviates from the recording in update 7: SaveReadException " + gone.Message);

        report.Crashed(new AggregateException(gone, denied, full, new SaveReadException(name, full)));

        var text = OnlyReport();
        string[] all = [text, _shown[0].Text.Split(Environment.NewLine)[0]];
        foreach (var word in name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Where(w => w.Length > 1).Append("Hans"))
            Assert.All(all, t => Assert.DoesNotContain(word, t.Replace(".TWS", "")));
        Assert.Contains("  Saved game … cannot be read: ….TWS" + Environment.NewLine, text);
        Assert.Contains("SaveReadException: Saved game … cannot be read: ….TWS" + Environment.NewLine, text);
        Assert.Contains("UnauthorizedAccessException: Access to the path '…" + Path.DirectorySeparatorChar + "….TWS' is denied.", text);
        Assert.Contains("IOException: No space left on device : '…" + Path.DirectorySeparatorChar + "….TWS'" + Environment.NewLine, text);
    }

    /// <summary>
    /// Folders with every character that could look like their end, in messages with and without quotes: no part of a name stays,
    /// the file and the text before the path do.
    /// </summary>
    [Theory]
    [InlineData(@"D:\", '\\', "")]
    [InlineData(@"\\?\UNC\", '\\', "")]
    [InlineData("/", '/', "\":\\<*?|")]
    [InlineData("/home/", '/', "\":\\<*?|")]
    public void No_character_in_a_folder_ends_it_early(string root, char separator, string more)
    {
        var text = new PrivateText([]);
        string[] marks = ["", .. " '.,;()-!".Concat(more).SelectMany(c => new[] { $"{c}", $"{c} ", $" {c}", $" {c} ", $"{c}{c}" })];
        foreach (var name in marks.SelectMany(m => new[] { $"Hans{m}Mey", $"Hans{m}Mey{m.Trim()}", $"{m.Trim()}Hans Mey" }))
        {
            foreach (var folder in new[] { root + name, root + name + separator + name })
            {
                string[] messages = [$"Not found: {folder}", $"Missing in {folder}: BOMB.EXE", $"Access to the path '{folder}' is denied.",
                    $"No space left on device : '{folder}{separator}x.json'"];
                foreach (var clean in messages.SelectMany(m => new[] { text.Clean(m), text.CleanMessage(new InvalidOperationException(), m) }))
                {
                    Assert.DoesNotContain("Hans", clean);
                    Assert.DoesNotContain("Mey", clean);
                }

                Assert.Equal("Not found: …", text.Clean(messages[0]));
                Assert.Equal("Missing in …: BOMB.EXE", text.Clean(messages[1]));
                Assert.Equal($"No space left on device : '…{separator}x.json'", text.Clean(messages[3]));
                Assert.Equal("   at A.B`1.<Run>b__0(String[] a) in C.cs:line 12",
                    text.CleanFrame($"   at A.B`1.<Run>b__0(String[] a) in {folder}{separator}C.cs:line 12"));
            }
        }
    }

    /// <summary>Errors that quote values, with paths and apostrophes in them.</summary>
    [Fact]
    public void Quoted_values_are_left_out_up_to_their_last_quote()
    {
        var text = new PrivateText([]);
        string Of(string message) => text.CleanMessage(new InvalidOperationException(), message);
        Assert.Equal("The given key … was not present.", Of("The given key 'Anna' Meier' was not present."));
        Assert.Equal("Not found: … (Parameter 'path')", Of(@"Not found: 'D:\Hans' Spiele\x.txt' (Parameter 'path')"));
        Assert.Equal("Too much. … (Parameter 'name')", Of("Too much. 'Anna' and 'Mey' (Parameter 'name')"));
        var twice = Assert.Throws<ArgumentException>(() => new Dictionary<string, int> { { "Anna Mey", 1 }, { "Anna Mey", 2 } });
        Assert.EndsWith("Key: …", text.CleanMessage(twice, twice.Message));
    }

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

    /// <summary>#500: the message without a folder found names the expected one; the report does not, however long it is.</summary>
    [Theory]
    [InlineData("Jan")]
    [InlineData("Jan Kasper mit einem sehr langen Namen")]
    [InlineData("Jan Kasper mit einem Namen/Fiktiver Unterordner mit noch einem sehr langen Namen/und einem dritten/Vierter Privat")]
    [InlineData("Jan missing/BOMB.EXE   missing")]
    public void The_expected_folder_of_the_start_check_does_not_get_into_the_report(string name)
    {
        foreach (var folder in new[] { $"/home/{name}/gamedata", $"C:\\Users\\{name.Replace('/', '\\')}\\gamedata", $"D:\\{name}\\gamedata" })
        {
            var report = Report(null, "--report");
            var (flow, _) = StartCheck.Create(() => throw new DirectoryNotFoundException("none"),
                _ => throw new UnreachableException(), report.Errors, expectedFolder: folder);
            Assert.Null(flow);
            report.Finished();

            Assert.Contains("Expected folder:", _console.ToString());
            var text = OnlyReport();
            foreach (var part in new[] { "Jan", "Kasper", "Namen", "Unterordner", "dritten", "Privat", "home", "Users", "C:", "D:", "BOMB.EXE   missing" })
                Assert.DoesNotContain(part, text);
            Assert.Contains("No folder \"gamedata\" with BOMB.EXE", text);
            Assert.Contains("Copy BOMB.EXE, BOMB.OVR, BOMB1.RAW and", text);
            Directory.Delete(Own, recursive: true);
        }
    }

    /// <summary>
    /// #466: a line break in the name of a folder (possible on Linux) does not end the path. The missing recording gets there
    /// the way of <see cref="ProgramRun"/>, with the message of the real exception.
    /// </summary>
    [Theory]
    [InlineData("Umbruch\nFiktiver Privat")]
    [InlineData("Umbruch\r\nFiktiver Privat")]
    [InlineData("Fiktiver\nUmbruch\nPrivat")]
    [InlineData("\nFiktiver Privat\n")]
    [InlineData("Umbruch's\n'Fiktiver Privat")]
    public void A_line_break_in_the_folder_of_a_replay_does_not_end_it(string name)
    {
        var path = Path.Combine(_root, name, "Fiktiver\nUnterordner", "fehlend.bombrec");
        var options = ProgramOptions.Parse(["--replay", path, "--report"]);
        var report = new ErrorReport(Own, options, _console, PrivateText.OfThisComputer(options.Replay), () => Now, (_, _) => { });
        var missing = Assert.ThrowsAny<IOException>(() => Recording.Load(path));
        report.Errors.WriteLine("This recording cannot be replayed. " + missing.Message);

        report.Crashed(missing);

        var text = OnlyReport();
        foreach (var part in new[] { "Umbruch", "Fiktiver", "Privat", "Unterordner" })
            Assert.DoesNotContain(part, text);
        Assert.Contains("This recording cannot be replayed. ", text);
        Assert.Contains("fehlend.bombrec'", text);
        Assert.Contains("Wiedergabe von: fehlend.bombrec" + Environment.NewLine, text);
    }

    /// <summary>The same for the folder of the program or the current one, in the messages of the remake without quotes.</summary>
    [Theory]
    [InlineData("Original data folder not found: {0}", "Original data folder not found: …")]
    [InlineData("Original file missing in {0}/gamedata: BOMB.EXE", "Original file missing in …: BOMB.EXE")]
    [InlineData("First line.\nNot in {0}/gamedata\n{0}/libSDL2.so: cannot open shared object file\nSDL2: not found",
        "First line.\nNot in …\n…/libSDL2.so: cannot open shared object file\nSDL2: not found")]
    [InlineData("   at A.B() in {0}/src/C.cs:line 3\n   at A.C()", "   at A.B() in C.cs:line 3\n   at A.C()")]
    public void A_line_break_in_a_known_folder_does_not_end_it(string message, string expected)
    {
        const string folder = "/srv/Umbruch\nFiktiver Name";
        foreach (var known in new[] { folder, folder + "/", folder + "/bin/x\ny", "/srv/Umbruch\nFiktiver Name/a.bombrec" })
        {
            var text = new PrivateText([], [known]);
            var lines = text.WithoutBreaks(string.Format(CultureInfo.InvariantCulture, message, folder)).Split('\n');
            Assert.Equal(expected, string.Join('\n', lines.Select(text.CleanFrame)));
        }

        Assert.Equal("a\nb/c", new PrivateText([], ["/srv/x", "", "/"]).WithoutBreaks("a\nb/c"));
    }

    [Theory]
    [InlineData(@"   at BombRedone.Core.Jan.Run(String[] args) in C:\Users\Jan\src\Core\Jan.cs:line 12",
        "   at BombRedone.Core.Jan.Run(String[] args) in Jan.cs:line 12")]
    [InlineData("   at A.B() in /home/jan/a b/C.cs:line 3", "   at A.B() in C.cs:line 3")]
    [InlineData("   at A.B()", "   at A.B()")]
    [InlineData(@"   at BombRedone.Core.Jan.Run(String[] args, Int32 key) in D:\Hans' Spiele in Jan's ""Ordner""\Jan.cs:line 12",
        "   at BombRedone.Core.Jan.Run(String[] args, Int32 key) in Jan.cs:line 12")]
    [InlineData(@"   at A.<>c__DisplayClass1_0.<B>b__0(Span`1 s) in \\?\UNC\nas\Jan\C.cs:line 3",
        "   at A.<>c__DisplayClass1_0.<B>b__0(Span`1 s) in C.cs:line 3")]
    [InlineData("Text of Jan", "Text of …")]
    public void Calls_keep_their_names_and_lose_their_folders(string line, string expected) =>
        Assert.Equal(expected, new PrivateText(["jan"]).CleanFrame(line));

    /// <summary>Everything of a real crash on this computer.</summary>
    [Fact]
    public void A_report_does_not_name_this_user_and_computer()
    {
        var report = new ErrorReport(Own, new ProgramOptions(), _console, PrivateText.OfThisComputer(), () => Now, (_, _) => { });
        var profile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        report.Errors.WriteLine($"{Environment.UserName} an {Environment.MachineName}: {profile}{Path.DirectorySeparatorChar}x.txt");
        report.Crashed(Thrown(message: $"Not in {_root}: {Environment.UserName}"));

        var text = OnlyReport();
        Assert.DoesNotContain(profile, text);
        Assert.DoesNotContain(_root, text);
        Assert.Contains("  … an …: …", text);
        Assert.DoesNotContain(Path.GetFileName(_root), text);
        Assert.Contains(": Not in …", text);
    }

    /// <summary>
    /// The real program without its window library, an error before there is a window: the report lies next to the program
    /// (R8-D4), and the runtime still prints the error and ends the program with the exit code of a crash.
    /// </summary>
    [ProcessFact]
    public void The_program_reports_an_error_before_its_window_and_still_crashes()
    {
        var program = CopyOfTheProgram();
        var own = Path.Combine(program, "userdata");

        var errors = CrashOfTheProgram(program);

        var text = OnlyReport(own);
        Assert.Contains("System.IO.FileNotFoundException: ", text);
        Assert.Contains("MonoGame.Framework", text);
        Assert.Contains("Program.<Main>$(", text);
        Assert.DoesNotContain("Jan", text);
        var message = OwnMessage(errors);
        Assert.Contains(Path.Combine("userdata", Path.GetFileName(Reports(own)[0])), message);
        Assert.Contains("neben BombRedone.exe", message);
        Assert.DoesNotContain("Jan", message);
    }

    /// <summary>A folder of the game that cannot be written: no report anywhere else, the player is told, the error stays.</summary>
    [ProcessFact]
    public void The_program_says_so_if_it_cannot_write_its_report()
    {
        var program = CopyOfTheProgram();
        File.WriteAllText(Path.Combine(program, "userdata"), "a file where the folder should be");
        var before = Directory.GetFileSystemEntries(program).Order(StringComparer.Ordinal).ToList();

        var message = OwnMessage(CrashOfTheProgram(program));

        Assert.Contains("FileNotFoundException", message);
        Assert.Contains("Es konnte nicht im Ordner userdata neben BombRedone.exe gespeichert werden", message);
        Assert.DoesNotContain("Jan", message);
        Assert.Equal(before, Directory.GetFileSystemEntries(program).Order(StringComparer.Ordinal));
    }

    /// <summary>What the program itself says, without the error the runtime prints after it.</summary>
    private static string OwnMessage(string errors) => errors[..errors.IndexOf("Unhandled exception. ", StringComparison.Ordinal)];

    /// <summary>The program without MonoGame, in a folder that names somebody.</summary>
    private string CopyOfTheProgram()
    {
        var program = Directory.CreateDirectory(Path.Combine(_root, "Spiele von Jan", "program")).FullName;
        foreach (var file in Directory.GetFiles(AppContext.BaseDirectory, "BombRedone*"))
        {
            if (Path.GetExtension(file) is ".dll" or ".pdb" || file.EndsWith("BombRedone.runtimeconfig.json", StringComparison.Ordinal))
                File.Copy(file, Path.Combine(program, Path.GetFileName(file)));
        }

        return program;
    }

    /// <summary>Runs it from another folder. Nothing may appear there or in the folder of the system for local data.</summary>
    /// <returns>The output for errors.</returns>
    private string CrashOfTheProgram(string program)
    {
        var data = Directory.CreateDirectory(Path.Combine(_root, "home", "Library", "Application Support")).FullName;
        var elsewhere = Directory.CreateDirectory(Path.Combine(_root, "elsewhere")).FullName;
        var dotnet = Path.GetFullPath(Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", "..", "dotnet"));
        var start = new ProcessStartInfo(dotnet, [Path.Combine(program, "BombRedone.dll")])
        {
            RedirectStandardError = true,
            RedirectStandardOutput = true,
            WorkingDirectory = elsewhere,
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
        Assert.Contains("Unhandled exception. System.IO.FileNotFoundException: ", errors);
        Assert.Empty(Directory.GetFileSystemEntries(data));
        Assert.Empty(Directory.GetFileSystemEntries(elsewhere));
        return errors;
    }
}
