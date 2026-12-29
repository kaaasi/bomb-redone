using System.Text;
using BombRedone.Formats;
using BombRedone.UI.Text;

namespace BombRedone.UI.Screens;

/// <summary>
/// Message of the start check (decision R7-D3 = A): the original files of Tank Wars 3.2 are missing or do not match. Shows
/// which file is wrong and where to put the files; any key or mouse button ends the program.
/// </summary>
/// <remarks>
/// [APPROX] The original has no such screen; it is part of the remake. The text is English and plain ASCII because without
/// the original files only the substitute font is available, which has characters 0-127 only (docs/formate/schriften.md).
/// </remarks>
public sealed class MissingOriginalsScreen : IScreen
{
    /// <summary>Characters per line of the 8 x 8 font on 320 pixels.</summary>
    public const int Columns = Surface.OriginalWidth / BitmapFont.CellSize;

    /// <summary>Palette indices of the text.</summary>
    public const byte TitleColor = 1, TextColor = 2, FileColor = 3;

    private readonly GraphText _text;
    private readonly bool _waitForRelease;
    private bool _released;

    /// <param name="font">8 x 8 font (without the original files the substitute).</param>
    /// <param name="version">Version of the remake shown in the first line, e.g. "0.9.0".</param>
    /// <param name="result">Result of the start check; must hold at least one problem.</param>
    /// <param name="expectedFolder">Folder the files are expected in; shown if the start check found none.</param>
    /// <param name="waitForRelease">
    /// Ignore keys that are already held when the screen appears until no key is pressed in one update, so a key held at
    /// program start does not close the message at once.
    /// </param>
    public MissingOriginalsScreen(BitmapFont font, string version, GameDataCheckResult result, string expectedFolder,
        bool waitForRelease = false)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(version);
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(expectedFolder);
        if (result.Problems.Count == 0)
            throw new ArgumentException("The start check found no problem.", nameof(result));
        _text = new GraphText(font);
        _waitForRelease = waitForRelease;
        Lines = BuildLines(version, result, expectedFolder);
    }

    /// <summary>The lines of the message (ASCII, at most <see cref="Columns"/> characters) with their colours.</summary>
    public IReadOnlyList<(string Text, byte Color)> Lines { get; }

    /// <summary>The message as plain text, for the console.</summary>
    public string PlainText => string.Join(Environment.NewLine, Lines.Select(l => l.Text));

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        var pressed = input.KeyPressed || input.Keys.Count > 0 || input.Mouse != MouseButtons.None;
        if (_waitForRelease && !_released)
        {
            _released = !pressed;
            return this;
        }

        return pressed ? null : this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        surface.Clear();
        Array.Clear(surface.Palette);
        surface.Palette[0] = Rgb(0, 0, 0);
        surface.Palette[TitleColor] = Rgb(63, 63, 63);
        surface.Palette[TextColor] = Rgb(42, 42, 42);
        surface.Palette[FileColor] = Rgb(63, 63, 21);
        var y = Math.Max(0, (surface.Height - Lines.Count * BitmapFont.CellSize) / 2);
        foreach (var (text, color) in Lines)
        {
            _text.Color = color;
            _text.OutTextXY(surface, 0, y, text);
            y += BitmapFont.CellSize;
        }
    }

    private static uint Rgb(int r, int g, int b) =>
        0xFF000000u | ((uint)Formats.Palette.Widen(b) << 16) | ((uint)Formats.Palette.Widen(g) << 8) | Formats.Palette.Widen(r);

    private static IReadOnlyList<(string, byte)> BuildLines(string version, GameDataCheckResult result, string expectedFolder)
    {
        var lines = new List<(string, byte)>
        {
            (Ascii($"Bomb Redone {version}"), TitleColor),
            ("", TextColor),
            ("This game needs the original files of", TextColor),
            ("Tank Wars 3.2 by Kenneth Morse.", TextColor),
            ("", TextColor),
        };

        if (result.Data is null)
        {
            lines.Add(("No folder \"gamedata\" with BOMB.EXE", TextColor));
            // The error report knows this line and takes out the folder below it (PrivateText.WrappedExpectedFolder).
            lines.Add(("was found. Expected folder:", TextColor));
            AddFolder(lines, expectedFolder);
        }
        else
        {
            lines.Add(("Folder:", TextColor));
            AddFolder(lines, result.Data.RootDirectory);
            foreach (var problem in result.Problems)
            {
                var what = problem.Kind switch
                {
                    GameDataProblemKind.FileMissing => "missing",
                    GameDataProblemKind.ChecksumMismatch => "not Tank Wars 3.2",
                    GameDataProblemKind.Unreadable => "cannot be read",
                    _ => "not found",
                };
                lines.Add((Ascii($" {problem.FileName,-10} {what}"), FileColor));
            }
        }

        lines.Add(("", TextColor));
        lines.Add(("Copy BOMB.EXE, BOMB.OVR, BOMB1.RAW and", TextColor));
        lines.Add(("BOMB2.RAW of Tank Wars 3.2 into a", TextColor));
        lines.Add(("folder \"gamedata\" next to the program.", TextColor));
        lines.Add(("", TextColor));
        lines.Add(("Press any key to quit.", TitleColor));
        return lines;
    }

    /// <summary>Lines the folder may take; a longer path keeps its end after "...".</summary>
    private const int MaxPathLines = 4;

    private static void AddFolder(List<(string, byte)> lines, string folder)
    {
        foreach (var part in Wrap(Shorten(Ascii(folder), MaxPathLines * (Columns - 1)), Columns - 1))
            lines.Add((" " + part, FileColor));
    }

    private static string Shorten(string text, int length) =>
        text.Length <= length ? text : "..." + text[^(length - 3)..];

    /// <summary>Replaces every character outside printable ASCII by '?'.</summary>
    private static string Ascii(string text)
    {
        var builder = new StringBuilder(text.Length);
        foreach (var c in text)
            builder.Append(c is >= ' ' and <= '~' ? c : '?');
        return builder.ToString();
    }

    private static IEnumerable<string> Wrap(string text, int width)
    {
        for (var i = 0; i < text.Length; i += width)
            yield return text.Substring(i, Math.Min(width, text.Length - i));
    }
}
