using BombRedone.Core.Sound;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>What a program run takes from outside.</summary>
internal sealed record ProgramInputs
{
    /// <summary>Finds the original files (<see cref="GameData.Locate"/>).</summary>
    public required Func<GameData> Locate { get; init; }

    /// <summary>Checksums of the start check; null for those of the original (tests pass their own).</summary>
    public IReadOnlyDictionary<string, string>? ExpectedSha256 { get; init; }

    public required Func<DateTime> Clock { get; init; }

    /// <summary>The held-key table DS:452A of the keyboard now, with the keys the player has set (<see cref="HeldKeyTable"/>).</summary>
    public required Func<KeyBindings, bool[]> HeldScancodes { get; init; }

    /// <summary>The keys down now, for the choice of a key in the settings; null: none.</summary>
    public Func<IReadOnlyCollection<Keys>>? PressedKeys { get; init; }

    /// <summary>The gamepads now (<see cref="GamepadInput.Read"/>), asked only while the gamepad is switched on; null: there are none.</summary>
    public Func<PadInput?>? Gamepad { get; init; }

    public required char Drive { get; init; }

    /// <summary>Creates the tone output with the first main menu.</summary>
    public required Func<ISoundOutput> CreateOutput { get; init; }

    /// <summary>The tone output <see cref="PlaybackLoop"/> drives; null before it was created.</summary>
    public required Func<SpeakerOutput?> Speaker { get; init; }

    public required Action ResetElapsedTime { get; init; }

    public required TextWriter Errors { get; init; }

    /// <summary>Folder of the recordings; null: no recording.</summary>
    public string? RecordingFolder { get; init; }

    /// <summary>Folder of the settings (<see cref="SettingsMemory"/>); null: the default ones, nothing is kept.</summary>
    public string? SettingsFolder { get; init; }

    /// <summary>The window, for the settings; null: there is none (tests).</summary>
    public IPictureSwitches? Picture { get; init; }

    /// <summary>Creates the file of the recording; null for the disk (tests pass their own).</summary>
    public Func<string, Stream>? CreateRecording { get; init; }

    /// <summary>File to replay (<see cref="ProgramOptions.Replay"/>); null: play.</summary>
    public string? Replay { get; init; }
}

/// <summary>
/// A program run without the window: start check, then the game with its recording, or the replay of one. The window
/// (<see cref="DesktopGame"/>) gives time and input and shows the picture.
/// </summary>
/// <remarks>A replay writes no recording and changes nothing on the disk. It does not open the settings: the game goes on as
/// recorded, without the time they were open.</remarks>
internal sealed class ProgramRun : IDisposable
{
    private readonly PlaybackLoop _loop;
    private readonly ScreenHost _screens;
    private readonly TextWriter _errors;
    private readonly ProgramInputs _inputs;
    private readonly SettingsMemory _settings;
    private readonly SettingsPage _settingsPage;
    private readonly HeldBack _heldBack = new();

    /// <summary>The player has chosen "Settings" in the main menu; they open when the update is over.</summary>
    private bool _openSettings;

    private GameRecorder? _recorder;
    private bool _failed;
    private GameReplay? _replay;

    /// <summary>The message that ended the replay, null before.</summary>
    private ScreenHost? _message;

    public ProgramRun(ProgramInputs inputs)
    {
        ArgumentNullException.ThrowIfNull(inputs);
        _inputs = inputs;
        _errors = inputs.Errors;
        IsReplay = inputs.Replay is not null;
        _settings = new SettingsMemory(inputs.SettingsFolder, IsReplay, inputs.Errors);
        _settingsPage = new SettingsPage(_settings, inputs.Picture, ApplyVolume, PressedNow);
        string? refused = null;
        if (inputs.Replay is { } path)
            refused = Open(path);

        GameData? found = null;
        var (flow, first) = StartCheck.Create(inputs.Locate, data =>
        {
            found = data;
            return _replay is { } replay ? ReplayFlow(inputs, data, replay) : PlayFlow(inputs, data);
        }, inputs.Errors, inputs.ExpectedSha256);
        Flow = flow;
        _screens = new ScreenHost(first);
        _loop = new PlaybackLoop(_screens, flow, inputs.Speaker, inputs.ResetElapsedTime);
        // Without the original files their message comes first.
        if (flow is null || found is null)
            return;
        if (_replay is not null)
            refused = _replay.Header.Mismatch(RecordingHeader.Of(flow, found, _replay.Header.Drive));
        if (refused is not null)
            Stop("This recording cannot be replayed. " + refused, failed: true);
        else if (inputs.RecordingFolder is { } folder)
            _recorder?.Start(() => RecordingHeader.Of(flow, found, inputs.Drive), start => RecordingName = Path.GetFileName(
                RecordingFiles.Create(folder, inputs.Clock(), start, inputs.CreateRecording)));
    }

    /// <summary>The screens of the game; null if the start check failed.</summary>
    public GameFlow? Flow { get; }

    public bool IsReplay { get; }

    /// <summary>File name of the recording of this run; null if there is none (a replay, or it could not be started).</summary>
    public string? RecordingName { get; private set; }

    /// <summary>The game of a replay is shown (not the message at its end).</summary>
    public bool Replaying => IsReplay && _message is null && Flow is not null;

    /// <summary>What the window shows: the game, the settings over it or a message.</summary>
    public ScreenHost Shown => _message ?? _settingsPage.Shown ?? _screens;

    public bool IsRunning => Shown.IsRunning;

    /// <summary>The boss screen shows, the text mode 80 x 25 (640 x 400).</summary>
    public bool TextMode => _message is null && Flow?.BossKey.Boss is not null;

    /// <summary>1 without matching original files and after a replay that failed, otherwise that of the game.</summary>
    public int ExitCode => _message is not null ? _failed ? 1 : 0 : Flow?.ExitCode ?? 1;

    /// <summary>One update; in a replay time and input of the recording count, not these.</summary>
    public void Update(TimeSpan elapsed, ScreenInput input)
    {
        if (_message is not null)
        {
            _message.Update(elapsed, input);
            return;
        }

        if (_replay is not null && Flow is not null)
        {
            ReplayUpdate(_replay, Flow);
            return;
        }

        // Before the recording, so its replay needs no gamepad.
        input = input with { Pad = _settings.Current.Gamepad ? _inputs.Gamepad?.Invoke() : null };
        if (_settingsPage.Shown is not null)
        {
            if (!_settingsPage.Update(elapsed, input))
                CloseSettings(input);
            return;
        }

        input = _heldBack.Input(input, KeyboardNow, PressedNow);
        _recorder?.BeginUpdate(elapsed, input);
        var before = Flow?.BossKey.Inner;
        _loop.Update(elapsed, input);
        if (Flow is null)
            return;
        _recorder?.EndUpdate(Flow, _screens);
        // Left "Game Options" or "Sound Options", or START.
        if ((before, Flow.BossKey.Inner) is (OptionsScreen or SoundOptionsScreen, MenuScreen) or (MenuScreen, PlayerSelectScreen))
            SaveSettings();
        if (!_openSettings)
            return;
        _openSettings = false;
        _settingsPage.Open(_screens, Flow.DefaultFont.Font);
    }

    /// <summary>Stores the settings, with the options of the main menu if the player wants them remembered.</summary>
    private void SaveSettings()
    {
        var current = _settings.Current;
        _settings.Current = current with
        {
            Options = current.RememberOptions && Flow?.MenuConfig is { } config ? GameOptions.Of(config) : null,
        };
        _settings.Save();
    }

    private void CloseSettings(ScreenInput input)
    {
        SaveSettings();
        _heldBack.Start(KeyboardNow(), PressedNow(), input);
        _inputs.ResetElapsedTime();
    }

    /// <summary>Called for each picture (<see cref="PlaybackLoop.Picture"/>).</summary>
    public void Picture()
    {
        if (_message is null && _settingsPage.Shown is null)
            _loop.Picture();
    }

    /// <summary>The player closes the window.</summary>
    public void WindowClosed()
    {
        if (_settingsPage.Shown is not null)
            SaveSettings();
        if (Flow is not null)
            _recorder?.WindowClosed(Flow);
    }

    public void Dispose() => _recorder?.Dispose();

    private void ReplayUpdate(GameReplay replay, GameFlow flow)
    {
        try
        {
            var (elapsed, input) = replay.BeginUpdate(flow);
            _loop.Update(elapsed, input);
            replay.EndUpdate(flow, _screens);
        }
        catch (ReplayStoppedException e)
        {
            Stop(e.Message, e.Deviation);
        }
        catch (Exception e) when (replay.HasMore)
        {
            // The recorded run went on here. An error it ended with too comes through like in the game.
            Stop($"The replay deviates from the recording in update {replay.Updates}: {e.GetType().Name} {e.Message}", failed: true);
        }
    }

    private void Stop(string message, bool failed)
    {
        _failed = failed;
        _errors.WriteLine(message);
        _message = new ScreenHost(new ReplayScreen(Flow!.DefaultFont.Font, message));
    }

    /// <summary>Reads the recording; the reason if that fails.</summary>
    private string? Open(string path)
    {
        if (path.Length == 0)
            return $"No file was given after {ProgramOptions.ReplayParameter}.";
        try
        {
            _replay = new GameReplay(Recording.Load(path));
            return null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or ArgumentException
            or NotSupportedException)
        {
            return e.Message;
        }
        catch (OutOfMemoryException)
        {
            return "The recording needs more memory than there is.";
        }
    }

    /// <summary>The buttons of a turn while the gamepad is switched on.</summary>
    private PadBindings? PadBindingsNow() => _settings.Current.Gamepad ? _settings.Current.PadButtons : null;

    private void OpenSettings() => _openSettings = true;

    private bool[] KeyboardNow() => _inputs.HeldScancodes(_settings.Current.Keys);

    private IReadOnlyCollection<Keys> PressedNow() => _inputs.PressedKeys?.Invoke() ?? [];

    private bool[] Held() => _heldBack.Held(KeyboardNow());

    /// <summary>
    /// BOMB.CFG with the remembered options, as if they stood there: the recording gets them this way and its replay needs no
    /// settings. A damaged BOMB.CFG goes on as it is, the game deals with it.
    /// </summary>
    private byte[]? ReadConfig(GameData data)
    {
        var bytes = GameFlow.ReadConfig(data);
        if (_settings.Current is not { RememberOptions: true, Options: { } options })
            return bytes;
        try
        {
            return options.Over(bytes is null ? GameConfig.BombCfgDefaults : GameConfig.Read(bytes)).ToBytes();
        }
        catch (GameConfigException)
        {
            return bytes;
        }
    }

    private ISoundOutput CreateOutput()
    {
        var output = _inputs.CreateOutput();
        ApplyVolume();
        return output;
    }

    private void ApplyVolume()
    {
        if (_inputs.Speaker() is { } speaker)
            speaker.Volume = _settings.Current.Volume;
    }

    private GameFlow PlayFlow(ProgramInputs inputs, GameData data)
    {
        var recorder = _recorder = inputs.RecordingFolder is not null && !IsReplay ? new GameRecorder(inputs.Errors) : null;
        if (recorder is null)
        {
            return new GameFlow(() => data, inputs.Clock, CreateOutput, Held,
                d => new FolderSaveStorage(d.RootDirectory), ReadConfig, inputs.Drive, inputs.Errors)
            {
                OpenSettings = OpenSettings, Bindings = () => _settings.Current.Keys, Gamepad = PadBindingsNow,
            };
        }

        return new GameFlow(() => data, () => recorder.Clock(inputs.Clock()), () => recorder.Sound(CreateOutput()),
            () => recorder.Held(Held()), d => recorder.Storage(new FolderSaveStorage(d.RootDirectory)),
            d => recorder.Config(() => ReadConfig(d)), inputs.Drive, inputs.Errors)
        {
            OpenSettings = OpenSettings, Bindings = () => recorder.Bindings(_settings.Current.Keys),
            Gamepad = () => recorder.Gamepad(PadBindingsNow()),
        };
    }

    private GameFlow ReplayFlow(ProgramInputs inputs, GameData data, GameReplay replay) =>
        new(() => data, replay.Clock, () => replay.Sound(CreateOutput()), replay.Held, _ => replay.Storage(),
            _ => replay.Config(), replay.Header.Drive, inputs.Errors) 
        {
            Bindings = replay.Bindings, Gamepad = replay.Gamepad,
        };
}
