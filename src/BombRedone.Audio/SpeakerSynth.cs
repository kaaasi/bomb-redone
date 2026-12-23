using System.Runtime.CompilerServices;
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
/// PIT ticks) up to <see cref="SquareUpToHz"/>, not the sound of a speaker cone; time passes only with Delay (ms as written, docs/analyse/re-grundlagen.md
/// section 5: the original's Delay is calibrated and too short on fast machines), the computing and drawing time between
/// two commands of the original is not modelled, except where the caller gives a tone its time
/// (<see cref="Apply(SoundCommand, TimeSpan, List{short})"/>, <see cref="Apply(IReadOnlyList{SoundCommand}, TimeSpan?, TimeSpan, List{short}, double)"/>);
/// a new divisor takes effect at once with the phase kept.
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
                Rest();                    // a run of tones starts anew after it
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
        if (!_on && time > TimeSpan.Zero)
            Rest();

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

    /// <summary>The speaker of a run of tones is still, nothing of it is left in the low pass.</summary>
    private void Rest()
    {
        _cone = _stepSum = 0;
        Array.Clear(_history);
    }

    /// <summary>Seconds the speaker needs from one side to the other, fitted to the recordings (<see cref="Apply(SoundCommand, TimeSpan, List{short})"/>).</summary>
    private const double RiseTime = 70e-6;

    /// <summary>
    /// Above this pitch a tone with a delay is not rendered as an ideal square wave but without mirror frequencies and with the
    /// level of the reference like <see cref="Apply(SoundCommand, TimeSpan, List{short})"/> (laser, Sonic Blaster, death pictures 5
    /// and 6, a shell high above the field; #440). As a square wave a tone of 11 kHz was 10 dB too loud and full of mirror frequencies.
    /// [APPROX] Lower tones (all of the turn, the firing tone and the explosions) keep the square wave, 1.5 dB louder than the
    /// reference at most (docs/analyse/ton.md section 12.13).
    /// </summary>
    public const int SquareUpToHz = 2500;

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

    /// <summary>
    /// Applies a run of tones (Sound only) that share <paramref name="time"/> evenly, for tones that change faster than their
    /// own wave: one for each grain or particle of a picture (#437). With a <paramref name="gate"/> the speaker is on only that long
    /// at the start of each tone. With a <paramref name="growth"/> each tone is longer than the one before it by that part of the
    /// first (rings of an explosion). Without mirror frequencies like <see cref="Apply(SoundCommand, TimeSpan, List{short})"/>.
    /// </summary>
    /// <remarks>
    /// [APPROX] Model of the reference (DOSBox 0.74-3, recordings in docs/analyse/ton.md section 12.12), not of a real speaker:
    /// the counter of the PIT takes a new divisor at the end of the running half period, so each half period has the length
    /// of one of the random tones; it runs on while the speaker is off; the speaker needs <see cref="RiseTime"/> from one side
    /// to the other. With a gate the speaker rests on its low side: a tone is a click of a few percent of the full level, and
    /// none while the counter is low.
    /// </remarks>
    public void Apply(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, List<short> samples, double growth = 0)
    {
        ArgumentNullException.ThrowIfNull(tones);
        ArgumentNullException.ThrowIfNull(samples);
        ArgumentOutOfRangeException.ThrowIfLessThan(time, TimeSpan.Zero);
        if (tones.Any(t => t.Kind != SoundCommandKind.Sound))
            throw new ArgumentException("Only tones share a time.", nameof(tones));

        var before = samples.Count;
        var start = TimeSpan.Zero;
        for (var i = 0; i < tones.Count; i++)
        {
            var end = time * (Parts(i + 1) / Parts(tones.Count));       // from the start, so that no rounding adds up
            var share = end - start;
            start = end;
            Apply(tones[i], samples);
            if (gate is not { } on)
            {
                Run(share, false, samples);
                continue;
            }

            on = on < share ? on : share;
            Run(on, true, samples);
            Apply(SoundCommand.NoSound, samples);
            Run(share - on, true, samples);
        }

        if (_on)
            _phase = (_phase + (long)(samples.Count - before) * PitClock) % ((long)_divisor * SampleRate);  // as if the last had stood

        double Parts(int count) => count + growth * count * (count - 1) / 2;
    }

    /// <summary>Steps per sample in which the speaker of a run of tones is computed before the low pass.</summary>
    private const int Steps = 4;

    private double _cone;       // speaker in a run of tones, in amplitudes
    private bool _high;         // counter: side of the running half period
    private double _halfLeft;   // counter: seconds left of it
    private double _stepSum;    // cone × time of the running step
    private readonly double[] _history = new double[2 * LowPass.Length];   // twice, so that the last steps lie in one piece
    private int _newest;

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void Run(TimeSpan time, bool clicks, List<short> samples)
    {
        const long step = TimeSpan.TicksPerSecond / Steps;
        var left = time.Ticks * SampleRate;
        while (left > 0)
        {
            var part = Math.Min(left, step - _carry % step);
            _stepSum += Move((double)part / TimeSpan.TicksPerSecond / SampleRate, clicks);
            _carry += part;
            left -= part;
            if (_carry % step != 0)
                break;

            _newest = (_newest + 1) % LowPass.Length;
            _history[_newest] = _history[_newest + LowPass.Length] = _stepSum * SampleRate * Steps;
            _stepSum = 0;
            if (_carry < TimeSpan.TicksPerSecond)
                continue;
            _carry = 0;
            var sum = Filter(LowPass, _history.AsSpan(_newest + 1, LowPass.Length));
            samples.Add((short)Math.Clamp(Math.Round(Amplitude * sum), short.MinValue, short.MaxValue));
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static double Filter(ReadOnlySpan<double> taps, ReadOnlySpan<double> steps)
    {
        double sum = 0;
        for (var i = 0; i < taps.Length; i++)
            sum += taps[i] * steps[i];
        return sum;
    }

    /// <summary>Counter and speaker run on for <paramref name="seconds"/>; the speaker's position summed over that time.</summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private double Move(double seconds, bool clicks)
    {
        const double speed = 2 / RiseTime;
        double sum = 0;
        while (seconds > 0)
        {
            if (_halfLeft <= 0 && _divisor > 0)
            {
                _high = !_high;
                _halfLeft = (double)(_high ? _divisor - _divisor / 2 : _divisor / 2) / PitClock;
            }

            var part = _divisor > 0 ? Math.Min(seconds, _halfLeft) : seconds;
            var target = !_on ? 0 : clicks ? _high ? 2 : 0 : _high ? 1 : -1;
            var moving = Math.Min(part, Math.Abs(target - _cone) / speed);
            var next = moving < part ? target : _cone + Math.Sign(target - _cone) * speed * moving;
            sum += (_cone + next) / 2 * moving + next * (part - moving);
            _cone = next;
            _halfLeft -= part;
            seconds -= part;
        }

        return sum;
    }

    /// <summary>
    /// Low pass of the steps: windowed sinc over 16 samples, half the level at 20/44.1 of the sample rate, averaged over a
    /// sample like <see cref="SmoothSample"/>.
    /// </summary>
    private static readonly double[] LowPass = CreateLowPass();

    private static double[] CreateLowPass()
    {
        var taps = new double[16 * Steps];
        for (var i = 0; i < taps.Length; i++)
        {
            var x = (i - (taps.Length - 1) / 2.0) / Steps;
            var window = 0.42 + 0.5 * Math.Cos(2 * Math.PI * x / 16) + 0.08 * Math.Cos(4 * Math.PI * x / 16);
            taps[i] = Sinc(2 * 20 / 44.1 * x) * window;
        }

        var averaged = new double[taps.Length + Steps - 1];
        for (var i = 0; i < taps.Length * Steps; i++)
            averaged[i / Steps + i % Steps] += taps[i / Steps];
        var total = averaged.Sum();
        return [.. averaged.Select(t => t / total)];
    }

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
        if (_divisor < PitClock / SquareUpToHz)
        {
            var frequency = (double)PitClock / _divisor;
            for (var i = 0; i < count; i++)
            {
                _cycles = (_phase + PitClock / 2.0) / period;      // the middle of the sample
                samples.Add(SmoothSample(frequency));
                _phase = (_phase + PitClock) % period;
            }

            _cycles = 0;
            return;
        }

        var high = (long)((_divisor + 1) / 2) * SampleRate;
        for (var i = 0; i < count; i++)
        {
            samples.Add(_phase < high ? Amplitude : (short)-Amplitude);
            _phase = (_phase + PitClock) % period;
        }
    }
}
