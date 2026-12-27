using System.Runtime.InteropServices;
using BombRedone.Audio;
using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;

namespace BombRedone.Desktop;

/// <summary>An <see cref="ISoundOutput"/> that can put the sounds of a playback on the clock of its pictures (#411).</summary>
internal interface IPlaybackSoundOutput : ISoundOutput
{
    /// <summary>
    /// A tone (or its end) that lasts for <paramref name="time"/>, which may be shorter than a sample: one of a fast run of
    /// tones the original plays without Crt.Delay (<see cref="SpeakerSynth.Apply(SoundCommand, TimeSpan, List{short})"/>).
    /// </summary>
    void Play(SoundCommand command, TimeSpan time);

    /// <summary>
    /// The tones of the grains or particles of a picture; they share <paramref name="time"/> evenly (with a
    /// <paramref name="growth"/> each is longer than the one before by that part of the first), with a
    /// <paramref name="gate"/> each sounds only that long (<see cref="SpeakerSynth.Apply(IReadOnlyList{SoundCommand}, TimeSpan?, TimeSpan, List{short}, double)"/>).
    /// </summary>
    void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0);

    /// <summary>
    /// The commands from now on belong to the pictures shown from now on, the first picture at time 0 (their delays count
    /// from there). A tone that still waits from the turn before is played to its end first; the pictures have waited for it
    /// (<see cref="TurnEnded"/>).
    /// </summary>
    void StartPlayback();

    /// <summary>
    /// The turn of a player with <paramref name="control"/> is over. Returns how long the shot has to wait: for a computer,
    /// which fires right after its last tone, until that tone is over (asked again in each update). Everybody else fires at
    /// once, what still waits is dropped.
    /// </summary>
    TimeSpan TurnEnded(PlayerControl control);
}

/// <summary>A sound device that plays buffers back to back and stands still while it has none.</summary>
internal interface ISampleDevice
{
    /// <summary>Buffers handed over and not played to their end.</summary>
    int PendingBuffers { get; }

    void Submit(short[] samples);

    /// <summary>Brings <see cref="PendingBuffers"/> up to date; called once before the samples of a picture.</summary>
    void Refresh()
    {
    }

    /// <summary>Volume of everything the device plays, 0 to 1.</summary>
    void SetVolume(float volume)
    {
    }
}

/// <summary>
/// Plays the sound commands of the game through MonoGame: <see cref="SpeakerSynth"/> renders them, a
/// <see cref="DynamicSoundEffectInstance"/> (16-bit mono) plays the samples in order. Without an audio device the output
/// stays silent.
/// </summary>
/// <remarks>
/// The commands of a shot arrive at once when Core computes it, the frames of the shot are shown afterwards;
/// <see cref="FramePacedSoundOutput"/> puts delays between them so that each tone sounds with its picture (#400), and
/// <see cref="SampleQueue"/> hands the samples over by the time of the pictures shown (#411).
/// </remarks>
internal sealed class SpeakerOutput : IPlaybackSoundOutput, IDisposable
{
    private readonly SampleQueue _queue = new();
    private readonly ISampleDevice? _device;

    public SpeakerOutput()
    {
        try
        {
            var device = new Device();
            _device = device;
            DeviceName = device.Name();
        }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            Console.Error.WriteLine("Keine Tonausgabe: " + e.Message);
            DeviceName = "keins (" + e.Message + ")";
        }
    }

    /// <summary>An output on another device (tests).</summary>
    internal SpeakerOutput(ISampleDevice device) => _device = device;

    /// <summary>Name of the sound device, or why there is none; for the error report only, the game does not depend on it.</summary>
    public string DeviceName { get; } = "unbekannt";

    /// <summary>
    /// Volume in percent. It acts on the device only: the samples in the queue stay as they are, because
    /// <see cref="SampleQueue.SoundLeft"/> looks for the last one that is not silent and a computer's shot waits for it.
    /// </summary>
    public int Volume
    {
        set => _device?.SetVolume(value / 100f);
    }

    public void Play(SoundCommand command)
    {
        if (_device is not null)
            _queue.Add(command);
    }

    public void Play(SoundCommand command, TimeSpan time)
    {
        if (_device is not null)
            _queue.Add(command, time);
    }

    /// <inheritdoc/>
    /// <remarks>Parts of a sample are carried over to the next command (<see cref="SpeakerSynth"/>).</remarks>
    public void Pause(TimeSpan time) => Play(SoundCommand.NoSound, time);

    public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0)
    {
        if (_device is not null)
            _queue.Add(tones, gate, time, growth);
    }

    public void StartPlayback() => _queue.StartPlayback();

    public TimeSpan TurnEnded(PlayerControl control)
    {
        if (control == PlayerControl.Computer)
            return _queue.SoundLeft;
        _queue.Drop();
        return TimeSpan.Zero;
    }

    /// <summary>The time the screens get in this update; called before them.</summary>
    public void Advance(TimeSpan elapsed) => _queue.Advance(elapsed);

    /// <summary>
    /// Hands the samples that are due to the device; called once per picture. <paramref name="playback"/>: time of the
    /// picture shown now since the start of the playback, null outside one.
    /// </summary>
    public void Pump(TimeSpan? playback)
    {
        if (_device is null)
            return;
        _device.Refresh();
        _queue.Pump(_device, playback);
    }

    public void Dispose() => (_device as IDisposable)?.Dispose();

    private sealed class Device : ISampleDevice, IDisposable
    {
        private readonly DynamicSoundEffectInstance _instance = new(SampleQueue.SampleRate, AudioChannels.Mono);

        public Device() => _instance.Play();

        public int PendingBuffers => _instance.PendingBufferCount;

        /// <summary>
        /// The device of the context MonoGame has opened. MonoGame does not tell it, so OpenAL is asked, in the library MonoGame
        /// has loaded already.
        /// </summary>
        public string Name()
        {
            const int allDevicesSpecifier = 0x1013; // ALC_ALL_DEVICES_SPECIFIER: with the name of the hardware
            try
            {
                var library = NativeLibrary.Load("openal", typeof(Device).Assembly, null);
                var context = Function<GetCurrentContext>("alcGetCurrentContext")();
                var device = context == 0 ? 0 : Function<GetContextsDevice>("alcGetContextsDevice")(context);
                var name = device == 0 ? 0 : Function<GetString>("alcGetString")(device, allDevicesSpecifier);
                return Marshal.PtrToStringUTF8(name) is { Length: > 0 } known ? known : "unbekannt";

                T Function<T>(string export) where T : Delegate =>
                    Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, export));
            }
            catch (Exception e) when (e is TypeLoadException or BadImageFormatException)
            {
                return "unbekannt"; // DllNotFoundException, EntryPointNotFoundException
            }
        }

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate nint GetCurrentContext();

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate nint GetContextsDevice(nint context);

        [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
        private delegate nint GetString(nint device, int name);

        // A source that ran dry starts again with the first buffer it still holds; the dispatcher takes the played ones off
        // (MonoGame does so only before each update, computing a shot lies in between).
        public void Refresh() => FrameworkDispatcher.Update();

        public void SetVolume(float volume) => _instance.Volume = volume;

        public void Submit(short[] samples) => _instance.SubmitBuffer(SpeakerSynth.ToBytes(samples));

        public void Dispose() => _instance.Dispose();
    }
}

/// <summary>
/// The samples <see cref="SpeakerOutput"/> waits to hand to the device, on the time line of the pictures (#411):
/// <see cref="SpeakerSynth"/> renders the commands in order, each sample has a due time, and the device gets it so that it
/// plays it <see cref="PictureLatencyMs"/> after the update that shows the picture of that time. Without MonoGame, so it can be
/// tested.
/// </summary>
/// <remarks>
/// The time comes from outside: the elapsed time of the updates, during a playback the position of the picture shown. Until
/// #411 the queue was a plain pipe. Whatever still waited when a shot began (each playback left its latency behind, every
/// hang of the loop the time the device had stood still) delayed all sounds after it, while the pictures kept their time:
/// 50..160 ms in session 13 (docs/analyse/ton.md section 12.5).
/// [APPROX] After a hang longer than the device can bridge the samples whose pictures were skipped are dropped too;
/// the original has no such case, picture and sound stop together there.
/// </remarks>
internal sealed class SampleQueue
{
    public const int SampleRate = 44100;

    /// <summary>Length of a buffer handed to the device.</summary>
    public const int ChunkMs = 5;

    /// <summary>
    /// From handing a sample to an empty device to the moment its picture is due, ms: how much later the window shows a
    /// picture than the device plays samples handed over with it.
    /// </summary>
    /// <remarks>
    /// [APPROX] Device dependent, neither MonoGame nor OpenAL report it. Measured on Windows (JK-OPTIPLEX, session 12 of the
    /// reference repo, game bar for both programs, ton.md section 12.4): 30 ms were missing (#404). That was measured on top
    /// of what the old pipe held back anyway: 15 ms of the turn's delays always waited, and it did not count the time by
    /// which the first picture was already shown (about 10 ms). Here nothing waits unseen, so the value is the whole
    /// distance (30 + 25, section 12.5). Also the reserve that keeps the device from running dry between two updates.
    /// </remarks>
    public const int PictureLatencyMs = 55;

    /// <summary>
    /// Sound the device holds at most during a playback, whose samples are all known: a hang of the loop shorter than this
    /// is not heard. Outside a playback the device gets no more than <see cref="PictureLatencyMs"/>, so the next playback
    /// can start on time.
    /// </summary>
    public const int PlaybackLeadMs = 85;

    /// <summary>
    /// Distance from the due time that is corrected while the device still plays. The count of its buffers is only as exact
    /// as its mixing steps; correcting less would cut into tones for nothing. A device that ran dry is set exactly.
    /// </summary>
    private const int ToleranceMs = 40;

    /// <summary>
    /// From this much queued sound on, delays outside a playback are dropped (a guard against a queue that grows without end).
    /// </summary>
    public const int MaxQueuedMs = 20_000;

    /// <summary>
    /// The same during a playback, whose sounds all arrive at once: they must reach to its last picture. Six players gave up to
    /// 27.8 s (review #441 P3-2). Ten tanks can die once each, a death with its landslide takes up to about 8 s, the shot 10 s;
    /// the lightning after them (<see cref="Core.Round.RoundPlay"/>, DeathLoop) goes on while the pass is above Random(100):
    /// 74.8 s with 74 rounds of it at a forced pass of 95 (review #445). What lies beyond is silent. 10.6 MB of samples, 16.8 MB
    /// with the room the list keeps; the pictures of such a playback take far more.
    /// </summary>
    public const int MaxPlaybackMs = 120_000;

    private const double PerMs = SampleRate / 1000.0;
    private const int Chunk = SampleRate / 1000 * ChunkMs;

    private readonly SpeakerSynth _synth = new(SampleRate);
    private readonly List<short> _pending = [];
    private readonly Queue<int> _submitted = new();   // lengths of the buffers in the device
    private double _now;             // time of the screens, in samples
    private double _head;            // due time of the first waiting sample
    private double _start;           // due time of the first sample of the playback
    private int _rest;               // waiting samples of the turn before the playback
    private bool _playback;
    private bool _align;             // the next sample is set exactly (start of a playback)

    /// <summary>Samples waiting.</summary>
    public int Count => _pending.Count;

    public void Add(SoundCommand command)
    {
        MakeRoom(command.Kind == SoundCommandKind.Delay);
        if (!Full || command.Kind != SoundCommandKind.Delay)
            _synth.Apply(command, _pending);
    }

    /// <inheritdoc cref="IPlaybackSoundOutput.Play(SoundCommand, TimeSpan)"/>
    public void Add(SoundCommand command, TimeSpan time)
    {
        MakeRoom(true);
        _synth.Apply(command, Full ? TimeSpan.Zero : time, _pending);
    }

    /// <inheritdoc cref="IPlaybackSoundOutput.Play(IReadOnlyList{SoundCommand}, TimeSpan?, TimeSpan, double)"/>
    public void Add(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0)
    {
        MakeRoom(true);
        _synth.Apply(tones, gate, Full ? TimeSpan.Zero : time, _pending, growth);
    }

    private bool Full => _pending.Count >= PerMs * (_playback ? MaxPlaybackMs : MaxQueuedMs);

    /// <param name="takesTime">The next command gives samples.</param>
    private void MakeRoom(bool takesTime)
    {
        // Sound after a pause (a turn waiting for a key to be let go) starts now, not at the end of the last one.
        if (_pending.Count == 0)
            _head = Math.Max(_head, _now);
        else if (_rest == 0 && takesTime && _now - (_head + _pending.Count) is >= PerMs and var pause)
            _pending.AddRange(new short[(int)pause]);
    }

    /// <inheritdoc cref="IPlaybackSoundOutput.StartPlayback"/>
    public void StartPlayback()
    {
        // The last tone of the turn is no leftover (review P2-1): it reaches the device only PictureLatencyMs after its due
        // time and a computer fires right after it. Silence behind it is dropped.
        _rest = Audible;
        _pending.RemoveRange(_rest, _pending.Count - _rest);
        _now = _start = Math.Max(_now, _head + _rest);
        if (_rest == 0)
            _head = _start;
        _playback = _align = true;
    }

    /// <summary>Drops the waiting samples; the state of the tone stays.</summary>
    public void Drop()
    {
        _pending.Clear();
        _rest = 0;
    }

    /// <summary>
    /// Time until the last tone given out so far is over on the clock of the screens; zero if there is none. Silence at the
    /// end does not count.
    /// </summary>
    public TimeSpan SoundLeft =>
        Audible is > 0 and var audible && _head + audible > _now
            ? TimeSpan.FromMilliseconds((_head + audible - _now) / PerMs)
            : TimeSpan.Zero;

    /// <summary>Waiting samples up to the last one that is not silent.</summary>
    private int Audible => _pending.FindLastIndex(s => s != 0) + 1;

    /// <summary>The screens get <paramref name="elapsed"/>.</summary>
    public void Advance(TimeSpan elapsed) => _now += elapsed.TotalMilliseconds * PerMs;

    /// <summary>
    /// Fills <paramref name="device"/> up with the samples due next. <paramref name="playback"/>: time of the picture shown
    /// now since the start of the playback, null outside one.
    /// </summary>
    public void Pump(ISampleDevice device, TimeSpan? playback)
    {
        ArgumentNullException.ThrowIfNull(device);
        if (playback is null)
            _playback = false;
        else if (_playback)
            _now = _start + playback.Value.TotalMilliseconds * PerMs;

        while (_submitted.Count > device.PendingBuffers)
            _submitted.Dequeue();
        double held = _submitted.Sum();
        var lead = (_playback ? PlaybackLeadMs : PictureLatencyMs) * PerMs;
        while (_pending.Count > 0 && held < lead)
        {
            // The device plays the next sample in "held" from now; the due time that belongs there:
            var gap = (int)Math.Round(_head - (_now + held - PictureLatencyMs * PerMs));
            // The rest of the turn before the playback is not cut; the first sample of the playback is set exactly again.
            var exact = (_align && _rest == 0) || held == 0;
            short[] chunk;
            if (gap > 0 && (exact || gap > ToleranceMs * PerMs))
            {
                chunk = new short[Math.Min(gap, Chunk)];
                _align = true;                          // the rest of the gap too
            }
            else if (_rest > 0)
            {
                chunk = Take(Math.Min(Chunk, _rest));
                _rest -= chunk.Length;
                if (_rest == 0)
                    _head = _start;
            }
            else
            {
                _align = false;
                if (gap < 0 && (exact || -gap > ToleranceMs * PerMs))
                    Take(Math.Min(-gap, _pending.Count));
                if (_pending.Count == 0)
                    break;
                chunk = Take(Math.Min(Chunk, _pending.Count));
            }

            device.Submit(chunk);
            _submitted.Enqueue(chunk.Length);
            held += chunk.Length;
        }
    }

    private short[] Take(int count)
    {
        var samples = _pending.GetRange(0, count).ToArray();
        _pending.RemoveRange(0, count);
        _head += count;
        return samples;
    }
}
