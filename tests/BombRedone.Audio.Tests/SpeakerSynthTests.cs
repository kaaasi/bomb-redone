using BombRedone.Core.Sound;
using BombRedone.Tests.Support;

namespace BombRedone.Audio.Tests;

public class SpeakerSynthTests
{
    private const short A = 6000;

    private static short[] Render(int rate, params SoundCommand[] commands) => new SpeakerSynth(rate, A).Render(commands);

    [Fact]
    public void A_tone_is_a_square_wave_of_the_pit_divisor()
    {
        // 1000 Hz: divisor 1193181 div 1000 = 1193, high for 597 ticks; at 8000 Hz one sample is 149.15 ticks.
        var samples = Render(8000, SoundCommand.Sound(1000), SoundCommand.Delay(1));

        Assert.Equal(new short[] { A, A, A, A, A, -A, -A, -A }, samples);
    }

    [Fact]
    public void NoSound_and_tones_below_19_Hz_are_silent()
    {
        Assert.Equal(new short[8], Render(8000, SoundCommand.NoSound, SoundCommand.Delay(1)));
        Assert.Equal(new short[8], Render(8000, SoundCommand.Sound(18), SoundCommand.Delay(1)));
        Assert.Equal(new short[8], Render(8000, SoundCommand.Sound(1000), SoundCommand.NoSound, SoundCommand.Delay(1)));
    }

    [Fact]
    public void A_tone_below_19_Hz_keeps_the_previous_tone()
    {
        var expected = Render(8000, SoundCommand.Sound(1000), SoundCommand.Delay(2));

        Assert.Equal(expected, Render(8000, SoundCommand.Sound(1000), SoundCommand.Delay(1), SoundCommand.Sound(0),
            SoundCommand.Sound(18), SoundCommand.Delay(1)));
    }

    [Fact]
    public void The_phase_runs_on_over_delays_and_repeated_tones()
    {
        var expected = Render(44100, SoundCommand.Sound(440), SoundCommand.Delay(30));

        Assert.Equal(expected, Render(44100, SoundCommand.Sound(440), SoundCommand.Delay(10), SoundCommand.Sound(440),
            SoundCommand.Delay(7), SoundCommand.Delay(13)));
    }

    [Fact]
    public void Delays_keep_the_fraction_of_a_sample()
    {
        var commands = Enumerable.Repeat(SoundCommand.Delay(1), 10).Prepend(SoundCommand.Sound(2000)).ToArray();

        Assert.Equal(441, Render(44100, commands).Length);
        Assert.Equal(44, Render(44100, SoundCommand.Delay(1)).Length);
    }

    [Fact]
    public void Sound_and_NoSound_take_no_time()
    {
        Assert.Empty(Render(44100, SoundCommand.Sound(1000), SoundCommand.NoSound, SoundCommand.Sound(500)));
    }

    [Fact]
    public void The_bytes_are_16_bit_little_endian()
    {
        Assert.Equal(new byte[] { 0x70, 0x17, 0x90, 0xE8, 0, 0 }, SpeakerSynth.ToBytes([6000, -6000, 0]));
    }

    [Fact]
    public void The_launch_tones_last_100_ms()
    {
        // O4:01F5–02DF: 13 tones with 3 + 3 + 7 · 5 + 9 + 13 + 17 + 20 = 100 ms, then NoSound
        var hz = new[] { 111, 222, 333, 444, 555, 666, 777, 888, 999, 1111, 1333, 1777, 2111 };
        var ms = new[] { 3, 3, 5, 5, 5, 5, 5, 5, 5, 9, 13, 17, 20 };
        var commands = hz.Zip(ms, (h, m) => new[] { SoundCommand.Sound(h), SoundCommand.Delay(m) }).SelectMany(x => x)
            .Append(SoundCommand.NoSound).ToArray();
        var synth = new SpeakerSynth(44100, A);

        var samples = synth.Render(commands);

        Assert.Equal(4410, samples.Length);
        Assert.False(synth.On);
        Assert.Equal(1193181 / 2111, synth.Divisor);
        Assert.All(samples, s => Assert.True(s == A || s == -A));
    }

    /// <summary>The siren of the CRI (O6:0905–0931, #418): 58,002 tones, 9 µs each.</summary>
    private static short[] Siren(int rate = 44100)
    {
        var synth = new SpeakerSynth(rate, 5000);                  // the level of the recordings
        var samples = new List<short>();
        for (var hz = 1000; hz <= 30000; hz++)
            synth.Apply(SoundCommand.Sound(hz), TimeSpan.FromMicroseconds(9), samples);
        for (var hz = 30000; hz >= 1000; hz--)
            synth.Apply(SoundCommand.Sound(hz), TimeSpan.FromMicroseconds(9), samples);
        return [.. samples];
    }

    private static double Level(ReadOnlySpan<short> samples)
    {
        double sum = 0;
        foreach (var s in samples)
            sum += (double)s * s;
        return Math.Sqrt(sum / samples.Length);
    }

    [Fact]
    public void Tones_shorter_than_a_sample_add_up_to_their_time()
    {
        Assert.Equal((int)(58002 * 9e-6 * 44100), Siren().Length);
        Assert.Equal((int)(58002 * 9e-6 * 48000), Siren(48000).Length);
    }

    /// <summary>
    /// Levels of the recordings s16_01 and s16_05 over 10 ms, up and down (docs/analyse/ton.md section 12.10); nothing in the
    /// middle, where the tones lie above half the sample rate.
    /// </summary>
    [Theory]
    [InlineData(20, 4134)]
    [InlineData(80, 1902)]
    [InlineData(150, 873)]
    [InlineData(262, 0)]
    [InlineData(400, 1162)]
    [InlineData(480, 3330)]
    public void The_siren_gets_quieter_with_the_pitch_as_in_the_recording(int ms, double expected)
    {
        var level = Level(Siren().AsSpan((int)(ms * 44.1) - 220, 441));

        Assert.InRange(level, expected * 0.97, expected * 1.03);
    }

    /// <summary>
    /// A square wave of 10 kHz has its third overtone at 30 kHz; sampled at 44.1 kHz it would be heard at 14.1 kHz, a tone of
    /// 25 kHz at 19.1 kHz.
    /// </summary>
    [Fact]
    public void A_tone_with_a_time_has_no_mirror_frequencies()
    {
        var synth = new SpeakerSynth(44100, A);
        var samples = new List<short>();
        synth.Apply(SoundCommand.Sound(10000), TimeSpan.FromSeconds(1), samples);
        Assert.Equal(44100, samples.Count);
        var hz = 1193181.0 / synth.Divisor;
        Assert.True(Strength(samples, hz) > 2000);
        Assert.True(Strength(samples, 44100 - 3 * hz) < 2, $"{Strength(samples, 44100 - 3 * hz)}");

        samples.Clear();
        synth.Apply(SoundCommand.Sound(25000), TimeSpan.FromMilliseconds(10), samples);
        Assert.All(samples, s => Assert.Equal(0, s));
    }

    /// <summary>Amplitude of the part of <paramref name="samples"/> at <paramref name="hz"/>.</summary>
    private static double Strength(List<short> samples, double hz)
    {
        double sin = 0, cos = 0;
        for (var i = 0; i < samples.Count; i++)
        {
            var (s, c) = Math.SinCos(2 * Math.PI * hz * i / 44100);
            sin += samples[i] * s;
            cos += samples[i] * c;
        }

        return 2 * Math.Sqrt(sin * sin + cos * cos) / samples.Count;
    }

    [Fact]
    public void A_delay_has_no_other_time() => Assert.Throws<ArgumentException>(() =>
        new SpeakerSynth().Apply(SoundCommand.Delay(1), TimeSpan.FromMilliseconds(1), []));

    [GameDataFact]
    public void OriginalDocumentationDescribesSoundOptions()
    {
        // Anchors the audio layer to the original: the menu "Sound Options" of BOMB.DOC (bildschirme.md B2a).
        var text = File.ReadAllText(TestGameData.Load().Require("BOMB.DOC"));
        Assert.Contains("SOUND OPTIONS", text);
    }
}
