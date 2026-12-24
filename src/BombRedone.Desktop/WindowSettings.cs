using System.Security;
using System.Text.Json;

namespace BombRedone.Desktop;

/// <summary>A rectangle on the desktop in the units of the window system.</summary>
internal readonly record struct DesktopArea(int X, int Y, int Width, int Height)
{
    private long Right => (long)X + Width;

    private long Bottom => (long)Y + Height;

    public bool Contains(DesktopArea other) =>
        other.X >= X && other.Y >= Y && other.Right <= Right && other.Bottom <= Bottom;

    /// <summary>Width of the part of <paramref name="other"/> that lies here; 0 if none does.</summary>
    public int SharedWidth(DesktopArea other) =>
        Math.Min(Bottom, other.Bottom) > Math.Max(Y, other.Y)
            ? (int)Math.Max(0, Math.Min(Right, other.Right) - Math.Max(X, other.X))
            : 0;
}

/// <summary>A display: its whole area and the part without task bar.</summary>
internal readonly record struct DisplayArea(DesktopArea Bounds, DesktopArea Usable);

/// <summary>
/// What the window looks like, remembered from one program run to the next (E1). It is no input of the game: the recording
/// does not contain it and a replay does not depend on it.
/// </summary>
internal sealed record WindowSettings
{
    /// <summary>Smallest size remembered, the picture 1:1; below it the window shows only a part.</summary>
    public const int MinWidth = 320, MinHeight = 200;

    /// <summary>Limits of a sensible size and position.</summary>
    private const int MaxSize = 32_767, MaxPosition = 100_000;

    private const int Version = 1;

    /// <summary>Width of the title bar that must be on a display so that the player can take hold of the window.</summary>
    private const int Grip = 64;

    /// <summary>The settings without a file: window of the default size in the middle, 4:3 correction on.</summary>
    public static readonly WindowSettings Default = new();

    /// <summary>
    /// Client area of the window when it is neither maximized nor full screen; null: default size in the middle.
    /// </summary>
    public DesktopArea? Window { get; init; }

    /// <summary>Areas of the displays <see cref="Window"/> lay on.</summary>
    public IReadOnlyList<DesktopArea> Displays { get; init; } = [];

    public bool Maximized { get; init; }

    public bool FullScreen { get; init; }

    public bool AspectCorrection { get; init; } = true;

    public static bool IsSensible(DesktopArea window) =>
        window is { Width: >= MinWidth and <= MaxSize, Height: >= MinHeight and <= MaxSize,
            X: >= -MaxPosition and <= MaxPosition, Y: >= -MaxPosition and <= MaxPosition };

    /// <summary>
    /// The window can be put back: it lies on one display as a whole, or all displays it lay on are still the same and its
    /// title bar can be reached. Otherwise a display is gone or has become smaller.
    /// </summary>
    /// <param name="titleBar">Height of the title bar above the client area.</param>
    public bool FitsOn(IReadOnlyList<DisplayArea> displays, int titleBar)
    {
        if (Window is not { } window)
            return true;
        var framed = window with { Y = window.Y - titleBar, Height = window.Height + titleBar };
        if (displays.Any(d => d.Usable.Contains(framed)))
            return true;
        var title = framed with { Height = Math.Max(titleBar, 1) };
        return Displays.Count > 0 && Displays.All(old => displays.Any(d => d.Bounds == old))
            && displays.Any(d => d.Usable.SharedWidth(title) >= Grip);
    }

    public byte[] ToJson()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", Version);
            json.WritePropertyName("window");
            if (Window is { } window)
                Write(json, window);
            else
                json.WriteNullValue();
            json.WriteStartArray("displays");
            foreach (var display in Displays)
                Write(json, display);
            json.WriteEndArray();
            json.WriteBoolean("maximized", Maximized);
            json.WriteBoolean("fullScreen", FullScreen);
            json.WriteBoolean("aspectCorrection", AspectCorrection);
            json.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <exception cref="FormatException">Damaged, incomplete, of another version or without sense.</exception>
    public static WindowSettings Parse(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.GetProperty("version").GetInt32() != Version)
                throw new FormatException("unknown version");
            var window = root.GetProperty("window");
            var settings = new WindowSettings
            {
                Window = window.ValueKind == JsonValueKind.Null ? null : Read(window),
                Displays = [.. root.GetProperty("displays").EnumerateArray().Select(Read)],
                Maximized = root.GetProperty("maximized").GetBoolean(),
                FullScreen = root.GetProperty("fullScreen").GetBoolean(),
                AspectCorrection = root.GetProperty("aspectCorrection").GetBoolean(),
            };
            return settings.Window is not { } area || IsSensible(area)
                ? settings
                : throw new FormatException("window without a sensible size or position");
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new FormatException(e.Message, e);
        }
    }

    private static DesktopArea Read(JsonElement area) => new(area.GetProperty("x").GetInt32(),
        area.GetProperty("y").GetInt32(), area.GetProperty("width").GetInt32(), area.GetProperty("height").GetInt32());

    private static void Write(Utf8JsonWriter json, DesktopArea area)
    {
        json.WriteStartObject();
        json.WriteNumber("x", area.X);
        json.WriteNumber("y", area.Y);
        json.WriteNumber("width", area.Width);
        json.WriteNumber("height", area.Height);
        json.WriteEndObject();
    }
}

/// <summary>
/// Reads the settings at the start, follows the window during the run and writes them at the end. Failing to read or write
/// never stops the game. A replay reads them but does not write.
/// </summary>
/// <param name="folder">Folder of the remake's own files (<see cref="RecordingFiles.DefaultFolder"/>); null: nothing is
/// remembered.</param>
internal sealed class WindowMemory(string? folder, bool isReplay, TextWriter errors)
{
    /// <summary>Name of the file; not one that <see cref="RecordingFiles"/> deletes.</summary>
    public const string FileName = "window.json";

    /// <summary>A file larger than this is not one of ours.</summary>
    private const long MaxLength = 64 * 1024;

    /// <summary>The settings as they would be written now.</summary>
    public WindowSettings Current { get; private set; } = WindowSettings.Default;

    /// <summary>Reads the file; the default settings if that fails or the window does not fit on the displays.</summary>
    public WindowSettings Load(IReadOnlyList<DisplayArea> displays, int titleBar)
    {
        Current = WindowSettings.Default;
        try
        {
            if (folder is not null && new FileInfo(Path.Combine(folder, FileName)) is { Exists: true } file)
            {
                if (file.Length > MaxLength)
                    throw new FormatException("too large");
                var read = WindowSettings.Parse(File.ReadAllText(file.FullName));
                if (read.FitsOn(displays, titleBar))
                    Current = read;
            }
        }
        catch (Exception e) when (IsExpected(e))
        {
            errors.WriteLine($"Fenstereinstellungen nicht gelesen: {e.Message}");
        }

        return Current;
    }

    /// <summary>
    /// The window as it is now, when it is not full screen. Full screen, maximized and minimized windows keep the area from
    /// before.
    /// </summary>
    /// <param name="displays">Asked only if the area has changed.</param>
    public void Follow(DesktopArea window, bool maximized, bool minimized, Func<IReadOnlyList<DisplayArea>> displays)
    {
        if (minimized)
            return;
        if (Current.Maximized != maximized)
            Current = Current with { Maximized = maximized };
        if (maximized || window == Current.Window || !WindowSettings.IsSensible(window))
            return;
        Current = Current with
        {
            Window = window,
            Displays = [.. displays().Select(d => d.Bounds).Where(d => d.SharedWidth(window) > 0)],
        };
    }

    public void Switch(bool fullScreen, bool aspectCorrection)
    {
        if (Current.FullScreen != fullScreen || Current.AspectCorrection != aspectCorrection)
            Current = Current with { FullScreen = fullScreen, AspectCorrection = aspectCorrection };
    }

    /// <summary>Writes a new file and puts it in the place of the old one, so that a half-written one never counts.</summary>
    public void Save()
    {
        if (folder is null || isReplay)
            return;
        var path = Path.Combine(folder, FileName);
        var draft = path + ".tmp";
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(draft, Current.ToJson());
            File.Move(draft, path, overwrite: true);
        }
        catch (Exception e) when (IsExpected(e))
        {
            errors.WriteLine($"Fenstereinstellungen nicht gespeichert: {e.Message}");
        }
    }

    private static bool IsExpected(Exception e) => e is IOException or UnauthorizedAccessException or SecurityException
        or FormatException or ArgumentException or NotSupportedException;
}
