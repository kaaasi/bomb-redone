using System.Runtime.CompilerServices;
using BombRedone.Desktop;
using BombRedone.UI.Screens;

var report = ErrorReport.ForProgram(args);
AppDomain.CurrentDomain.UnhandledException += (_, e) => report.Crashed(e.ExceptionObject);
Play(args, report);
report.Finished();

// A method of its own: a missing library (MonoGame) is noticed when it is compiled, and the report must be ready by then.
[MethodImpl(MethodImplOptions.NoInlining)]
static void Play(string[] args, ErrorReport report)
{
    IReadOnlyList<TextLine> results;
    using (var window = new DesktopGame(ProgramOptions.Parse(args), report))
    {
        window.Run();
        results = window.Results;
    }

    // [ORIGINAL] O3[1] prints the end result of the last battle in text mode when the program ends.
    foreach (var line in results)
        Console.WriteLine(line.Text);
}
