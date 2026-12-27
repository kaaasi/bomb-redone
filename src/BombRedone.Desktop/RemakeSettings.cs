using System.Security;
using System.Text.Json;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>
/// The options of the game the remake remembers if the player wants that (R9-D3 = B): those of "Game Options" ("Cycle Delay" is
/// the palette speed) and "Sound Options" and the number of games. They are taken from the main menu only, so nothing
/// changed within a battle is among them.
/// </summary>
internal sealed record GameOptions
{
    private readonly GameConfig _config;

    private GameOptions(GameConfig config) => _config = config;

    /// <summary>The options of <paramref name="config"/>; its other values do not count.</summary>
    public static GameOptions Of(GameConfig config) => new(Put(config, new GameConfig()));

    /// <summary><paramref name="config"/> with these options.</summary>
    public GameConfig Over(GameConfig config) => Put(_config, config);

    private static GameConfig Put(GameConfig options, GameConfig config) => config with
    {
        CrumblePercent = options.CrumblePercent, Wall = options.Wall, ShotTrail = options.ShotTrail,
        InvisibleShot = options.InvisibleShot, TanksFall = options.TanksFall, ComputersBuy = options.ComputersBuy,
        Background = options.Background, Wind = options.Wind, PaletteSpeed = options.PaletteSpeed, TeamPlay = options.TeamPlay,
        SoundEffects = options.SoundEffects, FlySound = options.FlySound, GamesToPlay = options.GamesToPlay,
    };

    public void Write(Utf8JsonWriter json)
    {
        json.WriteStartObject();
        json.WriteNumber("crumblePercent", _config.CrumblePercent);
        json.WriteNumber("walls", (int)_config.Wall);
        json.WriteBoolean("trailVisible", _config.ShotTrail);
        json.WriteBoolean("ballInvisible", _config.InvisibleShot);
        json.WriteBoolean("tanksFall", _config.TanksFall);
        json.WriteBoolean("computersBuy", _config.ComputersBuy);
        json.WriteNumber("background", _config.Background);
        json.WriteNumber("wind", (int)_config.Wind);
        json.WriteNumber("cycleDelay", _config.PaletteSpeed);
        json.WriteBoolean("teamPlay", _config.TeamPlay);
        json.WriteBoolean("soundEffects", _config.SoundEffects);
        json.WriteBoolean("flySound", _config.FlySound);
        json.WriteNumber("games", _config.GamesToPlay);
        json.WriteEndObject();
    }

    /// <summary>Numbers may be all that BOMB.CFG can hold (16 bits): the game does not check them there either.</summary>
    public static GameOptions Read(JsonElement json)
    {
        int Number(string name) => json.GetProperty(name).GetInt16();
        bool Flag(string name) => json.GetProperty(name).GetBoolean();
        return new GameOptions(new GameConfig
        {
            CrumblePercent = Number("crumblePercent"), Wall = (WallSetting)Number("walls"), ShotTrail = Flag("trailVisible"),
            InvisibleShot = Flag("ballInvisible"), TanksFall = Flag("tanksFall"), ComputersBuy = Flag("computersBuy"),
            Background = Number("background"), Wind = (WindSetting)Number("wind"), PaletteSpeed = Number("cycleDelay"),
            TeamPlay = Flag("teamPlay"), SoundEffects = Flag("soundEffects"), FlySound = Flag("flySound"),
            GamesToPlay = Number("games"),
        });
    }
}

/// <summary>
/// The settings of the remake (E3, decisions R9-D2 to R9-D4), remembered from one program run to the next. Full screen and
/// 4:3 correction are kept with the window (<see cref="WindowSettings"/>).
/// </summary>
internal sealed record RemakeSettings
{
    public const int MaxVolume = 100;

    private const int Version = 1;

    /// <summary>The settings without a file: the game as the original plays it.</summary>
    public static readonly RemakeSettings Default = new();

    /// <summary>Volume of the sound device in percent.</summary>
    public int Volume { get; init; } = MaxVolume;

    /// <summary>The keys of a turn.</summary>
    public KeyBindings Keys { get; init; } = KeyBindings.Original;

    /// <summary>The gamepad is used (E4, decision R9-D6: off at first).</summary>
    public bool Gamepad { get; init; }

    /// <summary>The buttons of a turn.</summary>
    public PadBindings PadButtons { get; init; } = PadBindings.Original;

    /// <summary>The options of the game are remembered from one run to the next.</summary>
    public bool RememberOptions { get; init; }

    /// <summary>The options to start with; null: none remembered. Without <see cref="RememberOptions"/> they do not count.</summary>
    public GameOptions? Options { get; init; }

    public byte[] ToJson()
    {
        using var stream = new MemoryStream();
        using (var json = new Utf8JsonWriter(stream, new JsonWriterOptions { Indented = true }))
        {
            json.WriteStartObject();
            json.WriteNumber("version", Version);
            json.WriteNumber("volume", Volume);
            json.WriteStartObject("keys");
            foreach (var (action, key) in Keys.Changed)
                json.WriteString(action.ToString(), key.ToString());
            json.WriteEndObject();
            json.WriteBoolean("gamepad", Gamepad);
            json.WriteStartObject("gamepadButtons");
            foreach (var (action, button) in PadButtons.Changed)
                json.WriteString(action.ToString(), button.ToString());
            json.WriteEndObject();
            json.WriteBoolean("rememberOptions", RememberOptions);
            json.WritePropertyName("options");
            if (RememberOptions && Options is { } options)
                options.Write(json);
            else
                json.WriteNullValue();
            json.WriteEndObject();
        }

        return stream.ToArray();
    }

    /// <exception cref="FormatException">Damaged, incomplete, of another version or without sense.</exception>
    public static RemakeSettings Parse(string text)
    {
        try
        {
            using var document = JsonDocument.Parse(text);
            var root = document.RootElement;
            if (root.GetProperty("version").GetInt32() != Version)
                throw new FormatException("unknown version");
            var volume = root.GetProperty("volume").GetInt32();
            if (volume is < 0 or > MaxVolume)
                throw new FormatException("volume out of range");
            var options = root.GetProperty("options");
            return new RemakeSettings
            {
                Volume = volume,
                Keys = KeyBindings.Of(root.GetProperty("keys").EnumerateObject()
                    .Select(p => (Named<TurnKey>(p.Name), Named<Keys>(p.Value.GetString())))),
                // Files written before there was a gamepad do not have these two.
                Gamepad = root.TryGetProperty("gamepad", out var gamepad) && gamepad.GetBoolean(),
                PadButtons = root.TryGetProperty("gamepadButtons", out var buttons)
                    ? PadBindings.Of(buttons.EnumerateObject()
                        .Select(p => (Named<PadAction>(p.Name), Named<PadButtons>(p.Value.GetString()))))
                    : PadBindings.Original,
                RememberOptions = root.GetProperty("rememberOptions").GetBoolean(),
                Options = options.ValueKind == JsonValueKind.Null ? null : GameOptions.Read(options),
            };
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException)
        {
            throw new FormatException(e.Message, e);
        }
    }

    /// <summary>The value called exactly <paramref name="name"/>; no numbers.</summary>
    private static T Named<T>(string? name) where T : struct, Enum =>
        Enum.TryParse<T>(name, out var value) && value.ToString() == name
            ? value
            : throw new FormatException("an unknown name");
}

/// <summary>
/// Reads the settings at the start and writes them when they have changed, in the way of <see cref="WindowMemory"/>. Failing
/// to read or write never stops the game. A replay reads them but does not write.
/// </summary>
internal sealed class SettingsMemory
{
    /// <summary>Name of the file; not one that <see cref="RecordingFiles"/> or <see cref="ReportFiles"/> deletes.</summary>
    public const string FileName = "settings.json";

    /// <summary>A file larger than this is not one of ours.</summary>
    private const long MaxLength = 64 * 1024;

    /// <summary>A draft older than this was left behind by a run that ended in the middle of <see cref="Save"/>.</summary>
    private static readonly TimeSpan DraftLife = TimeSpan.FromHours(1);

    private readonly string? _folder;
    private readonly bool _isReplay;
    private readonly TextWriter _errors;

    /// <summary>What the file holds, or the default settings.</summary>
    private byte[] _stored;

    /// <param name="folder">Folder of the remake's own files (<see cref="UserData.Folder"/>); null: nothing is read or written.</param>
    public SettingsMemory(string? folder, bool isReplay, TextWriter errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        _folder = folder;
        _isReplay = isReplay;
        _errors = errors;
        Current = Load();
        _stored = Current.ToJson();
    }

    public RemakeSettings Current { get; set; }

    private RemakeSettings Load()
    {
        if (_folder is null)
            return RemakeSettings.Default;
        try
        {
            if (new FileInfo(Path.Combine(_folder, FileName)) is not { Exists: true } file)
                return RemakeSettings.Default;
            return file.Length <= MaxLength
                ? RemakeSettings.Parse(File.ReadAllText(file.FullName))
                : throw new FormatException("too large");
        }
        catch (Exception e) when (IsExpected(e))
        {
            _errors.WriteLine($"Einstellungen nicht gelesen: {e.Message}");
            return RemakeSettings.Default;
        }
    }

    /// <summary>Writes the settings if they are not those of the file: a new file takes the place of the old one.</summary>
    public void Save()
    {
        var data = Current.ToJson();
        if (_isReplay || _folder is null || data.AsSpan().SequenceEqual(_stored))
            return;
        var path = Path.Combine(_folder, FileName);
        var draft = $"{path}.{Environment.ProcessId}.tmp";
        try
        {
            Directory.CreateDirectory(_folder);
            File.WriteAllBytes(draft, data);
            File.Move(draft, path, overwrite: true);
            _stored = data;
        }
        catch (Exception e) when (IsExpected(e))
        {
            _errors.WriteLine($"Einstellungen nicht gespeichert: {e.Message}");
            Delete(draft);
        }

        DeleteOldDrafts(_folder);
    }

    private static void DeleteOldDrafts(string folder)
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
