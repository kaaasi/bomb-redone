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

    [GameDataFact]
    public void OriginalDocumentationDescribesSoundOptions()
    {
        // Anchors the audio layer to the original: the menu "Sound Options" of BOMB.DOC (bildschirme.md B2a).
        var text = File.ReadAllText(TestGameData.Load().Require("BOMB.DOC"));
        Assert.Contains("SOUND OPTIONS", text);
    }
}
