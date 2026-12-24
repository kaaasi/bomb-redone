using BombRedone.Desktop;
using BombRedone.UI.Screens;

IReadOnlyList<TextLine> results;
using (var window = new DesktopGame(ProgramOptions.Parse(args)))
{
    window.Run();
    results = window.Results;
}

// [ORIGINAL] O3[1] prints the end result of the last battle in text mode when the program ends.
foreach (var line in results)
    Console.WriteLine(line.Text);
