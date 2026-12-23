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

    /// <summary>#437: a tone in a run of tones has no mirror frequencies either and the level of the one above.</summary>
    [Fact]
    public void A_tone_of_a_run_has_no_mirror_frequencies()
    {
        var time = TimeSpan.FromSeconds(1);
        var (gated, other) = (new List<short>(), new List<short>());
        var synth = new SpeakerSynth(44100, A);
        synth.Apply([SoundCommand.Sound(6500)], null, time, gated);
        new SpeakerSynth(44100, A).Apply(SoundCommand.Sound(6500), time, other);

        Assert.Equal(44100, gated.Count);
        var hz = 1193181.0 / synth.Divisor;
        Assert.InRange(Strength(gated, hz) / Strength(other, hz), 0.99, 1.01);
        Assert.True(Strength(gated, 44100 - 5 * hz) < 2, $"{Strength(gated, 44100 - 5 * hz)}");
        Assert.True(Strength(gated, 44100 - 7 * hz) < 2, $"{Strength(gated, 44100 - 7 * hz)}");
    }

    /// <summary>
    /// #437: a tone that ends after 7 µs is a click of the size in the recordings (307 to 314 of a full level of 5000, one
    /// sample; the speaker needs 70 µs from side to side), and none in the low half of the period the counter runs through.
    /// </summary>
    [Fact]
    public void A_tone_ended_at_once_is_a_click_while_the_counter_is_high()
    {
        var synth = new SpeakerSynth(44100, 5000);
        var samples = new List<short>();
        synth.Apply([.. Enumerable.Repeat(SoundCommand.Sound(100), 200)], TimeSpan.FromMicroseconds(7), TimeSpan.FromMilliseconds(20), samples);

        Assert.Equal(882, samples.Count);        // 20 ms: two periods of 100 Hz, high first
        Assert.False(synth.On);
        int[] clicks = [.. samples.Chunk(441 / 2).Take(4).Select(half => half.Sum(s => s))];
        Assert.InRange(clicks[0] / 50.0, 285, 325);
        Assert.InRange(clicks[2] / 50.0, 285, 325);
        Assert.InRange(clicks[1] / 50.0, -20, 20);
        Assert.InRange(clicks[3] / 50.0, -20, 20);
    }

    /// <summary>#437: the counter takes a new divisor at the end of the running half period, not in the middle of it.</summary>
    [Fact]
    public void A_tone_of_a_run_starts_with_the_next_half_period()
    {
        var synth = new SpeakerSynth(44100, A);
        var samples = new List<short>();
        synth.Apply([SoundCommand.Sound(100)], null, TimeSpan.FromMilliseconds(1), samples);
        synth.Apply([SoundCommand.Sound(500)], null, TimeSpan.FromMilliseconds(8), samples);

        var edges = Enumerable.Range(30, samples.Count - 30).Where(i => samples[i - 1] > 0 != samples[i] > 0).Select(i => i / 44.1).ToList();
        Assert.InRange(edges[0], 5, 5.4);        // half of 10 ms, though the tone has changed after 1 ms
        Assert.InRange(edges[1] - edges[0], 0.95, 1.05);
        Assert.InRange(edges[2] - edges[1], 0.95, 1.05);
    }

    /// <summary>
    /// #437: a run is as long as its time, and what comes after it is sample for sample what it was when the last tone of
    /// the run stood alone.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_run_of_tones_leaves_the_other_tones_as_they_are(bool clicks)
    {
        SoundCommand[] tones = [.. Enumerable.Range(100, 300).Select(SoundCommand.Sound)];
        var synth = new SpeakerSynth(44100, A);
        var samples = synth.Render([SoundCommand.Delay(3)]).ToList();
        synth.Apply(tones, clicks ? TimeSpan.FromMicroseconds(7) : null, TimeSpan.FromMilliseconds(21), samples);
        Assert.Equal((int)(24 * 44.1), samples.Count);

        var plain = new SpeakerSynth(44100, A);
        plain.Render([SoundCommand.Delay(3), .. tones, .. clicks ? [SoundCommand.NoSound] : Array.Empty<SoundCommand>(), SoundCommand.Delay(21)]);
        SoundCommand[] after = [SoundCommand.Sound(700), SoundCommand.Delay(20)];
        Assert.Equal(plain.Render(after), synth.Render(after));
    }

    /// <summary>
    /// Review #441 P3-1: after a delay a run starts with the speaker at rest. What is left of the run before it (position of the
    /// speaker, steps in the low pass) would be a crack of the full level in front of clicks of a few percent.
    /// </summary>
    [Theory]
    [InlineData(1.0, false)]
    [InlineData(3.7, false)]
    [InlineData(6.2, false)]
    [InlineData(3.7, true)]
    public void Nothing_of_a_run_is_left_after_a_pause(double ms, bool timed)
    {
        var synth = new SpeakerSynth(44100, A);
        synth.Apply([SoundCommand.Sound(200)], null, TimeSpan.FromMilliseconds(ms), []);
        if (timed)
            synth.Apply(SoundCommand.NoSound, TimeSpan.FromMilliseconds(20), []);      // between two bolts of the lightning
        else
            synth.Render([SoundCommand.NoSound, SoundCommand.Delay(20)]);

        var clicks = new List<short>();
        synth.Apply([.. Enumerable.Repeat(SoundCommand.Sound(200), 100)], TimeSpan.FromMicroseconds(7), TimeSpan.FromMilliseconds(10), clicks);
        Assert.InRange(clicks.Max(s => Math.Abs((int)s)), 1, A / 10);
    }

    /// <summary>
    /// #440: a high tone with a delay has the level of the recordings (death picture 5 in s7_32, of 5000: 4.5 kHz 3740,
    /// 8.5 kHz 2184, 10.5 kHz 1740) and no mirror frequencies; up to 2500 Hz the square wave stays.
    /// </summary>
    [Theory]
    [InlineData(4500, 3740)]
    [InlineData(8500, 2184)]
    [InlineData(10500, 1740)]
    public void A_high_tone_has_the_level_of_the_reference(int hz, double level)
    {
        var synth = new SpeakerSynth(44100, 5000);
        var samples = synth.Render([SoundCommand.Sound(hz), SoundCommand.Delay(1000)]).ToList();
        Assert.Equal(44100, samples.Count);
        Assert.InRange(Math.Sqrt(samples.Average(s => (double)s * s)) / level, 0.94, 1.06);
        var pitch = 1193181.0 / synth.Divisor;
        for (var k = 5; k <= 15; k += 2)
        {
            var mirror = Math.Abs(k * pitch - 44100 * Math.Round(k * pitch / 44100));
            if (k * pitch > 22050 && Math.Abs(mirror - pitch) > 50 && Math.Abs(mirror - 3 * pitch) > 50)
                Assert.True(Strength(samples, mirror) < 5, $"{mirror} Hz: {Strength(samples, mirror)}");
        }
    }

    [Fact]
    public void The_highest_tone_of_the_turn_is_still_a_square_wave()
    {
        var samples = new SpeakerSynth(44100, A).Render([SoundCommand.Sound(2500), SoundCommand.Delay(10)]);
        Assert.All(samples, s => Assert.Equal(A, Math.Abs(s)));
    }

    /// <summary>#440: with a growth of 1 the second of two tones is twice as long as the first (rings of an explosion).</summary>
    [Fact]
    public void The_tones_of_a_run_can_grow()
    {
        var samples = new List<short>();
        new SpeakerSynth(44100, A).Apply([SoundCommand.Sound(1000), SoundCommand.Sound(500)], null, TimeSpan.FromMilliseconds(30), samples, 1);

        Assert.Equal(1323, samples.Count);
        var edges = Enumerable.Range(30, samples.Count - 30).Where(i => samples[i - 1] > 0 != samples[i] > 0).Select(i => i / 44.1).ToList();
        var change = edges.Zip(edges.Skip(1)).First(e => e.Second - e.First > 0.9).First;
        Assert.InRange(change, 9.9, 10.8);       // the next half period after 10 ms
    }

    [Fact]
    public void Only_tones_share_a_time() => Assert.Throws<ArgumentException>(() =>
        new SpeakerSynth().Apply([SoundCommand.Sound(100), SoundCommand.NoSound], null, TimeSpan.FromMilliseconds(1), []));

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
