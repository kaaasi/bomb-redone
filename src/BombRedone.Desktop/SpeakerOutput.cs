using BombRedone.Audio;
using BombRedone.Core.Sound;
using Microsoft.Xna.Framework.Audio;

namespace BombRedone.Desktop;

/// <summary>
/// Plays the sound commands of the game through MonoGame: <see cref="SpeakerSynth"/> renders them, a
/// <see cref="DynamicSoundEffectInstance"/> (16-bit mono) plays the samples in order. Without an audio device the output
/// stays silent.
/// </summary>
/// <remarks>
/// The commands of a shot arrive at once when Core computes it, the frames of the shot are shown afterwards;
/// <see cref="FramePacedSoundOutput"/> puts delays between them so that each tone sounds with its picture (#400). [APPROX]
/// From then on picture and sound run side by side on their own clocks, not locked to each other. Samples are queued
/// in buffers of <see cref="SampleQueue.ChunkMs"/>; a long tail (CRI siren) is cut once more than
/// <see cref="SampleQueue.MaxQueuedMs"/> wait.
/// </remarks>
internal sealed class SpeakerOutput : ISoundOutput, IDisposable
{
    private const int SampleRate = SampleQueue.SampleRate;

    private readonly SampleQueue _queue = new();
    private DynamicSoundEffectInstance? _instance;

    public SpeakerOutput()
    {
        try
        {
            _instance = new DynamicSoundEffectInstance(SampleRate, AudioChannels.Mono);
            _instance.Play();
        }
        catch (Exception e) when (e is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            Console.Error.WriteLine("Keine Tonausgabe: " + e.Message);
            _instance = null;
        }
    }

    public void Play(SoundCommand command)
    {
        if (_instance is null)
            return;
        _queue.Add(command);
    }

    /// <summary>Hands the rendered samples to the device in chunks; called once per frame.</summary>
    public void Pump()
    {
        if (_instance is null)
            return;
        while (_instance.PendingBufferCount < SampleQueue.MaxBuffers && _queue.TakeChunk() is { } chunk)
            _instance.SubmitBuffer(SpeakerSynth.ToBytes(chunk));
    }

    public void Dispose()
    {
        _instance?.Dispose();
        _instance = null;
    }
}

/// <summary>
/// The samples <see cref="SpeakerOutput"/> waits to hand to the device: <see cref="SpeakerSynth"/> renders the commands in
/// order; the device takes chunks of <see cref="ChunkMs"/>. Without MonoGame, so it can be tested.
/// </summary>
internal sealed class SampleQueue
{
    public const int SampleRate = 44100;

    /// <summary>Samples per buffer handed to the device.</summary>
    public const int ChunkMs = 50;

    /// <summary>Buffers the device may hold at once.</summary>
    public const int MaxBuffers = 4;

    /// <summary>From this much queued sound on, delays are dropped (a long tail such as the CRI siren is cut).</summary>
    public const int MaxQueuedMs = 20_000;

    private readonly SpeakerSynth _synth = new(SampleRate);
    private readonly List<short> _pending = [];

    /// <summary>Samples waiting.</summary>
    public int Count => _pending.Count;

    public void Add(SoundCommand command)
    {
        if (_pending.Count < SampleRate / 1000 * MaxQueuedMs || command.Kind != SoundCommandKind.Delay)
            _synth.Apply(command, _pending);
    }

    /// <summary>The next chunk of at most <see cref="ChunkMs"/>, or null when nothing waits.</summary>
    public short[]? TakeChunk()
    {
        if (_pending.Count == 0)
            return null;
        var n = Math.Min(SampleRate / 1000 * ChunkMs, _pending.Count);
        var chunk = _pending.GetRange(0, n).ToArray();
        _pending.RemoveRange(0, n);
        return chunk;
    }
}
