using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>
/// Records a program run: everything <see cref="GameFlow"/> takes from outside goes through here and is with the operating
/// system before the game uses it (#450), so a run that crashes can be replayed up to the crash (<see cref="GameReplay"/>).
/// </summary>
/// <remarks>
/// The answers go through unchanged. If writing fails (rights, full disk), the recording ends there and the game goes on.
/// </remarks>
internal sealed class GameRecorder : IDisposable
{
    private readonly TextWriter _errors;
    private readonly PayloadWriter _payload = new();
    private readonly CheckpointTaker _checkpoints = new();
    private readonly List<int> _held = [];
    private RecordingWriter? _writer;
    private bool _heldKnown;
    private long _elapsed;
    private int _mouseX, _mouseY;
    private PadButtons? _pad;
    private int _updates;

    /// <param name="errors">Told once if the recording cannot be written.</param>
    public GameRecorder(TextWriter errors)
    {
        ArgumentNullException.ThrowIfNull(errors);
        _errors = errors;
    }

    /// <summary>False before the start and once writing failed or the recording was closed.</summary>
    public bool Active => _writer is not null;

    /// <summary>
    /// Must come before the first update. There is a file only with a whole header; if reading the files for it or writing
    /// fails, there is no recording.
    /// </summary>
    /// <param name="open">
    /// Creates the file and has the start of the recording written to it (<see cref="RecordingFiles.Create"/>); may fail.
    /// </param>
    public void Start(Func<RecordingHeader> header, Action<Action<Stream>> open)
    {
        ArgumentNullException.ThrowIfNull(header);
        ArgumentNullException.ThrowIfNull(open);
        Try(() =>
        {
            header().Write(_payload.Clear());
            open(stream =>
            {
                var writer = new RecordingWriter(stream);
                writer.Write(RecordKind.Header, _payload.Written);
                _writer = writer;
            });
        });
    }

    /// <summary>Called with time and input of an update before anything uses them.</summary>
    public void BeginUpdate(TimeSpan elapsed, ScreenInput input)
    {
        // Bit 0: another elapsed time than before, 1: KeyPressed, 2: BothShiftsDown, 3-4: mouse buttons, 5: keys, 6: mouse moved,
        // 7: gamepad changed.
        var newElapsed = elapsed.Ticks != _elapsed;
        var moved = input.MouseX != _mouseX || input.MouseY != _mouseY;
        var newPad = input.Pad?.Buttons != _pad;
        _payload.Clear().Byte((byte)((newElapsed ? 1 : 0) | (input.KeyPressed ? 2 : 0) | (input.BothShiftsDown ? 4 : 0)
            | ((int)input.Mouse & 3) << 3 | (input.Keys.Count > 0 ? 0x20 : 0) | (moved ? 0x40 : 0)
            | (newPad ? 0x80 : 0)));
        if (newElapsed)
            _payload.Signed(elapsed.Ticks);
        if (input.Keys.Count > 0)
        {
            _payload.Number((ulong)input.Keys.Count);
            foreach (var key in input.Keys)
                _payload.Number(key);
        }

        if (moved)
            _payload.Signed(input.MouseX - _mouseX).Signed(input.MouseY - _mouseY);
        // 0: none connected or switched off, otherwise the buttons + 1.
        if (newPad)
            _payload.Number(input.Pad is { } pad ? (ulong)pad.Buttons + 1 : 0);
        (_elapsed, _mouseX, _mouseY, _pad) = (elapsed.Ticks, input.MouseX, input.MouseY, input.Pad?.Buttons);
        Append(RecordKind.Update);
    }

    /// <summary>Called when the update is over: checkpoints, and the end if the screens ended the program.</summary>
    public void EndUpdate(GameFlow flow, ScreenHost screens)
    {
        if (!Active)
            return;
        if (!screens.IsRunning)
        {
            End(RecordingEnd.ProgramEnded, flow);
        }
        else if (++_updates % CheckpointTaker.Interval == 0)
        {
            _checkpoints.Take(flow, screens).Write(_payload.Clear());
            Append(RecordKind.Checkpoint);
        }
    }

    /// <summary>The player closed the window; does nothing if the program had ended already.</summary>
    public void WindowClosed(GameFlow flow)
    {
        if (Active)
            End(RecordingEnd.WindowClosed, flow);
    }

    private void End(RecordingEnd end, GameFlow flow)
    {
        _payload.Clear().Byte((byte)end).Number(flow.Random?.Seed ?? 0).Signed(flow.ExitCode);
        Append(RecordKind.End);
        Dispose();
    }

    public DateTime Clock(DateTime now)
    {
        _payload.Clear().Signed(now.Ticks);
        Append(RecordKind.Clock);
        return now;
    }

    public bool[] Held(bool[] table)
    {
        var same = _heldKnown;
        var n = 0;
        for (var i = 0; i < table.Length; i++)
        {
            if (!table[i])
                continue;
            if (n < _held.Count && _held[n] == i)
            {
                n++;
                continue;
            }

            same = false;
            _held.RemoveRange(n, _held.Count - n);
            _held.Add(i);
            n++;
        }

        if (n < _held.Count)
        {
            same = false;
            _held.RemoveRange(n, _held.Count - n);
        }

        _payload.Clear();
        if (same)
        {
            Append(RecordKind.HeldSame);
            return table;
        }

        _payload.Number((ulong)_held.Count);
        foreach (var code in _held)
            _payload.Number((ulong)code);
        Append(RecordKind.Held);
        _heldKnown = true;
        return table;
    }

    /// <summary>The keys of a turn that the key overview shows.</summary>
    public KeyBindings Bindings(KeyBindings bindings)
    {
        _payload.Clear().Number((ulong)bindings.Changed.Count());
        foreach (var (action, key) in bindings.Changed)
            _payload.Byte((byte)action).Number((ulong)key);
        Append(RecordKind.Bindings);
        return bindings;
    }

    /// <summary>The buttons of the gamepad in a turn; null: it is not used.</summary>
    public PadBindings? Gamepad(PadBindings? bindings)
    {
        _payload.Clear().Byte(bindings is null ? (byte)0 : (byte)1);
        if (bindings is not null)
        {
            _payload.Number((ulong)bindings.Changed.Count());
            foreach (var (action, button) in bindings.Changed)
                _payload.Byte((byte)action).Number((ulong)button);
        }

        Append(RecordKind.Gamepad);
        return bindings;
    }

    /// <summary>BOMB.CFG as <paramref name="read"/> gives it.</summary>
    public byte[]? Config(Func<byte[]?> read)
    {
        byte[]? data;
        try
        {
            data = read();
        }
        catch (Exception e)
        {
            _payload.Clear().Byte((byte)RecordedOutcomes.Of(e));
            Append(RecordKind.Config);
            throw;
        }

        _payload.Clear().Byte((byte)(data is null ? RecordedOutcome.Missing : RecordedOutcome.Ok));
        if (data is not null)
            _payload.Bytes(data);
        Append(RecordKind.Config);
        return data;
    }

    /// <summary>The tone output, with the answers of <see cref="IPlaybackSoundOutput.TurnEnded"/> recorded.</summary>
    public ISoundOutput Sound(ISoundOutput output) =>
        output is IPlaybackSoundOutput playback
            ? new TurnEndedTap(playback, control =>
            {
                var wait = playback.TurnEnded(control);
                _payload.Clear().Signed(wait.Ticks);
                Append(RecordKind.TurnEnded);
                return wait;
            })
            : output;

    public ISaveStorage Storage(ISaveStorage storage) => new RecordedStorage(this, storage);

    public void Dispose()
    {
        var writer = _writer;
        _writer = null;
        try
        {
            writer?.Dispose();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // Nothing is buffered; there is nothing left to lose.
        }
    }

    private void Append(RecordKind kind)
    {
        if (_writer is not null)
            Try(() => _writer.Write(kind, _payload.Written));
    }

    private void Try(Action write)
    {
        try
        {
            write();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException
            or System.Security.SecurityException)
        {
            _errors.WriteLine("Keine Aufzeichnung: " + e.Message);
            Dispose();
        }
    }

    /// <summary>The saved games of the player; each answer is recorded before the game gets it.</summary>
    private sealed class RecordedStorage(GameRecorder recorder, ISaveStorage inner) : ISaveStorage
    {
        public IReadOnlyList<string> Names() => Ask(RecordKind.SaveNames, null, inner.Names, (payload, names) =>
        {
            payload.Number((ulong)names.Count);
            foreach (var name in names)
                payload.Text(name);
        });

        public bool Exists(string name) => Ask(RecordKind.SaveExists, name, () => inner.Exists(name),
            (payload, exists) => payload.Byte(exists ? (byte)1 : (byte)0));

        public byte[] Read(string name) => Ask(RecordKind.SaveRead, name, () => inner.Read(name),
            (payload, data) => payload.Bytes(data));

        public void Write(string name, byte[] data) => Ask(RecordKind.SaveWrite, name, () =>
        {
            inner.Write(name, data);
            return data;
        }, (payload, written) => payload.Number(RecordingHash.Short(written)));

        public void Delete(string name) => Ask(RecordKind.SaveDelete, name, () =>
        {
            inner.Delete(name);
            return true;
        }, (_, _) => { });

        private T Ask<T>(RecordKind kind, string? name, Func<T> ask, Action<PayloadWriter, T> write)
        {
            T answer;
            try
            {
                answer = ask();
            }
            catch (Exception e)
            {
                Begin(name).Byte((byte)RecordedOutcomes.Of(e));
                recorder.Append(kind);
                throw;
            }

            write(Begin(name).Byte((byte)RecordedOutcome.Ok), answer);
            recorder.Append(kind);
            return answer;
        }

        private PayloadWriter Begin(string? name)
        {
            var payload = recorder._payload.Clear();
            return name is null ? payload : payload.Text(name);
        }
    }
}

/// <summary>Passes a tone output through and lets <paramref name="turnEnded"/> answer for it.</summary>
internal sealed class TurnEndedTap(IPlaybackSoundOutput inner, Func<PlayerControl, TimeSpan> turnEnded) : IPlaybackSoundOutput
{
    public void Play(SoundCommand command) => inner.Play(command);

    public void Pause(TimeSpan time) => inner.Pause(time);

    public void Play(SoundCommand command, TimeSpan time) => inner.Play(command, time);

    public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0) =>
        inner.Play(tones, gate, time, growth);

    public void StartPlayback() => inner.StartPlayback();

    public TimeSpan TurnEnded(PlayerControl control) => turnEnded(control);
}
