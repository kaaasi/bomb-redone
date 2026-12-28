using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>What the game showed and played in one update.</summary>
internal readonly record struct UpdateTrace(uint? Seed, ulong Screen, ulong Sound, bool Running);

/// <summary>
/// Tone output of a simulated device: keeps a checksum of all commands and lets a computer's shot wait for times over 0 that
/// change with each question, like SampleQueue.SoundLeft of a real device.
/// </summary>
internal sealed class UnsteadyOutput(int seed) : IPlaybackSoundOutput
{
    private readonly Random _random = new(seed);

    public ulong Checksum { get; private set; } = 14695981039346656037;

    public int Commands { get; private set; }

    /// <summary>Answers of TurnEnded over 0.</summary>
    public HashSet<TimeSpan> Waits { get; } = [];

    /// <summary>Number of the command at which the output fails like a defect in the game; 0: never.</summary>
    public int FailAt { get; init; }

    public void Play(SoundCommand command) => Note(((ulong)command.Kind << 32) | (uint)command.Value);

    public void Pause(TimeSpan time) => Note(1UL << 40 ^ (ulong)time.Ticks);

    public void Play(SoundCommand command, TimeSpan time)
    {
        Play(command);
        Note((ulong)time.Ticks);
    }

    public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0)
    {
        foreach (var tone in tones)
            Play(tone);
        Note((ulong)(gate?.Ticks ?? -1));
        Note((ulong)time.Ticks ^ BitConverter.DoubleToUInt64Bits(growth));
    }

    public void StartPlayback() => Note(1UL << 41);

    public TimeSpan TurnEnded(PlayerControl control)
    {
        if (control != PlayerControl.Computer || _random.Next(4) == 0)
            return TimeSpan.Zero;
        var wait = TimeSpan.FromTicks(_random.NextInt64(1, 3_000_000));
        Waits.Add(wait);
        return wait;
    }

    private void Note(ulong value)
    {
        if (++Commands == FailAt)
            Fail();
        Checksum = unchecked((Checksum ^ value) * 1099511628211);
    }

    /// <summary>A method of its own that is never inlined, so that a stack trace always names it.</summary>
    [MethodImpl(MethodImplOptions.NoInlining)]
    public static void Fail() => throw new InvalidOperationException("Simulated defect.");
}

/// <summary>
/// Plays by the screen shown: starts a battle (menu, player selection) or loads GAME, plays the turns of people with random
/// keys and mouse moves, leaves shops and ratings. The same seed plays the same.
/// </summary>
internal sealed class RandomPlayer(int seed)
{
    private readonly Random _random = new(seed);
    private readonly bool[] _held = new bool[Scancode.Count];
    private readonly Queue<ushort> _script = new();
    private bool _menuDone, _selectionDone;
    private int _holdFor;
    private int _mouseX = 320, _mouseY = 100;

    /// <summary>Loads GAME.TWS instead of starting a battle.</summary>
    public bool Loads { get; init; }

    /// <summary>Kind of the computer opponents in the list, one per player from the first on.</summary>
    public IReadOnlyList<int> Computers { get; init; } = [];

    /// <summary>Updates in which F10 is typed; the space bar follows 20 updates later.</summary>
    public IReadOnlyCollection<int> BossAt { get; init; } = [];

    /// <summary>Updates in which F1 is typed.</summary>
    public IReadOnlyCollection<int> HelpAt { get; init; } = [];

    /// <summary>Esc instead of the space bar on the boss screen: saves BOSS and ends the program.</summary>
    public bool BossEnds { get; init; }

    /// <summary>Saves in the dialog "SAVE GAME" at the first rating.</summary>
    public bool Saves { get; init; }

    private bool _saved;

    private static readonly int[] TurnKeys =
        [Scancode.Left, Scancode.Right, Scancode.Up, Scancode.Down, Scancode.PageUp, Scancode.PageDown, Scancode.Tab,
            Scancode.LeftShift, Scancode.I, Scancode.Space, Scancode.Space];

    /// <summary>The keyboard as it is at this moment; it may change between two questions of one update.</summary>
    public bool[] Held()
    {
        if (_random.Next(200) == 0)
            _held[Scancode.G] = !_held[Scancode.G];
        return [.. _held];
    }

    public ScreenInput Next(int update, GameFlow flow)
    {
        if (BossAt.Contains(update))
            return Typed(BossKeyScreen.F10);
        if (HelpAt.Contains(update))
            return Typed(KeyHelpKeyScreen.F1);
        if (flow.BossKey.Boss is not null)
            return BossAt.Contains(update - 20) ? Typed(BossEnds ? BiosKey.Escape : BiosKey.Space) : ScreenInput.None;
        if (_script.Count > 0)
            return Typed(_script.Dequeue());
        switch (flow.BossKey.Inner)
        {
            case TitleScreen:
                return new ScreenInput(KeyPressed: true);
            case MenuScreen when !_menuDone:
                _menuDone = true;
                Script(Loads ? [BiosKey.Char('l')] : [BiosKey.Down, BiosKey.Down, BiosKey.Down, BiosKey.Down, BiosKey.Enter]);
                return ScreenInput.None;
            case LoadDialog:
                return Typed(BiosKey.Enter);
            case PlayerSelectScreen when !_selectionDone:
                _selectionDone = true;
                foreach (var kind in Computers)
                {
                    Script(BiosKey.Char('c'));
                    Script([.. Enumerable.Repeat(BiosKey.Up, 7), .. Enumerable.Repeat(BiosKey.Down, kind), BiosKey.Enter]);
                    Script(BiosKey.Right);
                }

                Script(BiosKey.Char('s'));
                return ScreenInput.None;
            case ShopScreen:
                return update % 3 == 0
                    ? Typed(BiosKey.Escape)
                    : new ScreenInput(Mouse: update % 3 == 1 ? MouseButtons.Left : MouseButtons.None)
                    {
                        MouseX = 2 * (ShopScreen.DoneLeft + 5), MouseY = ShopScreen.ButtonTop + 4,
                    };
            case ScoreScreen when Saves && !_saved:
                _saved = true;
                Script(BiosKey.Char('s'));
                return ScreenInput.None;
            case SaveDialog:
                return Typed(BiosKey.Char('s'));
            case PlayfieldRoundScreen:
                return Turn();
            default:
                return update % 40 == 0 ? Typed(BiosKey.Char('x')) : ScreenInput.None;
        }
    }

    private ScreenInput Turn()
    {
        if (_holdFor-- <= 0)
        {
            Array.Clear(_held);
            _holdFor = _random.Next(1, 25);
            if (_random.Next(3) > 0)
                _held[TurnKeys[_random.Next(TurnKeys.Length)]] = true;
        }

        if (_random.Next(2) == 0)
        {
            _mouseX = Math.Clamp(_mouseX + _random.Next(-40, 41), 0, 639);
            _mouseY = Math.Clamp(_mouseY + _random.Next(-15, 16), 0, 199);
        }

        var buttons = _random.Next(20) == 0 ? (MouseButtons)_random.Next(1, 4) : MouseButtons.None;
        return new ScreenInput(false, _random.Next(50) == 0, buttons) { MouseX = _mouseX, MouseY = _mouseY };
    }

    private void Script(params ushort[] keys)
    {
        foreach (var key in keys)
            _script.Enqueue(key);
    }

    private static ScreenInput Typed(ushort key) => new(KeyPressed: true) { Keys = [key] };
}

/// <summary>
/// Program runs as the window makes them (<see cref="ProgramRun"/>) in a temporary folder with the original files or
/// synthetic ones; the recordings go to a folder next to it.
/// </summary>
internal sealed class ReplayRig : IDisposable
{
    public static readonly TimeSpan Frame = TimeSpan.FromTicks(166_667);

    private readonly string _root = Directory.CreateTempSubdirectory("bomb-replay-").FullName;
    private readonly Dictionary<string, string>? _expected;
    private readonly HeldKeyTable _table = new();
    private readonly Surface _surface = new();
    private readonly Surface _text = new(BossScreen.Width, BossScreen.Height);

    /// <param name="withData">With copies of the original files, otherwise synthetic files that only pass the start check.</param>
    public ReplayRig(bool withData)
    {
        Directory.CreateDirectory(Game);
        if (!withData)
            _expected = [];
        foreach (var name in GameDataCheck.RequiredFiles)
        {
            if (withData)
            {
                File.Copy(TestGameData.Load().Require(name), Path.Combine(Game, name));
                continue;
            }

            byte[] bytes = [(byte)name.Length, (byte)name[4], 7];
            File.WriteAllBytes(Path.Combine(Game, name), bytes);
            _expected![name] = Convert.ToHexStringLower(SHA256.HashData(bytes));
        }
    }

    /// <summary>The folder of the original files and the saved games.</summary>
    public string Game => Path.Combine(_root, "game");

    /// <summary>The folder of the recordings; another one is not deleted with the rig.</summary>
    public string Recordings
    {
        get => field ?? Path.Combine(_root, "own");
        init;
    }

    /// <summary>The folder of the settings; it exists only once a test or a run has written them.</summary>
    public string Settings => Path.Combine(_root, "settings");

    public string SettingsFile => Path.Combine(Settings, SettingsMemory.FileName);

    /// <summary>Settings a run before this one has left.</summary>
    public void PutSettings(RemakeSettings settings)
    {
        Directory.CreateDirectory(Settings);
        File.WriteAllBytes(SettingsFile, settings.ToJson());
    }

    public string OnlyRecording => Assert.Single(Directory.GetFiles(Recordings));

    public StringWriter Errors { get; } = new();

    /// <summary>Screens of the last <see cref="Play"/> in the order they came.</summary>
    public List<string> Visited { get; } = [];

    public int ElapsedResets { get; private set; }

    public void Dispose() => Directory.Delete(_root, recursive: true);

    public void PutSave(string stand) => File.Copy(SavedGames.Path(stand + ".TWS"), Path.Combine(Game, "GAME.TWS"));

    /// <summary>A program run; with <paramref name="replay"/> that of a recording.</summary>
    /// <param name="keyboard">The keys down now, instead of the table <paramref name="held"/>.</param>
    /// <param name="gamepad">The gamepads; asked only while the settings have the gamepad on.</param>
    public ProgramRun Start(ISoundOutput output, Func<bool[]>? held = null, string? replay = null, bool record = true,
        DateTime? clock = null, Func<string, Stream>? create = null,
        Func<IReadOnlyCollection<Keys>>? keyboard = null, Func<PadInput?>? gamepad = null) =>
        new(Inputs(output, held, replay, record, clock, create, keyboard, gamepad));

    /// <summary>What <see cref="Start"/> gives the program run.</summary>
    public ProgramInputs Inputs(ISoundOutput output, Func<bool[]>? held = null, string? replay = null, bool record = true,
        DateTime? clock = null, Func<string, Stream>? create = null,
        Func<IReadOnlyCollection<Keys>>? keyboard = null, Func<PadInput?>? gamepad = null) => new()
        {
            Locate = () => new GameData(Game),
            ExpectedSha256 = _expected,
            Clock = () => clock ?? FlowRun.Clock,
            HeldScancodes = keyboard is null ? _ => held?.Invoke() ?? new bool[Scancode.Count] : b => _table.Held(keyboard(), b),
            PressedKeys = keyboard,
            Gamepad = gamepad,
            Drive = 'C',
            CreateOutput = () => output,
            Speaker = () => output as SpeakerOutput,
            ResetElapsedTime = () => ElapsedResets++,
            Errors = Errors,
            RecordingFolder = record ? Recordings : null,
            SettingsFolder = Settings,
            CreateRecording = create,
            Replay = replay,
        };

    public UpdateTrace Trace(ProgramRun run, UnsteadyOutput output)
    {
        var surface = run.TextMode ? _text : _surface;
        run.Shown.Draw(surface);
        return new UpdateTrace(run.Flow!.Random?.Seed, unchecked(RecordingHash.Short(surface.Pixels) * 31
            + RecordingHash.Short(MemoryMarshal.AsBytes(surface.Palette.AsSpan()))), output.Checksum, run.IsRunning);
    }

    /// <summary>Plays at most <paramref name="updates"/> updates with a time that changes a little now and then.</summary>
    public List<UpdateTrace> Play(ProgramRun run, RandomPlayer player, UnsteadyOutput output, int updates,
        int first = 1)
    {
        var trace = new List<UpdateTrace>();
        Visited.Clear();
        for (var i = first; i < first + updates && run.IsRunning; i++)
        {
            run.Update(i % 97 == 0 ? Frame * 3 + TimeSpan.FromTicks(i) : Frame, player.Next(i, run.Flow!));
            run.Picture();
            trace.Add(Trace(run, output));
            var name = run.TextMode ? nameof(BossScreen) : run.Flow!.BossKey.Inner.GetType().Name;
            if (Visited.Count == 0 || Visited[^1] != name)
                Visited.Add(name);
        }

        return trace;
    }

    /// <summary>Replays until the message comes; the input of the window is noise and must not count.</summary>
    public List<UpdateTrace> Replay(ProgramRun run, UnsteadyOutput output)
    {
        var trace = new List<UpdateTrace>();
        while (true)
        {
            run.Update(TimeSpan.FromMilliseconds(1), new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Escape], MouseX = 5 });
            if (!run.Replaying)
                return trace;
            run.Picture();
            trace.Add(Trace(run, output));
        }
    }

    public static string Message(ProgramRun run) =>
        string.Join(' ', Assert.IsType<ReplayScreen>(run.Shown.Current).Lines.Where(l => l.Length > 0));

    /// <summary>Names, contents and times of all files.</summary>
    public string Snapshot()
    {
        var text = new StringBuilder();
        foreach (var file in Directory.EnumerateFileSystemEntries(_root, "*", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
        {
            text.Append(file).Append(' ').Append(File.GetLastWriteTimeUtc(file).Ticks);
            if (File.Exists(file))
                text.Append(' ').Append(Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(file))));
            text.AppendLine();
        }

        return text.ToString();
    }
}

/// <summary>Copies a recording with some records changed and all checksums right.</summary>
internal static class RecordingCopy
{
    public static void Write(string from, string to, Func<RecordKind, byte[], byte[]> change)
    {
        var recording = Recording.Load(from);
        using var writer = new RecordingWriter(File.Create(to));
        var header = new PayloadWriter();
        recording.Header.Write(header);
        writer.Write(RecordKind.Header, change(RecordKind.Header, header.Written.ToArray()));
        for (var i = 0; i < recording.Count; i++)
            writer.Write(recording.KindOf(i), change(recording.KindOf(i), recording.PayloadOf(i).ToArray()));
    }
}
