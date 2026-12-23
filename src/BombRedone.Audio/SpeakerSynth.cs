using BombRedone.Core.Sound;

namespace BombRedone.Audio;

/// <summary>
/// Turns the sound commands of Core (Crt.Sound / NoSound / Delay, docs/analyse/ton.md) into PCM: a model of the PC speaker
/// on PIT channel 2. Deterministic and phase-continuous: the same commands give the same samples.
/// </summary>
/// <remarks>
/// [ORIGINAL] Crt.Sound 11F8:02C7 (BOMB.EXE): for Hz ≥ 19 divisor = 1234DDh div Hz, PIT channel 2 in mode 3 (square wave),
/// speaker gate and data on (port 61h bits 0, 1); for Hz ≤ 18 nothing changes. Crt.NoSound 11F8:02F4: port 61h bits 0, 1
/// off. [APPROX] The tone is an ideal square wave of ±<see cref="Amplitude"/> (high for ⌈divisor / 2⌉, low for ⌊divisor / 2⌋
/// PIT ticks), not the sound of a speaker cone; time passes only with Delay (ms as written, docs/analyse/re-grundlagen.md
/// section 5: the original's Delay is calibrated and too short on fast machines), the computing and drawing time between
/// two commands of the original is not modelled, except where the caller gives a tone its time
/// (<see cref="Apply(SoundCommand, TimeSpan, List{short})"/>); a new divisor takes effect at once with the phase kept.
/// </remarks>
public sealed class SpeakerSynth
{
    /// <summary>[ORIGINAL] 1234DDh, the PIT input clock in Hz as Crt.Sound divides it.</summary>
    public const int PitClock = 0x1234DD;

    private int _divisor;
    private bool _on;
    private long _phase;      // position in the period, in PIT ticks × sample rate
    private long _carry;      // ticks of TimeSpan × sample rate not yet given out as a sample (below TicksPerSecond)
    private double _cycles;   // position in the period of a tone with its own time, 0..1

    public SpeakerSynth(int sampleRate = 44100, short amplitude = 6000)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sampleRate, 1000);
        ArgumentOutOfRangeException.ThrowIfNegative(amplitude);
        SampleRate = sampleRate;
        Amplitude = amplitude;
    }

    public int SampleRate { get; }

    public short Amplitude { get; }

    /// <summary>Whether the speaker sounds (after a Sound with Hz ≥ 19 and before the next NoSound).</summary>
    public bool On => _on;

    /// <summary>The PIT divisor of the last Sound with Hz ≥ 19 (0 before the first).</summary>
    public int Divisor => _divisor;

    /// <summary>Applies one command; a Delay appends its samples (16-bit signed mono) to <paramref name="samples"/>.</summary>
    public void Apply(SoundCommand command, List<short> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        switch (command.Kind)
        {
            case SoundCommandKind.Sound:
                if (command.Value > PitClock >> 16)
                {
                    _divisor = PitClock / command.Value;
                    _on = true;
                    _phase %= (long)_divisor * SampleRate;
                }

                break;
            case SoundCommandKind.NoSound:
                _on = false;
                _phase = 0;
                _cycles = 0;
                break;
            case SoundCommandKind.Delay:
                var total = command.Value * TimeSpan.TicksPerMillisecond * SampleRate + _carry;
                _carry = total % TimeSpan.TicksPerSecond;
                Render(total / TimeSpan.TicksPerSecond, samples);
                break;
        }
    }

    /// <summary>
    /// Applies a Sound or NoSound that lasts for <paramref name="time"/>, for runs of tones shorter than a sample (the siren of
    /// the CRI, 9 µs each). They are rendered without mirror frequencies: overtones from half the sample rate on are left
    /// out, a tone up there is silent.
    /// </summary>
    /// <remarks>
    /// [APPROX] An ideal square wave would fold its overtones back into the audible range and keep its level up to the top. The
    /// recordings of the siren (session 16, DOSBox 0.74-3, 44100 Hz) get quieter with the pitch: RMS 4130 at 3.2 kHz, 1900 at
    /// 9.9 kHz, 870 at 17.7 kHz, nothing above 22 kHz. A speaker that needs <see cref="RiseTime"/> from one side to the other,
    /// averaged over each sample, gives these levels within 1 % (docs/analyse/ton.md section 12.10).
    /// </remarks>
    public void Apply(SoundCommand command, TimeSpan time, List<short> samples)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(time, TimeSpan.Zero);
        if (command.Kind == SoundCommandKind.Delay)
            throw new ArgumentException("A delay has its own time.", nameof(command));
        Apply(command, samples);

        var frequency = _on ? (double)PitClock / _divisor : 0;
        var left = time.Ticks * SampleRate;
        while (_carry + left >= TimeSpan.TicksPerSecond)
        {
            var step = TimeSpan.TicksPerSecond - _carry;
            Turn(step);
            samples.Add(_on ? SmoothSample(frequency) : (short)0);
            left -= step;
            _carry = 0;
        }

        Turn(left);
        _carry += left;

        void Turn(long part) =>
            _cycles = (_cycles + frequency * part / ((double)TimeSpan.TicksPerSecond * SampleRate)) % 1;
    }

    /// <summary>Seconds the speaker needs from one side to the other, fitted to the recordings (<see cref="Apply(SoundCommand, TimeSpan, List{short})"/>).</summary>
    private const double RiseTime = 70e-6;

    /// <summary>
    /// The sample at <see cref="_cycles"/>: the overtones below half the sample rate of a square wave whose edges take
    /// <see cref="RiseTime"/> (a triangle that no longer reaches the full level if half the period is shorter).
    /// </summary>
    private short SmoothSample(double frequency)
    {
        double sum = 0;
        var ramp = frequency * RiseTime;                                  // edge in periods; above 0.5 a triangle
        for (var k = 1; k * frequency < SampleRate / 2.0; k += 2)
        {
            var level = 4 / (Math.PI * k) * Sinc(k * Math.Min(ramp, 0.5)) / Math.Max(1, 2 * ramp);
            sum += level * Sinc(k * frequency / SampleRate) * Math.Sin(2 * Math.PI * k * _cycles);
        }

        return (short)Math.Clamp(Math.Round(Amplitude * sum), short.MinValue, short.MaxValue);
    }

    private static double Sinc(double x) => x == 0 ? 1 : Math.Sin(Math.PI * x) / (Math.PI * x);

    /// <summary>All samples of <paramref name="commands"/> from the current state.</summary>
    public short[] Render(IEnumerable<SoundCommand> commands)
    {
        ArgumentNullException.ThrowIfNull(commands);
        var samples = new List<short>();
        foreach (var c in commands)
            Apply(c, samples);
        return [.. samples];
    }

    /// <summary>16-bit little-endian bytes of <paramref name="samples"/> (the buffer format of the desktop output).</summary>
    public static byte[] ToBytes(IReadOnlyList<short> samples)
    {
        ArgumentNullException.ThrowIfNull(samples);
        var bytes = new byte[2 * samples.Count];
        for (var i = 0; i < samples.Count; i++)
        {
            bytes[2 * i] = (byte)samples[i];
            bytes[2 * i + 1] = (byte)(samples[i] >> 8);
        }

        return bytes;
    }

    private void Render(long count, List<short> samples)
    {
        if (!_on)
        {
            for (var i = 0; i < count; i++)
                samples.Add(0);
            return;
        }

        var period = (long)_divisor * SampleRate;
        var high = (long)((_divisor + 1) / 2) * SampleRate;
        for (var i = 0; i < count; i++)
        {
            samples.Add(_phase < high ? Amplitude : (short)-Amplitude);
            _phase = (_phase + PitClock) % period;
        }
    }
}
