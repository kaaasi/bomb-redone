using BombRedone.Tests.Support;
using BombRedone.UI.Tests.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Issue #418 (spur cri-sirene): a CRI on a tank plays a siren of 58,002 tones without Crt.Delay (O6:0905–0931). In the
/// original it lasts 522 ms, the picture stands meanwhile (recordings s16_01–03, s16_05; docs/analyse/ton.md section 12.10);
/// in the remake each tone had 0 samples.
/// </summary>
public sealed class SirenTests
{
    private const int Cri = 8;
    private const double SirenMs = 522;
    private const double PictureMs = 1000.0 / 60;

    /// <summary>
    /// The siren as heard: up and down in 186 ms each, 149.5 ms without a sound between them (tones above 22 kHz). A buffer of the
    /// device is the tolerance (the start is set on the time line of the pictures).
    /// </summary>
    private static void AssertSiren(PlaybackBench.Siren? siren)
    {
        Assert.NotNull(siren);
        Assert.InRange(siren.To - siren.From, SirenMs - PictureMs, SirenMs + PictureMs);
        Assert.True(siren.Still, "the picture changes during the siren");
        // As for the other tones of a shot (TurnSoundTests): the window shows the picture PictureLatencyMs later.
        const int latest = SampleQueue.PictureLatencyMs + SampleQueue.ChunkMs;
        var sounds = siren.Sounds.SkipWhile(s => s.From < siren.From + latest - 40).ToList();
        Assert.True(sounds.Count > 1, "sounds: " + string.Join(' ', siren.Sounds));
        var ((up, top), (back, end)) = (sounds[0], sounds[1]);
        Assert.InRange(top - up, 186 - SampleQueue.ChunkMs, 187);
        Assert.InRange(back - top, 149, 150);
        Assert.InRange(up - siren.From, latest - 40, latest);
        // The end only without another sound right behind it (death of the tank).
        if (end - back < 220)
            Assert.InRange(end - up, SirenMs - SampleQueue.ChunkMs, SirenMs + 1);
    }

    [Fact]
    public void A_cri_on_a_tank_sounds_and_holds_the_picture_as_long_as_the_original()
    {
        var bench = new PlaybackBench(weapon: Cri);

        AssertSiren(bench.FireCri(90, 50));
        AssertSiren(bench.FireCri(90, 50));      // the other player, after the siren before
    }

    /// <summary>
    /// The shots of computers wait for the last tone of their turn; siren and picture stay together. A computer plans the weapons
    /// 1..5 and 11 only and comes down to a CRI when nothing else is left (U129:01D6); the kinds 2 and 4 cannot do without them.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(50)]
    public void The_siren_of_a_computer_shot_sounds_with_its_picture(double computeMs)
    {
        var sirens = new[] { 1, 3, 5, 6, 7 }.SelectMany(kind =>
            new PlaybackBench(computeMs, computer: kind, weapon: Cri).ComputerSirens()).ToList();

        Assert.True(sirens.Count > 5, $"{sirens.Count} hits");
        Assert.All(sirens, AssertSiren);
    }

    /// <summary>
    /// The siren the device gets against the original (session 16, WAV of DOSBox 0.74-3): same length, same silence in the
    /// middle, and in steps of 10 ms the same pitch and level.
    /// </summary>
    [GameDataFact]
    public void The_siren_sounds_like_the_recording()
    {
        var (recording, rate) = SoundS7Recording.ReadWav(SoundS7Recording.Path("s16_05_cri-8d-treffer-eigener-panzer.wav"));
        Assert.Equal(SampleQueue.SampleRate, rate);
        // The siren between the end of the flight and the landslide; the tail of the recording is a slow decay without steps.
        var steps = Enumerable.Range((int)(2.43 * rate), (int)(0.6 * rate)).Where(i => Math.Abs(recording[i + 1] - recording[i]) > 20).ToList();
        var original = recording[steps[0]..(steps[^1] + 1)];

        var siren = new PlaybackBench(weapon: Cri).FireCri(90, 50);
        Assert.NotNull(siren);
        var start = siren.Tone[0].Time;
        var remake = new double[(int)Math.Round((siren.Tone[^1].Time - start) * rate / 1000) + 1];
        foreach (var (time, level) in siren.Tone)
            remake[(int)Math.Round((time - start) * rate / 1000)] = level * 5000 / 6000.0;     // level of DOSBox to that of SpeakerSynth

        Assert.InRange((remake.Length - original.Length) * 1000.0 / rate, -5, 1);
        var window = rate / 100;
        for (var from = 2 * window; from + 3 * window < original.Length; from += window)
        {
            var (hz, level) = Analyse(original.AsSpan(from, window), rate);
            var (hzHere, levelHere) = Analyse(remake.AsSpan(from, window), rate);
            var ms = from * 1000 / rate;
            if (Math.Abs(ms - 186) < 15 || Math.Abs(ms - 336) < 15)
                continue;                                                 // the edges of the silence
            Assert.True(Math.Abs(hz - hzHere) <= 200, $"{ms} ms: {hzHere:F0} Hz, original {hz:F0} Hz");
            Assert.True(Math.Abs(level - levelHere) <= 20 + 0.03 * level, $"{ms} ms: level {levelHere:F0}, original {level:F0}");
        }
    }

    /// <summary>Mean pitch (zero crossings) and RMS level without the direct component.</summary>
    private static (double Hz, double Level) Analyse(ReadOnlySpan<double> samples, int rate)
    {
        double mean = 0, sum = 0;
        foreach (var s in samples)
            mean += s / samples.Length;
        var crossings = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            sum += (samples[i] - mean) * (samples[i] - mean);
            if (i > 0 && samples[i] >= mean != samples[i - 1] >= mean)
                crossings++;
        }

        var level = Math.Sqrt(sum / samples.Length);
        return level < 20 ? (0, level) : (crossings * rate / 2.0 / samples.Length, level);
    }
}
