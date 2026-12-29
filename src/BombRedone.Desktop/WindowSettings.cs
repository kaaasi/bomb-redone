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
/// <param name="folder">Folder of the remake's own files (<see cref="UserData.Folder"/>).</param>
internal sealed class WindowMemory(string folder, bool isReplay, TextWriter errors)
{
    /// <summary>Name of the file; not one that <see cref="RecordingFiles"/> deletes.</summary>
    public const string FileName = "window.json";

    /// <summary>A file larger than this is not one of ours.</summary>
    private const long MaxLength = 64 * 1024;

    /// <summary>A draft older than this was left behind by a run that ended in the middle of <see cref="Save"/>.</summary>
    private static readonly TimeSpan DraftLife = TimeSpan.FromHours(1);

    private bool _off;

    /// <summary>The settings as they would be written now.</summary>
    public WindowSettings Current { get; private set; } = WindowSettings.Default;

    /// <summary>Reads the file; the default settings if that fails or the window does not fit on the displays.</summary>
    public WindowSettings Load(IReadOnlyList<DisplayArea> displays, int titleBar)
    {
        Current = WindowSettings.Default;
        try
        {
            if (new FileInfo(Path.Combine(folder, FileName)) is { Exists: true } file)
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

    /// <summary>The window cannot be asked: the default settings apply and the file stays as it is.</summary>
    public WindowSettings TurnOff(string reason)
    {
        _off = true;
        errors.WriteLine($"Fenstereinstellungen nicht verfügbar: {reason}");
        return Current = WindowSettings.Default;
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

    /// <summary>
    /// Writes a new file and puts it in the place of the old one, so that a half-written one never counts. The new file has
    /// the number of the process in its name: two games ending at the same time do not write into the same one.
    /// </summary>
    public void Save()
    {
        if (isReplay || _off)
            return;
        var path = Path.Combine(folder, FileName);
        var draft = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(draft, Current.ToJson());
            File.Move(draft, path, overwrite: true);
        }
        catch (Exception e) when (IsExpected(e))
        {
            errors.WriteLine($"Fenstereinstellungen nicht gespeichert: {e.Message}");
            Delete(draft);
        }

        DeleteOldDrafts();
    }

    private void DeleteOldDrafts()
    {
        try
        {
            foreach (var draft in Directory.GetFiles(folder, FileName + ".*.tmp"))
            {
                if (DateTime.UtcNow - File.GetLastWriteTimeUtc(draft) > DraftLife)
                    Delete(draft);
            }
        }
        catch (Exception e) when (IsExpected(e))
        {
            // The next run tries again.
        }
    }

    private static void Delete(string draft)
    {
        try
        {
            File.Delete(draft);
        }
        catch (Exception e) when (IsExpected(e))
        {
            // Left for a later run.
        }
    }

    private static bool IsExpected(Exception e) => e is IOException or UnauthorizedAccessException or SecurityException
        or FormatException or ArgumentException or NotSupportedException;
}

/// <summary>What <see cref="WindowControl"/> asks of the window of the game; a test puts its own in the place.</summary>
internal interface IGameWindow
{
    bool FullScreen { get; }

    /// <summary>Checks that everything below can be called.</summary>
    /// <exception cref="TypeLoadException">The window library or one of its functions is missing.</exception>
    void Link();

    IReadOnlyList<DisplayArea> Displays();

    int TitleBar();

    (DesktopArea Area, bool Maximized, bool Minimized) State();

    /// <summary>Size of the window before it is shown.</summary>
    void Prepare(int width, int height);

    /// <summary>
    /// Full screen on or off, with the size of the window without full screen. The picture has this size too until
    /// <see cref="Picture"/> is set.
    /// </summary>
    void ToggleFullScreen(int width, int height);

    /// <summary>Size of the picture the game draws; it must be that of the client area.</summary>
    (int Width, int Height) Picture { get; set; }

    void MoveTo(int x, int y);

    void Resize(int width, int height);

    /// <summary>Neither maximized nor minimized.</summary>
    void Restore();

    void Maximize();
}

/// <summary>Puts the window back as remembered, follows it during the run and switches full screen.</summary>
/// <param name="width">Width of the window without settings.</param>
/// <param name="height">Height of the window without settings.</param>
internal sealed class WindowControl(WindowMemory memory, IGameWindow window, int width, int height)
{
    /// <summary>Updates until a window just placed is taken as settled (<see cref="Follow"/>).</summary>
    public const int SettleUpdates = 10;

    /// <summary>The first update is still to come; it brings the state that needs a visible window.</summary>
    private bool _starting = true;

    private int _settling = SettleUpdates;

    /// <summary>The window library cannot be asked.</summary>
    private bool _blind;

    /// <summary>
    /// The window exists but is not shown yet: size and position from the settings. If the window library lacks something, the
    /// run goes on without settings; then <see cref="Follow"/> and the calls for a maximized window are not reached.
    /// </summary>
    public WindowSettings Start()
    {
        try
        {
            window.Link();
        }
        catch (TypeLoadException e) // DllNotFoundException, EntryPointNotFoundException
        {
            _blind = true;
            return memory.TurnOff(e.Message);
        }

        var settings = memory.Load(window.Displays(), window.TitleBar());
        if (settings.Window is { } area)
        {
            window.Prepare(area.Width, area.Height);
            window.MoveTo(area.X, area.Y);
        }

        return settings;
    }

    /// <summary>Once per update of the game, before the keys.</summary>
    public void Update()
    {
        if (!_starting)
        {
            Follow();
            FitPicture();
            return;
        }

        // Full screen or maximized as remembered, in the first update and so the same way as with the keyboard.
        _starting = false;
        if (memory.Current.FullScreen)
            Switch();
        else if (memory.Current.Maximized)
            window.Maximize();
        FitPicture();
    }

    /// <summary>Full screen on or off; off brings back the window from before, also that of an earlier run.</summary>
    public void ToggleFullScreen()
    {
        Switch();
        FitPicture();
    }

    /// <summary>
    /// The picture gets the size the window has now (#500). MonoGame gives it the size asked for with each switch and after
    /// that the size in the last event of the window. If there is none (the window had the size of the display before) or an
    /// old one comes last, the picture would stay too small or be cut off.
    /// </summary>
    private void FitPicture()
    {
        if (_blind)
            return;
        var (area, _, minimized) = window.State();
        var size = (area.Width, area.Height);
        if (!minimized && area is { Width: > 0, Height: > 0 } && window.Picture != size)
            window.Picture = size;
    }

    private void Switch()
    {
        if (!window.FullScreen)
        {
            window.ToggleFullScreen(width, height);
            return;
        }

        _settling = SettleUpdates;
        var before = memory.Current;
        var (oldWidth, oldHeight) = before.Window is { } old ? (old.Width, old.Height) : (width, height);
        window.ToggleFullScreen(oldWidth, oldHeight);
        if (before.Window is { } place)
            window.MoveTo(place.X, place.Y);
        if (!before.Maximized)
            return;
        // On Windows SDL has already maximized the window again when it left full screen. The size and position set since then
        // have made it small while it still counts as maximized, and Maximize alone would do nothing.
        window.Restore();
        window.Resize(oldWidth, oldHeight);
        if (before.Window is { } normal)
            window.MoveTo(normal.X, normal.Y);
        window.Maximize();
    }

    /// <summary>
    /// Remembers the window as the player leaves it, once it has settled after being placed. X11 window managers put the
    /// frame instead of the client area at the position asked for (seen with openbox: the window came 20 lower with each run)
    /// until they have told the size of the frame; then the position is set a second time.
    /// </summary>
    private void Follow()
    {
        if (_blind || window.FullScreen)
            return;
        var (area, maximized, minimized) = window.State();
        if (_settling > 0)
        {
            if (--_settling == 0 && !maximized && !minimized && memory.Current.Window is { } placed
                && (area.X, area.Y) != (placed.X, placed.Y))
                window.MoveTo(placed.X, placed.Y);
            return;
        }

        memory.Follow(area, maximized, minimized, window.Displays);
    }
}
