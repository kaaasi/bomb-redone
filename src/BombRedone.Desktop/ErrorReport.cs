using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

namespace BombRedone.Desktop;

/// <summary>
/// The error report (E15): a text file about a crash, with the parameter <see cref="Parameter"/> also about a run without
/// one. It stays on this computer and names the recording of the run (<see cref="GameRecorder"/>), which can replay the crash.
/// </summary>
/// <remarks>
/// <see cref="Crashed"/> hangs on <see cref="AppDomain.UnhandledException"/>: it sees the errors of all threads, also before the
/// window exists, and does not handle them. The runtime then prints the error and ends the program with its own exit code, as
/// without a report. A crash in native code, a stack overflow and a killed process do not come here.
/// No failure in here gets out, so that none can hide the error it is about.
/// A replay writes a report only if asked for and never deletes one: without the parameter it changes nothing on the disk (#450).
/// The class does not use MonoGame, whose absence it must be able to report.
/// </remarks>
internal sealed class ErrorReport
{
    /// <summary>Parameter that writes a report at the end of a run without a crash, and in a replay at all.</summary>
    public const string Parameter = "--report";

    /// <summary>Limits of the parts, so that the important ones fit into <see cref="ReportFiles.MaxBytes"/>.</summary>
    private const int MaxMessage = 2_000, MaxName = 200, MaxLines = 100, MaxFrames = 200, MaxErrors = 20;

    private const string Unknown = "unbekannt";

    private readonly object _sync = new();
    private readonly string? _folder;
    private readonly bool _asked;
    private readonly string? _replay;
    private readonly PrivateText _private;
    private readonly Func<DateTime> _now;
    private readonly Action<string, bool> _show;
    private readonly DateTime _started;
    private readonly int _mainThread = Environment.CurrentManagedThreadId;
    private readonly MessageLog _errors;
    private string _graphics = "noch nicht geöffnet";
    private string _sound = "noch nicht geöffnet";
    private string? _recordingTime;
    private IReadOnlyList<string> _olderRecordings = [];
    private bool _crashed;

    /// <param name="folder">Folder of the remake's own files (<see cref="RecordingFiles.DefaultFolder"/>); null: no file.</param>
    /// <param name="args">Parameters of the program.</param>
    /// <param name="console">Gets all messages (<see cref="Errors"/>).</param>
    /// <param name="show">Shows a message to the player; true: about a crash.</param>
    public ErrorReport(string? folder, IReadOnlyList<string> args, TextWriter console, PrivateText privateText,
        Func<DateTime> now, Action<string, bool> show)
    {
        _folder = folder;
        _asked = args.Contains(Parameter, StringComparer.OrdinalIgnoreCase);
        _replay = ProgramOptions.Parse(args).Replay;
        _private = privateText;
        _now = now;
        _show = show;
        _started = now();
        _errors = new MessageLog(console);
    }

    /// <summary>The report of this program run.</summary>
    public static ErrorReport ForProgram(IReadOnlyList<string> args) => new(RecordingFiles.DefaultFolder(), args, Console.Error,
        PrivateText.OfThisComputer(), () => DateTime.Now, ReportBox.Show);

    /// <summary>The console for messages; the report repeats them, because a Windows program has no console.</summary>
    public TextWriter Errors => _errors;

    /// <summary>Hides the window, so that a full screen does not cover the message; only called on the thread of the window.</summary>
    public Action? HideWindow { get; set; }

    /// <summary>Notes the graphics device as soon as it exists; asking for it in a crash might crash again.</summary>
    public void Graphics(Func<string> name) => _graphics = Try(name) is { Length: > 0 } known ? known : Unknown;

    /// <summary>Notes the sound device (<see cref="SpeakerOutput.DeviceName"/>).</summary>
    public void Sound(string name) => _sound = name;

    /// <summary>
    /// The clock of the program run. The first question for the time comes right before the recording gets its name from it
    /// (<see cref="RecordingFiles.Create"/>), so the name can be found again.
    /// </summary>
    public DateTime Clock()
    {
        var now = _now();
        if (_recordingTime is null)
        {
            _recordingTime = now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
            _olderRecordings = Recordings();
        }

        return now;
    }

    /// <summary>An error nobody handled: writes the report and tells the player. Never throws.</summary>
    public void Crashed(object? error)
    {
        // A second thread that crashes too waits here: the program ends when the first handler to return is through.
        lock (_sync)
        {
            if (_crashed)
                return;
            _crashed = true;
            var text = new StringBuilder("Bomb Redone ist abgestürzt");
            if (error is Exception e)
                text.Append(": ").Append(e.GetType().Name).Append(": ").Append(Cut(MessageOf(e), 300));
            text.AppendLine().AppendLine();
            if (_replay is not null && !_asked)
                text.Append("Eine Wiedergabe schreibt nur mit ").Append(Parameter).Append(" ein Fehlerprotokoll.");
            else
                text.Append(Write(error, crash: true));
            if (Environment.CurrentManagedThreadId == _mainThread)
                Try(() => HideWindow?.Invoke());
            Tell(text.ToString(), crash: true);
        }
    }

    /// <summary>The program ends without a crash; writes a report if asked for. Never throws.</summary>
    public void Finished()
    {
        lock (_sync)
        {
            if (!_crashed)
            {
                if (_asked)
                    Tell(Write(null, crash: false), crash: false);
                return;
            }
        }

        // Another thread has crashed. It ends the program with the exit code of a crash; returning here could be faster.
        Thread.Sleep(Timeout.Infinite);
    }

    private void Tell(string text, bool crash)
    {
        Try(() => _errors.WriteLine(text));
        Try(() => _show(text, crash));
    }

    /// <returns>What to tell the player: where the file is, or why there is none.</returns>
    private string Write(object? error, bool crash)
    {
        try
        {
            if (_folder is null)
                return "Kein Fehlerprotokoll: Das System nennt keinen Ordner für die Daten des Programms.";
            var now = _now();
            var path = ReportFiles.Write(_folder, now, Text(now, error, crash), mayDelete: _replay is null);
            return $"Fehlerprotokoll: {ReportFiles.Shown(path)}" + Environment.NewLine
                + "Es liegt nur auf diesem Rechner, nichts wurde übertragen."
                + (Recording() is { } recording && _replay is null
                    ? $"{Environment.NewLine}Zum Nachstellen im selben Ordner: {recording}"
                    : "");
        }
        catch (Exception e)
        {
            return "Kein Fehlerprotokoll: " + Try(() => e.Message);
        }
    }

    private string Text(DateTime now, object? error, bool crash)
    {
        var text = new StringBuilder();
        text.AppendLine("Bomb Redone - Fehlerprotokoll").AppendLine();
        Field("Anlass", () => crash ? "Absturz" : $"Aufruf mit {Parameter}, Ende ohne Absturz");
        Field("Zeitpunkt", () => Time(now));
        Field("Programmstart", () => Time(_started));
        Field("Version", () => RecordingHeader.CurrentBuild);
        Field("System", () => $"{RuntimeInformation.OSDescription} ({RuntimeInformation.OSArchitecture})");
        Field("Laufzeit", () => $"{RuntimeInformation.FrameworkDescription} ({RuntimeInformation.ProcessArchitecture})");
        Field("Grafikgerät", () => _graphics);
        Field("Tongerät", () => _sound);
        if (_replay is null)
            Field("Aufzeichnung", () => Recording() ?? "keine");
        else
            Field("Wiedergabe von", () => _replay.Length == 0 ? "(keine Datei angegeben)" : FileName(_replay));
        if (crash)
            Field("Faden", () => Environment.CurrentManagedThreadId == _mainThread ? "Hauptfaden" : "Hintergrundfaden");
        else
            Field("Rückgabewert", () => Environment.ExitCode.ToString(CultureInfo.InvariantCulture));

        text.AppendLine().AppendLine("Meldungen:");
        var (lines, dropped) = _errors.Lines();
        foreach (var line in lines)
            text.Append("  ").AppendLine(Cut(_private.CleanLine(line), MaxMessage).ReplaceLineEndings(Environment.NewLine + "  "));
        if (lines.Count == 0)
            text.AppendLine("  keine");
        if (dropped > 0)
            text.AppendLine(CultureInfo.InvariantCulture, $"  [{dropped} weitere]");

        if (crash)
        {
            text.AppendLine().AppendLine("Fehler:");
            var left = MaxErrors;
            Describe(text, error, "", ref left);
        }

        return text.ToString();

        void Field(string name, Func<string> value) => text.Append((name + ":").PadRight(16))
            .AppendLine(Cut(_private.Clean(Try(value) ?? Unknown).ReplaceLineEndings(" "), MaxName));
    }

    private static string Time(DateTime time) => time.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    private void Describe(StringBuilder text, object? error, string cause, ref int left)
    {
        if (left-- <= 0)
            return;
        text.Append(cause).Append(error?.GetType().FullName ?? Unknown);
        if (error is not Exception e)
        {
            text.AppendLine();
            return;
        }

        text.Append(": ").AppendLine(Cut(MessageOf(e), MaxMessage));
        var frames = (Try(() => e.StackTrace) ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < frames.Length; i++)
        {
            // An endless recursion: the first and the last calls tell enough.
            if (frames.Length > 2 * MaxFrames && i == MaxFrames)
            {
                text.AppendLine(CultureInfo.InvariantCulture, $"   [{frames.Length - 2 * MaxFrames} Aufrufe ausgelassen]");
                i = frames.Length - MaxFrames;
            }

            text.AppendLine(Cut(_private.CleanFrame(frames[i].TrimEnd('\r')), MaxMessage));
        }

        IReadOnlyList<Exception> inner = e is AggregateException all ? all.InnerExceptions
            : e.InnerException is { } one ? [one] : [];
        foreach (var next in inner)
            Describe(text, next, "Verursacht durch: ", ref left);
    }

    private string MessageOf(Exception e) => _private.CleanMessage(e, Try(() => e.Message) ?? "");

    private string? Recording() =>
        Recordings().Except(_olderRecordings).ToList() is { Count: > 0 } names ? string.Join(" oder ", names) : null;

    /// <summary>Recordings with the time of this run; more than one if two games were started within the same second.</summary>
    private IReadOnlyList<string> Recordings() => _folder is null || _recordingTime is null ? [] : Try(() =>
        Directory.GetFiles(_folder, _recordingTime + "*" + RecordingFormat.Extension).Select(FileName)
            .Order(StringComparer.Ordinal).ToList()) ?? [];

    private static string FileName(string path) => path[(path.LastIndexOfAny(['/', '\\']) + 1)..];

    private static string Cut(string text, int length) => text.Length <= length ? text : text[..length] + " [gekürzt]";

    /// <summary>The value, or the default if getting it fails: a report with a gap is better than none.</summary>
    private static T? Try<T>(Func<T> get)
    {
        try
        {
            return get();
        }
        catch (Exception)
        {
            return default;
        }
    }

    private static void Try(Action act) => Try<object?>(() =>
    {
        act();
        return null;
    });

    /// <summary>Passes messages to the console and keeps the first ones.</summary>
    private sealed class MessageLog(TextWriter console) : TextWriter
    {
        private readonly List<string> _lines = [];
        private int _count;

        public override Encoding Encoding => console.Encoding;

        public override void Write(char value) => console.Write(value);

        public override void WriteLine(string? value)
        {
            lock (_lines)
            {
                if (_count++ < MaxLines)
                    _lines.Add(value ?? "");
            }

            console.WriteLine(value);
        }

        public (IReadOnlyList<string> Lines, int Dropped) Lines()
        {
            lock (_lines)
                return ([.. _lines], _count - _lines.Count);
        }
    }
}

/// <summary>
/// The files of the reports: the last <see cref="Kept"/> stay. Their names differ from those of the recordings
/// (<see cref="RecordingFiles"/>) and of the window settings (<see cref="WindowMemory"/>), and each deletes only its own.
/// </summary>
internal static partial class ReportFiles
{
    /// <summary>Reports kept, the new one included.</summary>
    public const int Kept = 10;

    /// <summary>Largest size of a report.</summary>
    public const int MaxBytes = 1_000_000;

    /// <summary>Deletes the oldest reports and writes a new one.</summary>
    /// <param name="mayDelete">False in a replay: with <see cref="Kept"/> files there is no new one.</param>
    /// <returns>Path of the file.</returns>
    public static string Write(string folder, DateTime now, string text, bool mayDelete)
    {
        Directory.CreateDirectory(folder);
        var name = "report-" + now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
        var own = Directory.EnumerateFiles(folder)
            .Select(path => (Path: path, Match: OwnName().Match(Path.GetFileName(path))))
            .Where(f => f.Match.Success)
            .Select(f => (f.Path, Name: f.Match.Groups[1].Value,
                Number: f.Match.Groups[2].Success ? int.Parse(f.Match.Groups[2].Value, CultureInfo.InvariantCulture) : 1))
            .OrderByDescending(f => f.Name, StringComparer.Ordinal).ThenByDescending(f => f.Number).ToList();
        if (!mayDelete && own.Count >= Kept)
            throw new IOException($"Es gibt schon {own.Count} Protokolle, und eine Wiedergabe löscht keine.");
        foreach (var (path, _, _) in own.Skip(Kept - 1))
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // In use or protected: the next report tries again.
            }
        }

        var number = own.Where(f => f.Name == name).Select(f => f.Number).DefaultIfEmpty(0).Max() + 1;
        for (var tries = 0; ; tries++, number++)
        {
            var path = Path.Combine(folder, (number == 1 ? name : $"{name}_{number}") + ".txt");
            try
            {
                using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0);
                file.Write(Encode(text));
                return path;
            }
            catch (IOException) when (tries < 10 && File.Exists(path) && new FileInfo(path).Length > 0)
            {
                // Another game wrote its report at the same moment.
            }
        }
    }

    /// <summary>The path as the player can enter it in the Explorer, without the name of the user.</summary>
    public static string Shown(string path)
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return OperatingSystem.IsWindows() && local.Length > 0 && path.StartsWith(local + "\\", StringComparison.OrdinalIgnoreCase)
            ? "%LOCALAPPDATA%" + path[local.Length..]
            : path;
    }

    private static byte[] Encode(string text)
    {
        byte[] bytes = [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text)];
        if (bytes.Length <= MaxBytes)
            return bytes;
        var end = Encoding.UTF8.GetBytes(Environment.NewLine + "[gekürzt]" + Environment.NewLine);
        var length = MaxBytes - end.Length;
        while ((bytes[length] & 0xC0) == 0x80) // not within a character
            length--;
        return [.. bytes[..length], .. end];
    }

    [GeneratedRegex(@"^(report-\d{4}-\d{2}-\d{2}_\d{6})(?:_(\d{1,6}))?\.txt$", RegexOptions.CultureInvariant)]
    private static partial Regex OwnName();
}

/// <summary>
/// Takes out of a text what does not belong into a report: folders (they hold the name of the user or say something about
/// him), names of user and computer, names and contents of saved games and of BOMB.CFG.
/// </summary>
/// <param name="names">Names of user and computer.</param>
internal sealed partial class PrivateText(IEnumerable<string> names)
{
    /// <summary>A part of a path; an apostrophe ends it unless it stands within a word (O'Brien).</summary>
    private const string Part = @"(?:[^\\/:""<>|*?'\r\n]|(?<=\w)'(?=\w))";

    private const int TimeoutMs = 1_000;

    /// <summary>What lies beyond is dropped from the last space on, so that no half name stays.</summary>
    private const int MaxLength = 20_000;

    private const string Omitted = "[ausgelassen]";

    /// <summary>The longest first. A single letter would hit too much and stands in a folder anyway.</summary>
    private readonly IReadOnlyList<Regex> _names = [.. names.Select(n => n.Trim()).Where(n => n.Length > 1)
        .Distinct(StringComparer.OrdinalIgnoreCase).OrderByDescending(n => n.Length)
        .Select(n => new Regex($@"(?<![\p{{L}}\p{{N}}]){Regex.Escape(n)}(?![\p{{L}}\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeSpan.FromMilliseconds(TimeoutMs)))];

    public static PrivateText OfThisComputer()
    {
        var names = new List<string>();
        foreach (var name in new Func<string?>[]
                 {
                     () => Environment.UserName, () => Environment.UserDomainName, () => Environment.MachineName,
                     () => Path.GetFileName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)),
                 })
        {
            try
            {
                if (name() is { } known)
                    names.Add(known);
            }
            catch (Exception e) when (e is InvalidOperationException or PlatformNotSupportedException)
            {
                // The system does not tell it.
            }
        }

        return new PrivateText(names);
    }

    public string Clean(string text)
    {
        try
        {
            if (text.Length > MaxLength)
                text = text[..(text.LastIndexOf(' ', MaxLength) + 1)] + Omitted;
            text = WrappedFolder().Replace(text.Replace(@"\\?\", ""), " " + Omitted + "\n");
            text = UserFolder().Replace(text, "…");
            text = Folders().Replace(text, "…\\");
            text = UnixFolders().Replace(text, "…/");
            text = SavedGame().Replace(text, "…");
            text = Contents().Replace(text, "…");
            return _names.Aggregate(text, (t, name) => name.Replace(t, "…"));
        }
        catch (RegexMatchTimeoutException)
        {
            return Omitted;
        }
    }

    /// <summary>A message on the console; that of a replay that deviates holds the message of an error.</summary>
    public string CleanLine(string line) => line.StartsWith("The replay deviates", StringComparison.Ordinal)
        ? CleanMessage(new InvalidOperationException(), line)
        : Clean(line);

    /// <summary>
    /// The message of an error. Values in it may come from a saved game (names of players) and are left out; only errors
    /// about files and libraries keep what they quote.
    /// </summary>
    public string CleanMessage(Exception e, string message)
    {
        try
        {
            return Clean(e is IOException or UnauthorizedAccessException or TypeLoadException or TypeInitializationException
                or MissingMemberException or BadImageFormatException
                ? message
                : Values().Replace(message, m => m.Groups[1].Success ? m.Value : "…"));
        }
        catch (RegexMatchTimeoutException)
        {
            return Omitted;
        }
    }

    /// <summary>
    /// A line of a stack trace: of the source file only its name. The rest are names from the program, which must stay even if
    /// the user is called like one of them.
    /// </summary>
    public string CleanFrame(string line)
    {
        if (!line.StartsWith("   at ", StringComparison.Ordinal))
            return Clean(line);
        try
        {
            return SourceFile().Replace(line, " in $1");
        }
        catch (RegexMatchTimeoutException)
        {
            return Omitted;
        }
    }

    /// <summary>The folder in the message of the start check, broken into lines of 39 characters.</summary>
    [GeneratedRegex(@"(?<=^Folder:\r?\n)(?: .*\n)+?(?= [A-Z0-9.]+ +(?:missing|not Tank Wars 3\.2|cannot be read|not found)\r?$)",
        RegexOptions.Multiline | RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex WrappedFolder();

    /// <summary>The folder of a user itself, the end of a path. Everything up to the end of the path belongs to the name.</summary>
    [GeneratedRegex(@"(?:(?<![A-Za-z])[A-Za-z]:)?[\\/]+(?:Users|Benutzer|home|Documents and Settings|Dokumente und Einstellungen)[\\/]+"
        + Part + @"+(?![\\/])(?!" + Part + ")", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex UserFolder();

    [GeneratedRegex(@"(?:(?<![A-Za-z])[A-Za-z]:[\\/]|\\\\)(?:" + Part + @"*[\\/]+)*", RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex Folders();

    [GeneratedRegex(@"(?<![\w.:…\\/])/(?! )(?:" + Part + "+/+)+", RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex UnixFolders();

    [GeneratedRegex(@"[^\\/:""<>|*?'\s]+(?=\.TWS\b)|(?<=\bSaved game )\S+(?= cannot be read)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex SavedGame();

    /// <summary>Bytes that the readers of BOMB.CFG and of saved games put into their messages.</summary>
    [GeneratedRegex(@"(?<=\bversion tag )[0-9A-F]+|(?<=\bPlayer count )\d+", RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex Contents();

    /// <summary>Everything in quotes but the name of a parameter, and the value of an argument.</summary>
    [GeneratedRegex(@"(Parameter )?(?<!\w)'(?:[^'\r\n]|'(?=\w))*'|(?<=Actual value was ).+",
        RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex Values();

    [GeneratedRegex(@" in (?:.*[\\/])?([^\\/]*:line \d+)$", RegexOptions.CultureInvariant, TimeoutMs)]
    private static partial Regex SourceFile();
}

/// <summary>A message box of Windows, the only thing a program without a console can show when its window fails.</summary>
[SuppressMessage("Interoperability", "SYSLIB1054", Justification = "One simple call, like in SdlWindow.")]
internal static class ReportBox
{
    private const uint IconError = 0x10, IconInformation = 0x40, SetForeground = 0x10000, TopMost = 0x40000;

    /// <summary>Returns when the player has closed it. On other systems the console has to do.</summary>
    public static void Show(string text, bool crash)
    {
        if (OperatingSystem.IsWindows() && Environment.UserInteractive)
            _ = MessageBoxW(0, text, StartCheck.WindowTitle, (crash ? IconError : IconInformation) | SetForeground | TopMost);
    }

    /// <summary>Hides the window of the game (Windows only, elsewhere no message follows).</summary>
    public static void Hide(nint sdlWindow)
    {
        if (OperatingSystem.IsWindows())
            SDL_HideWindow(sdlWindow);
    }

    [DllImport("user32", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int MessageBoxW(nint owner, string text, string caption, uint type);

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)]
    private static extern void SDL_HideWindow(nint window);
}
