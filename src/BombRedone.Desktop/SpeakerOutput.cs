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
/// [APPROX] The commands of a shot arrive at once when Core computes it, the frames of the shot are shown afterwards; the
/// samples play from that moment on, so picture and sound run side by side, not locked to each other. Samples are queued
/// in buffers of <see cref="ChunkMs"/>; a long tail (CRI siren) is cut once more than <see cref="MaxQueuedMs"/> wait.
/// </remarks>
internal sealed class SpeakerOutput : ISoundOutput, IDisposable
{
    private const int SampleRate = 44100;
    private const int ChunkMs = 50;
    private const int MaxQueuedMs = 20_000;

    private readonly SpeakerSynth _synth = new(SampleRate);
    private readonly List<short> _pending = [];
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
        if (_pending.Count < SampleRate / 1000 * MaxQueuedMs)
            _synth.Apply(command, _pending);
        else if (command.Kind != SoundCommandKind.Delay)
            _synth.Apply(command, _pending);
    }

    /// <summary>Hands the rendered samples to the device in chunks; called once per frame.</summary>
    public void Pump()
    {
        if (_instance is null || _pending.Count == 0)
            return;
        var chunk = SampleRate / 1000 * ChunkMs;
        while (_pending.Count > 0 && _instance.PendingBufferCount < 4)
        {
            var n = Math.Min(chunk, _pending.Count);
            _instance.SubmitBuffer(SpeakerSynth.ToBytes(_pending.GetRange(0, n)));
            _pending.RemoveRange(0, n);
        }
    }

    public void Dispose()
    {
        _instance?.Dispose();
        _instance = null;
    }
}
