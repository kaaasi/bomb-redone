using System.Text;
using BombRedone.Formats;
using BombRedone.UI;
using BombRedone.UI.Screens;
using BombRedone.UI.Text;

namespace BombRedone.Desktop;

/// <summary>
/// Why a replay ended or cannot start; any key or mouse button ends the program. English and ASCII like
/// <see cref="MissingOriginalsScreen"/>.
/// </summary>
internal sealed class ReplayScreen : IScreen
{
    private const int Columns = Surface.OriginalWidth / BitmapFont.CellSize;
    private const byte TextColor = 1;

    /// <summary>Lines of the screen left for the message, between the title and the last line with a blank one each.</summary>
    private const int MaxLines = Surface.OriginalHeight / BitmapFont.CellSize - 4;

    /// <summary>The marker of <see cref="Mark"/>.</summary>
    private const string Marker = "REPLAY";

    private readonly GraphText _text;
    private bool _released;

    public ReplayScreen(BitmapFont font, string message)
    {
        ArgumentNullException.ThrowIfNull(font);
        ArgumentNullException.ThrowIfNull(message);
        _text = new GraphText(font) { Color = TextColor };
        Lines = [StartCheck.WindowTitle + " - Replay", "", .. Shortened(Wrap(message)), "", "Press any key to quit."];
    }

    public IReadOnlyList<string> Lines { get; }

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        // A key still held from the replay or the start does not close the message at once.
        var pressed = input.KeyPressed || input.Keys.Count > 0 || input.Mouse != MouseButtons.None;
        if (!_released)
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
        surface.Palette[0] = 0xFF000000;
        surface.Palette[TextColor] = 0xFFFFFFFF;
        var y = Math.Max(0, (surface.Height - Lines.Count * BitmapFont.CellSize) / 2);
        foreach (var line in Lines)
        {
            _text.OutTextXY(surface, 0, y, line);
            y += BitmapFont.CellSize;
        }
    }

    /// <summary>
    /// Writes "REPLAY" white on red into the bottom right corner of the picture shown. Only the copy for the window is marked,
    /// the screen of the game stays as it is.
    /// </summary>
    public static void Mark(Span<uint> rgba, int width, int height, BitmapFont font)
    {
        var left = width - Marker.Length * BitmapFont.CellSize;
        var top = height - BitmapFont.CellSize;
        for (var y = 0; y < BitmapFont.CellSize; y++)
        {
            for (var x = 0; x < Marker.Length * BitmapFont.CellSize; x++)
            {
                var set = font.IsSet((byte)Marker[x / BitmapFont.CellSize], x % BitmapFont.CellSize, y);
                rgba[(top + y) * width + left + x] = set ? 0xFFFFFFFF : 0xFF0000C0;
            }
        }
    }

    /// <summary>The lines that fit; dots at the end if there are more.</summary>
    private static IEnumerable<string> Shortened(IEnumerable<string> lines)
    {
        List<string> first = [.. lines.Take(MaxLines + 1)];
        if (first.Count > MaxLines)
        {
            first.RemoveAt(MaxLines);
            var last = first[^1];
            first[^1] = last[..Math.Min(last.Length, Columns - 3)] + "...";
        }

        return first;
    }

    private static IEnumerable<string> Wrap(string message)
    {
        var line = new StringBuilder();
        foreach (var word in message.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            // The substitute font has the characters 0-127 only.
            var rest = string.Concat(word.Select(c => c is > ' ' and <= '~' ? c : '?'));
            if (line.Length > 0 && line.Length + 1 + rest.Length > Columns)
            {
                yield return line.ToString();
                line.Clear();
            }

            if (line.Length > 0)
                line.Append(' ');
            var at = 0;
            for (; rest.Length - at > Columns; at += Columns)
                yield return rest.Substring(at, Columns);
            line.Append(rest, at, rest.Length - at);
        }

        if (line.Length > 0)
            yield return line.ToString();
    }
}
