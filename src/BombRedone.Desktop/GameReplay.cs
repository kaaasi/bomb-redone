using BombRedone.Core.Save;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>The replay cannot go on: the recording is over within an update, or the game asked for something else than recorded.</summary>
/// <remarks>Derived from Exception alone, so that no handler of the game for file errors takes it.</remarks>
internal sealed class ReplayStoppedException(string message, bool deviation) : Exception(message)
{
    /// <summary>The game did something else than in the recording; otherwise the recording just ends here.</summary>
    public bool Deviation { get; } = deviation;
}

/// <summary>
/// Gives a <see cref="GameFlow"/> the inputs of a recording (<see cref="GameRecorder"/>) in their order and compares the
/// checkpoints. Nothing on the disk is read or changed: saved games come from the recording, written ones stay in memory.
/// </summary>
internal sealed class GameReplay
{
    /// <summary>
    /// Longest time of an update taken for true. The window reports at most 0.5 s (MonoGame, <c>MaxElapsedTime</c>); the screens
    /// make up for the time step by step, so years of it would hold the replay up for ever.
    /// </summary>
    private static readonly TimeSpan MaxElapsed = TimeSpan.FromMinutes(1);

    private readonly Recording _recording;
    private readonly CheckpointTaker _checkpoints = new();
    private readonly List<int> _held = [];
    private int _next;
    private long _elapsed;
    private int _mouseX, _mouseY;
    private PadInput? _pad;

    public GameReplay(Recording recording)
    {
        ArgumentNullException.ThrowIfNull(recording);
        _recording = recording;
    }

    public RecordingHeader Header => _recording.Header;

    /// <summary>Updates replayed, the current one included.</summary>
    public int Updates { get; private set; }

    /// <summary>Checkpoints compared and found equal.</summary>
    public int Checkpoints { get; private set; }

    /// <summary>The recording holds something after what the game took last.</summary>
    public bool HasMore => _next < _recording.Count;

    /// <summary>The saved games the replay wrote and deleted.</summary>
    public MemorySaveStorage Written { get; } = new();

    /// <summary>Time and input of the next update.</summary>
    /// <exception cref="ReplayStoppedException">The recording is over (message: how it ended).</exception>
    public (TimeSpan Elapsed, ScreenInput Input) BeginUpdate(GameFlow flow)
    {
        if (!HasMore)
        {
            throw new ReplayStoppedException(_recording.DamagedAt is { } at
                ? $"The recording is damaged or cut off from byte {at} on. The replay ends before that."
                : "The recording ends without an end of the program: it crashed, was killed or could not write on.", false);
        }

        if (_recording.KindOf(_next) == RecordKind.End)
        {
            if (Take(RecordKind.End, p => (End: (RecordingEnd)p.Byte(), Seed: p.Number(), p.Signed())) is var end
                && end.Seed != (flow.Random?.Seed ?? 0))
                throw Deviation("another random number at the end");
            throw end.End == RecordingEnd.WindowClosed
                ? new ReplayStoppedException("The replay is over: the window was closed here.", false)
                : Deviation("the recorded program ended here, the replay goes on");
        }

        Updates++;
        return Take(RecordKind.Update, p =>
        {
            var flags = p.Byte();
            if ((flags & 1) != 0)
                _elapsed = p.Signed();
            if (_elapsed < 0 || _elapsed > MaxElapsed.Ticks)
                throw new FormatException("The time of the update is wrong.");
            var keys = new ushort[(flags & 0x20) != 0 ? p.Count() : 0];
            for (var i = 0; i < keys.Length; i++)
                keys[i] = checked((ushort)p.Number());
            if ((flags & 0x40) != 0)
            {
                _mouseX = checked(_mouseX + (int)p.Signed());
                _mouseY = checked(_mouseY + (int)p.Signed());
            }

            if ((flags & 0x80) != 0)
            {
                _pad = p.Number() switch
                {
                    0 => null,
                    var n and <= (ulong)PadButtons.All + 1 => new PadInput((PadButtons)(n - 1)),
                    _ => throw new FormatException("Wrong buttons of the gamepad."),
                };
            }

            p.End();
            return (new TimeSpan(_elapsed), new ScreenInput((flags & 2) != 0, (flags & 4) != 0, (MouseButtons)(flags >> 3 & 3))
            {
                Keys = keys, MouseX = _mouseX, MouseY = _mouseY, Pad = _pad,
            });
        });
    }

    /// <summary>Compares what the recording says after the update.</summary>
    /// <exception cref="ReplayStoppedException">Deviation, or the program ended as recorded.</exception>
    public void EndUpdate(GameFlow flow, ScreenHost screens)
    {
        if (HasMore && _recording.KindOf(_next) == RecordKind.Checkpoint)
        {
            var recorded = Take(RecordKind.Checkpoint, Checkpoint.Read);
            var now = _checkpoints.Take(flow, screens);
            if (recorded.Seed != now.Seed)
                throw Deviation("another random number at the checkpoint");
            if (recorded.Screen != now.Screen)
                throw Deviation("another picture at the checkpoint");
            Checkpoints++;
        }

        if (!screens.IsRunning)
        {
            if (!HasMore)
                BeginUpdate(flow);
            var end = Take(RecordKind.End, p => (End: (RecordingEnd)p.Byte(), Seed: p.Number(), ExitCode: p.Signed()));
            if (end.End != RecordingEnd.ProgramEnded || end.Seed != (flow.Random?.Seed ?? 0) || end.ExitCode != flow.ExitCode)
                throw Deviation("the program ended in another way");
            throw new ReplayStoppedException("The replay is over: the program ended here as recorded.", false);
        }

        if (HasMore && _recording.KindOf(_next) is not (RecordKind.Update or RecordKind.End))
            throw Deviation($"the game did not ask for {_recording.KindOf(_next)}");
    }

    public DateTime Clock() => Take(RecordKind.Clock, p =>
    {
        var ticks = p.Signed();
        p.End();
        return ticks >= DateTime.MinValue.Ticks && ticks <= DateTime.MaxValue.Ticks
            ? new DateTime(ticks)
            : throw new FormatException("The time in the recording is wrong.");
    });

    public bool[] Held()
    {
        if (HasMore && _recording.KindOf(_next) == RecordKind.HeldSame)
        {
            _next++;
        }
        else
        {
            Take(RecordKind.Held, p =>
            {
                _held.Clear();
                for (var count = p.Count(); count > 0; count--)
                    _held.Add(p.Number() is < Scancode.Count and var code ? (int)code : throw new FormatException("Wrong scancode."));
                p.End();
                return true;
            });
        }

        var table = new bool[Scancode.Count];
        foreach (var code in _held)
            table[code] = true;
        return table;
    }

    public KeyBindings Bindings() => Take(RecordKind.Bindings, p =>
    {
        var changed = new (TurnKey, Keys)[p.Count()];
        for (var i = 0; i < changed.Length; i++)
            changed[i] = ((TurnKey)p.Byte(), (Keys)checked((int)p.Number()));
        p.End();
        return KeyBindings.Of(changed);
    });

    public PadBindings? Gamepad() => Take(RecordKind.Gamepad, p =>
    {
        PadBindings? bindings = null;
        if (p.Byte() != 0)
        {
            var changed = new (PadAction, PadButtons)[p.Count()];
            for (var i = 0; i < changed.Length; i++)
                changed[i] = ((PadAction)p.Byte(), (PadButtons)checked((int)p.Number()));
            bindings = PadBindings.Of(changed);
        }

        p.End();
        return bindings;
    });

    public byte[]? Config() => Take(RecordKind.Config, p =>
    {
        var outcome = (RecordedOutcome)p.Byte();
        var data = outcome == RecordedOutcome.Ok ? p.Bytes() : null;
        p.End();
        return (outcome, data);
    }) switch
    {
        (RecordedOutcome.Ok, var data) => data,
        (RecordedOutcome.Missing, _) => null,
        var (outcome, _) => throw RecordedOutcomes.ToException(outcome, "BOMB.CFG"),
    };

    /// <summary>
    /// The tone output of the replay. It is told that the turn ended, but the recorded answer counts: its own depends on
    /// what the sound device has played.
    /// </summary>
    public ISoundOutput Sound(ISoundOutput output) =>
        output is IPlaybackSoundOutput playback
            ? new TurnEndedTap(playback, control =>
            {
                playback.TurnEnded(control);
                return Take(RecordKind.TurnEnded, p =>
                {
                    var ticks = p.Signed();
                    p.End();
                    return new TimeSpan(ticks);
                });
            })
            : output;

    public ISaveStorage Storage() => new ReplayStorage(this);

    /// <summary>The next record, which must be a <paramref name="kind"/>.</summary>
    private T Take<T>(RecordKind kind, Func<PayloadReader, T> read)
    {
        if (!HasMore)
            throw new ReplayStoppedException($"The recording ends within update {Updates}, where the game asked for {kind}.", false);
        var recorded = _recording.KindOf(_next);
        if (recorded != kind)
            throw Deviation($"the game asked for {kind}, the recording has {recorded}");
        try
        {
            return read(new PayloadReader(_recording.PayloadOf(_next++)));
        }
        catch (Exception e) when (e is FormatException or OverflowException)
        {
            throw new ReplayStoppedException($"The recording is damaged in update {Updates}: {e.Message}", false);
        }
    }

    private ReplayStoppedException Deviation(string what) =>
        new($"The replay deviates from the recording in update {Updates}: {what}.", true);

    /// <summary>Answers from the recording; what the game writes and deletes is kept in <see cref="Written"/> only.</summary>
    private sealed class ReplayStorage(GameReplay replay) : ISaveStorage
    {
        public IReadOnlyList<string> Names() => Ask(RecordKind.SaveNames, null, p =>
        {
            var names = new string[p.Count()];
            for (var i = 0; i < names.Length; i++)
                names[i] = p.Text();
            p.End();
            return (IReadOnlyList<string>)names;
        });

        public bool Exists(string name) => Ask(RecordKind.SaveExists, name, p => p.Byte() != 0);

        public byte[] Read(string name) => Ask(RecordKind.SaveRead, name, p => p.Bytes());

        public void Write(string name, byte[] data)
        {
            if (Ask(RecordKind.SaveWrite, name, p => p.Number()) != RecordingHash.Short(data))
                throw replay.Deviation($"another saved game {name}");
            replay.Written.Write(name, data);
        }

        public void Delete(string name)
        {
            Ask(RecordKind.SaveDelete, name, _ => true);
            replay.Written.Delete(name);
        }

        private T Ask<T>(RecordKind kind, string? name, Func<PayloadReader, T> read)
        {
            var (asked, outcome, answer) = replay.Take(kind, p =>
            {
                var recordedName = name is null ? null : p.Text();
                var recorded = (RecordedOutcome)p.Byte();
                return (recordedName, recorded, recorded == RecordedOutcome.Ok ? read(p) : default);
            });
            if (asked != name)
                throw replay.Deviation($"{kind} of {name}, in the recording of {asked}");
            return outcome == RecordedOutcome.Ok ? answer! : throw RecordedOutcomes.ToException(outcome, name ?? "*.TWS");
        }
    }
}
