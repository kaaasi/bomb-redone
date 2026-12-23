using System.Buffers.Binary;
using System.Text;
using BombRedone.Core.Shot;
using BombRedone.Tests.Support;
using BombRedone.UI.Tests.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Issue #437 (spur todesbild-ton): the original gives out a tone for each particle, grain and splinter while it draws, without
/// Crt.Delay. In the remake those tones had no time: death pictures 1 and 3, the splinters of death picture 0 and the
/// Xplosive Dirt were silent, in death pictures 2 and 4 one tone of each picture stood for all of them. Measured in recordings
/// of the original (docs/analyse/ton.md section 12.12).
/// </summary>
public sealed partial class PictureToneTests
{
    private const double Rate = PictureToneRig.Rate;

    /// <summary>Level of SpeakerSynth to that of DOSBox.</summary>
    private const double DosBox = 5000 / 6000.0;

    private static double[] Doubles(ReadOnlySpan<short> samples)
    {
        var result = new double[samples.Length];
        for (var i = 0; i < result.Length; i++)
            result[i] = samples[i] * DosBox;
        return result;
    }

    /// <summary>RMS level without the direct component.</summary>
    private static double Level(IReadOnlyCollection<double> x)
    {
        var mean = x.Average();
        return Math.Sqrt(x.Average(v => (v - mean) * (v - mean)));
    }

    /// <summary>RMS level of what is left after averaging over 1 ms: the pitch of the clicks, without the clicks themselves.</summary>
    private static double LowLevel(double[] x) => Level([.. x.Chunk(44).Where(c => c.Length == 44).Select(c => c.Average())]);

    /// <summary>Lengths of the half periods in ms.</summary>
    private static List<double> Halves(double[] x)
    {
        var edges = new List<double>();
        for (var i = 1; i < x.Length; i++)
        {
            if (x[i - 1] > 0 != x[i] > 0)
                edges.Add((i - 1 - x[i - 1] / (x[i] - x[i - 1])) / Rate);
        }

        return [.. edges.Zip(edges.Skip(1), (a, b) => b - a)];
    }

    private static double Pitch(double[] x) => Halves(x) is { Count: > 0 } h ? 500 / h.Average() : 0;

    /// <summary>The waves of death pictures 1 and 3: from the first step to the end of the fifth, at least 20 ms long.</summary>
    private static List<(double From, double To)> Waves(PictureToneRig.Result shot)
    {
        var steps = shot.Of(ShotFrameKind.Wave, ShotFrameKind.Particles);
        return [.. steps.Chunk(5).Select(w => (w[0].From, w[^1].To)).Where(w => w.To - w.From > 20)];
    }

    /// <summary>Death pictures 1 and 3: each wave clicks quietly from its first to its last step, between them is silence.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public void The_particles_of_a_death_picture_click_as_long_as_they_are_drawn(int choice)
    {
        var shots = PictureToneRig.Deaths(choice, 3).ToList();
        Assert.Equal(3, shots.Count);
        foreach (var shot in shots)
        {
            var waves = Waves(shot);
            Assert.NotEmpty(waves);
            foreach (var (from, to) in waves)
            {
                for (var at = from + 1; at + 10 < to; at += 10)
                    Assert.InRange(Level(Doubles(shot.Between(at, at + 10))), 20, 160);
                // The last wave of a few particles may follow after 6 ms.
                var next = shot.Of(ShotFrameKind.Wave).Select(w => w.From).Where(w => w > to).DefaultIfEmpty(double.MaxValue).Min();
                Assert.False(shot.Between(to + 1, Math.Min(to + 10, next - 1)).ContainsAnyExcept((short)0), $"sound after the wave at {to} ms");
            }
        }
    }

    /// <summary>
    /// Death picture 4: a new tone for each grain, 100 k to 100 k + 1000 Hz in ring k. A counter takes them from half period to half
    /// period, so no two are alike; the pitch rises from ring to ring.
    /// </summary>
    [Fact]
    public void The_fountain_sounds_with_a_tone_for_each_grain()
    {
        foreach (var shot in PictureToneRig.Deaths(4, 3))
        {
            var rings = shot.Of(ShotFrameKind.Fountain);
            Assert.InRange(rings.Count, 30, 59);
            for (var k = 1; k <= rings.Count; k++)
            {
                if (rings[k - 1].Frame.Size < 100)
                    continue;
                var x = Doubles(shot.During(rings[k - 1])[50..]);
                var halves = Halves(x);
                Assert.InRange(Pitch(x), 100 * k, 100 * k + 1000);
                Assert.True(halves.Max() > (1 + 5.0 / (k + 10)) * halves.Min(), $"ring {k}: {halves.Min()} to {halves.Max()} ms");
            }
        }
    }

    /// <summary>Xplosive Dirt: 100 i to 100 i + 199 Hz in ring i of 3 to 10, as long as the grains are drawn, then silence.</summary>
    [Fact]
    public void The_grains_of_the_dirt_sound_with_a_rising_pitch()
    {
        for (var s = 1; s <= 5; s++)
        {
            var shot = PictureToneRig.Fire((uint)(7919 * s), 17, 75, 200);
            var grains = Assert.Single(shot.Of(ShotFrameKind.Grains));
            var ms = grains.To - grains.From;
            Assert.Equal(0.048 * grains.Frame.Size, ms, 0.01);
            var parts = Enumerable.Range(0, 3).Select(i =>
                Doubles(shot.Between(grains.From + 2 + (ms - 3) * i / 3, grains.From + 2 + (ms - 3) * (i + 1) / 3))).ToList();
            Assert.All(parts, p => Assert.InRange(Level(p), 4000, 5000));
            Assert.True(Pitch(parts[0]) < Pitch(parts[1]) && Pitch(parts[1]) < Pitch(parts[2]), string.Join(' ', parts.Select(Pitch)));
            Assert.False(shot.Between(grains.To + 1, grains.To + 15).ContainsAnyExcept((short)0));
        }
    }

    /// <summary>
    /// The splinters of death picture 0 fly one after another with 1500 + 5 · height Hz, those of picture 2 together. NoSound
    /// comes before the picture in the first case: the flight was silent.
    /// </summary>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void The_flight_of_the_splinters_sounds(int choice)
    {
        foreach (var shot in PictureToneRig.Deaths(choice, 3))
        {
            var flights = shot.Of(ShotFrameKind.Splinters).Where(p => p.Frame.Size > 0).ToList();
            Assert.NotEmpty(flights);
            var (from, to) = (flights[0].From, flights[^1].To);
            foreach (var flight in choice == 0 ? flights.Where(p => p.Frame.Size > 20) : [new(default, from, to)])
            {
                var x = Doubles(shot.Between(flight.From + 5, flight.To - 1));
                Assert.InRange(Pitch(x), 1400, 2300);
                Assert.InRange(Level(x), 4300, 5000);
            }
        }
    }

    /// <summary>Without "Effect" nothing sounds and the pictures stand as long as before.</summary>
    [Fact]
    public void Without_effect_there_is_no_sound()
    {
        foreach (var shot in Enumerable.Range(0, 5).Select(choice => PictureToneRig.Deaths(choice, 1, sound: false).Single())
            .Append(PictureToneRig.Fire(7919, 17, 75, 200, sound: false)))
        {
            Assert.Equal(0, shot.Tones);
            Assert.False(shot.Samples.AsSpan().ContainsAnyExcept((short)0));
        }
    }

    /// <summary>Tones and pictures stay together: the playback is as long as its pictures, less than a millisecond apart.</summary>
    [Fact]
    public void The_tones_take_no_time_beside_the_pictures()
    {
        foreach (var shot in Enumerable.Range(0, 5).SelectMany(choice => PictureToneRig.Deaths(choice, 2))
            .Append(PictureToneRig.Fire(7919, 17, 75, 200)))
            Assert.InRange(shot.Pictures[^1].To - shot.Samples.Length / Rate, -0.1, 1.1);
    }

    /// <summary>
    /// Death picture 3 against the original (s7_46, s8_77; death picture 1 differs from it only in the steps of the drawing): the
    /// clicks have the same level, and so has the pitch the running counter gives them.
    /// </summary>
    [GameDataTheory]
    [InlineData("s7_46_b-r2-schuss3-tod.avi", 2.85, 4.75)]
    [InlineData("s8_77_e-spiel2-schuss2.avi", 2.55, 3.65)]
    public void The_clicks_sound_like_the_recording(string name, double from, double to)
    {
        var original = Sounds(ReadAvi(name), from, to).Where(w => w.Length > 20 * Rate).ToList();
        Assert.True(original.Count >= 4, $"{original.Count} waves");
        var remake = PictureToneRig.Deaths(3, 5).SelectMany(shot => Waves(shot).Select(w => Doubles(shot.Between(w.From + 1, w.To - 1)))).ToList();

        AssertClose(Mean(original, Level), Mean(remake, Level), 0.15);
        AssertClose(Mean(original, LowLevel), Mean(remake, LowLevel), 0.25);

        static double Mean(List<double[]> waves, Func<double[], double> level) =>
            Math.Sqrt(waves.Sum(w => level(w) * level(w) * w.Length) / waves.Sum(w => w.Length));
    }

    /// <summary>
    /// Death picture 4 against the original (s7_59, s9_16, other rounds, so ring for ring is not to be had): at the same pitch the
    /// tones have the same level, and the pitch rises over the same range.
    /// </summary>
    [GameDataTheory]
    [InlineData("s7_59_c-r1-schuss1-tod.avi", 1.55, 4.3)]
    [InlineData("s9_16_spiel1-z03-p2-schuss.avi", 2.65, 4.95)]
    public void The_fountain_sounds_like_the_recording(string name, double from, double to)
    {
        var original = Windows(Sounds(ReadAvi(name), from, to).MaxBy(s => s.Length)!);
        var remake = PictureToneRig.Deaths(4, 5).SelectMany(shot =>
        {
            var rings = shot.Of(ShotFrameKind.Fountain);
            return Windows(Doubles(shot.Between(rings[0].From + 2, rings[^1].To)));
        }).ToList();

        Assert.True(original.Count > 30, $"{original.Count} windows");
        foreach (var (pitch, level) in original.Where(w => w.Pitch > 1000))
        {
            var same = remake.Where(w => Math.Abs(w.Pitch / pitch - 1) < 0.1).ToList();
            Assert.True(same.Count > 0, $"{pitch:F0} Hz");
            AssertClose(level, same.Average(w => w.Level), 0.06);
        }

        static List<(double Pitch, double Level)> Windows(double[] x) =>
            [.. x.Chunk((int)(50 * Rate)).Where(c => c.Length == (int)(50 * Rate)).Select(c => (Pitch(c), Level(c)))];
    }

    private static void AssertClose(double expected, double actual, double tolerance) =>
        Assert.True(Math.Abs(actual / expected - 1) <= tolerance, $"{actual:F1}, original {expected:F1}");

    /// <summary>The sounds between two times (s): from edge to edge, parted by at least <paramref name="gap"/> ms without one.</summary>
    private static List<double[]> Sounds(double[] recording, double from, double to, double gap = 20)
    {
        var edges = Enumerable.Range((int)(from * 44100), (int)((to - from) * 44100))
            .Where(i => Math.Abs(recording[i + 1] - recording[i]) > 20).ToList();
        var starts = Enumerable.Range(0, edges.Count).Where(i => i == 0 || edges[i] - edges[i - 1] > gap * Rate).ToList();
        return [.. starts.Select((s, n) => recording[edges[s]..(edges[(n + 1 < starts.Count ? starts[n + 1] : edges.Count) - 1] + 2)])];
    }

    /// <summary>The left channel of the sound track of a DOSBox video (AVI, 16-bit PCM, stream 1).</summary>
    private static double[] ReadAvi(string name)
    {
        var ton = new DirectoryInfo(Path.GetDirectoryName(SoundS7Recording.Path("s16_05_cri-8d-treffer-eigener-panzer.wav"))!);
        var path = Path.Combine(ton.Parent!.Parent!.FullName, "bilder", ton.Name, name);
        Assert.True(File.Exists(path), $"{path} is missing: tools/claude/fetch-reference.sh bilder");
        var data = File.ReadAllBytes(path);
        var samples = new List<double>();
        Walk(12, data.Length);
        return [.. samples];

        void Walk(int at, int end)
        {
            while (at + 8 <= end)
            {
                var tag = Encoding.ASCII.GetString(data, at, 4);
                var size = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(at + 4));
                if (tag == "LIST")
                    Walk(at + 12, at + 8 + size);
                for (var i = at + 8; tag == "01wb" && i + 4 <= at + 8 + size; i += 4)
                    samples.Add(BinaryPrimitives.ReadInt16LittleEndian(data.AsSpan(i)));
                at += 8 + size + (size & 1);
            }
        }
    }
}
