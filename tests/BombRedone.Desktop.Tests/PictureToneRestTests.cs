using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Tests.Support;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Issue #440 (spur resttoene): the tones left after #437. The lightning was silent, a CRI in the terrain and the large
/// explosions had one tone for many, the parts of a MIRV one flight tone for all of them, and high tones (laser, Sonic Blaster,
/// death pictures 5 and 6) were too loud and full of mirror frequencies. Measured in recordings of the original
/// (docs/analyse/ton.md section 12.13).
/// </summary>
public sealed partial class PictureToneTests
{
    /// <summary>Spread of the half periods against their mean: about 0 for one steady tone.</summary>
    private static double Jitter(double[] x)
    {
        var halves = Halves(x);
        var mean = halves.Average();
        return Math.Sqrt(halves.Average(h => (h - mean) * (h - mean))) / mean;
    }

    /// <summary>RMS level of the part of <paramref name="x"/> above about 8 kHz (difference of neighbours, twice).</summary>
    private static double HighLevel(double[] x) =>
        Level([.. x.Skip(2).Select((v, i) => (v - 2 * x[i + 1] + x[i]) / 4)]);

    /// <summary>
    /// O6:181F: a tone of 600 to 1199 Hz for each of the 159 rows of a bolt while it is taken back, 8.3 ms at the end of its
    /// 62 ms, then NoSound.
    /// </summary>
    [Fact]
    public void Each_bolt_of_the_lightning_sounds_while_it_is_taken_back()
    {
        var bolts = 0;
        for (var s = 1; s <= 10; s++)
        {
            var shot = PictureToneRig.Lightning((uint)(7919 * s));
            foreach (var bolt in shot.Of(ShotFrameKind.Bolt))
            {
                bolts++;
                // Whole milliseconds, parts of one are carried over: up to 1 ms early.
                Assert.False(shot.Between(bolt.From + 1, bolt.To - 9.5).ContainsAnyExcept((short)0));
                var x = Doubles(shot.Between(bolt.To - 7.8, bolt.To - 1.2));
                Assert.InRange(Pitch(x), 600, 1200);
                Assert.InRange(Level(x), 4300, 5000);
                Assert.True(Jitter(x) > 0.08, $"{Jitter(x)}");
            }

            Assert.InRange(shot.Pictures[^1].To - shot.Samples.Length / Rate, -0.1, 1.1);
        }

        Assert.True(bolts > 20, $"{bolts} bolts");
    }

    [Fact]
    public void Without_effect_the_lightning_is_silent()
    {
        var shot = PictureToneRig.Lightning(7919, sound: false);
        Assert.NotEmpty(shot.Of(ShotFrameKind.Bolt));
        Assert.False(shot.Samples.AsSpan().ContainsAnyExcept((short)0));
    }

    /// <summary>The bolts of s5_100: six tones of 8.1 to 8.5 ms, 61.8 to 62.8 ms apart (the seventh runs into the explosion).</summary>
    [GameDataFact]
    public void The_lightning_sounds_like_the_recording()
    {
        var original = Sounds(ReadAvi("s5_100_d12-blitz-2.avi"), 1.0, 1.35, 5);
        Assert.Equal(6, original.Count);
        var remake = Enumerable.Range(1, 10).SelectMany(s =>
        {
            var shot = PictureToneRig.Lightning((uint)(7919 * s));
            return shot.Of(ShotFrameKind.Bolt).SkipLast(1).Select(b => Tone(shot.Between(b.From + 1, b.To + 1)));
        }).ToList();

        Assert.All(original.Concat(remake), x => Assert.InRange(x.Length / Rate, 8.0, 8.6));
        AssertClose(original.Average(Level), remake.Average(Level), 0.03);
        AssertClose(original.Average(Pitch), remake.Average(Pitch), 0.15);

        static double[] Tone(ReadOnlySpan<short> samples) =>
            Doubles(samples[samples.IndexOfAnyExceptInRange((short)-300, (short)300)..(samples.LastIndexOfAnyExceptInRange((short)-300, (short)300) + 1)]);
    }

    /// <summary>
    /// O6:0D42: Random(500) + 1 Hz for each branch and step. The counter takes a tone at the end of a half period, so low tones
    /// last longer: 145 to 160 Hz in all five recordings, not the mean of the tones.
    /// </summary>
    [GameDataTheory]
    [InlineData("s16_04_cri-8d-gelaende.avi", 1.85, 3.0)]
    [InlineData("s5_42_c8-cri-4d.avi", 2.3, 3.5)]
    [InlineData("s5_44_c8-cri-8d.avi", 2.8, 4.3)]
    [InlineData("s5_46_c8-cri-20nd.avi", 2.5, 3.95)]
    [InlineData("s5_48_c8-cri-20d.avi", 1.17, 2.85)]
    public void A_cri_burns_like_the_recording(string name, double from, double to)
    {
        var original = Sounds(ReadAvi(name), from, to, 30).MaxBy(x => x.Length)!;
        Assert.InRange(Pitch(original), 140, 165);
        foreach (var x in Cris())
        {
            AssertClose(Pitch(original), Pitch(x), 0.2);
            AssertClose(Level(original), Level(x), 0.03);
            AssertClose(HighLevel(original), HighLevel(x), 0.2);
        }
    }

    [Fact]
    public void A_cri_burns_at_the_pitch_of_its_half_periods()
    {
        Assert.All(Cris(), x => Assert.InRange(Pitch(x), 125, 175));
    }

    private static List<double[]> Cris()
    {
        var sounds = new List<double[]>();
        foreach (var weapon in (int[])[6, 8, 9, 10])
        {
            for (var s = 1; s <= 3; s++)
            {
                var shot = PictureToneRig.Fire((uint)(7919 * s), weapon, 75, 200);
                var steps = shot.Of(ShotFrameKind.Cri);
                if (steps.Count > 0 && steps[^1].To - steps[0].From > 400)
                    sounds.Add(Doubles(shot.Between(steps[0].From + 5, steps[^1].To - 5)));
            }
        }

        Assert.True(sounds.Count >= 8, $"{sounds.Count} CRIs");
        return sounds;
    }

    /// <summary>
    /// O6:0305: a tone of 500 to 999 Hz for each ring of a large explosion; it was the last one for all of them. In s7_38 and
    /// s7_46 (radius 30) the half periods of the 56 ms before the first palette step spread by 26 and 29 %.
    /// </summary>
    [Theory]
    [InlineData(3, 30, 49.5)]
    [InlineData(4, 60, 180)]
    public void The_rings_of_a_large_explosion_have_a_tone_each(int weapon, int radius, double ms)
    {
        int early = 0, late = 0;
        for (var s = 1; s <= 5; s++)
        {
            var shot = PictureToneRig.Fire((uint)(7919 * s), weapon, 75, 200);
            var rings = shot.Of(ShotFrameKind.Explosion)[0];
            Assert.Equal(radius, rings.Frame.Size);
            Assert.Equal(ms, rings.To - rings.From, 0.01);
            var x = Doubles(shot.Between(rings.From + 1, rings.To - 1));
            Assert.InRange(Pitch(x), 500, 1000);
            Assert.InRange(Jitter(x), 0.1, 0.45);
            early += Changes(x[..(x.Length / 2)]);
            late += Changes(x[(x.Length / 2)..]);
        }

        // A large ring takes longer than a small one.
        Assert.True(early > 1.3 * late, $"{early} and {late} tones");

        static int Changes(double[] x) => Halves(x) is var h ? h.Zip(h.Skip(1)).Count(p => Math.Abs(p.First / p.Second - 1) > 0.04) : 0;
    }

    [GameDataTheory]
    [InlineData("s7_38_b-r2-schuss1.avi", 1.3142)]
    [InlineData("s7_46_b-r2-schuss3-tod.avi", 1.3047)]
    public void The_rings_of_the_recording_have_a_tone_each(string name, double from)
    {
        var x = ReadAvi(name)[(int)(from * 44100)..(int)((from + 0.056) * 44100)];
        Assert.InRange(Pitch(x), 500, 1000);
        Assert.InRange(Jitter(x), 0.1, 0.45);
    }

    /// <summary>The rings of the smaller explosions (14 ms at most) are heard as before: one tone.</summary>
    [Fact]
    public void The_rings_of_a_small_explosion_keep_their_tone()
    {
        var shot = PictureToneRig.Fire(7919, 2, 75, 200);
        var rings = shot.Of(ShotFrameKind.Explosion)[0];
        Assert.Equal(15, rings.Frame.Size);
        var levels = shot.Between(rings.From + 1, rings.To - 1).ToArray().Distinct().Order();
        Assert.Equal([-6000, 6000], levels.Select(v => (int)v));
    }

    /// <summary>
    /// O4:24C5: each part of a MIRV gives its flight tone in turn, so several parts sound rough (s7_04 from 5.19 s on: 28 %);
    /// it was the tone of the last part alone. One shell keeps its steady tone.
    /// </summary>
    [Fact]
    public void The_parts_of_a_mirv_sound_in_turn()
    {
        var pictures = 0;
        for (var s = 1; s <= 5; s++)
        {
            var shot = PictureToneRig.Fire((uint)(7919 * s), 7, 60, 300, fly: true);
            var flights = shot.Of(ShotFrameKind.Flight);
            var alone = flights.TakeWhile(f => f.Frame.Size == 0).ToList();
            Assert.InRange(Jitter(Doubles(shot.Between(alone[10].From, alone[15].To))), 0, 0.05);
            // From the tenth picture after the split on the parts are far enough from each other.
            var together = flights.Skip(alone.Count + 10).TakeWhile(f => f.Frame.Size > 0).ToList();
            pictures += together.Count;
            foreach (var part in together.Chunk(4).Where(c => c.Length == 4 && c[^1].To - c[0].From < 61))   // no explosion between
                Assert.InRange(Jitter(Doubles(shot.Between(part[0].From, part[^1].To))), 0.06, 0.6);

            Assert.InRange(shot.Pictures[^1].To - shot.Samples.Length / Rate, -0.1, 1.1);
        }

        Assert.True(pictures > 20, $"{pictures} pictures");
    }

    /// <summary>
    /// Death picture 5 (2000 to 12000 Hz and back) and the Sonic Blaster against recordings: level and overtones at the
    /// same time and pitch. As square waves the tones of 9 kHz were 7 dB too loud.
    /// </summary>
    [GameDataFact]
    public void High_tones_have_the_level_of_the_recording()
    {
        var original = Sounds(ReadAvi("s7_32_b-r1-schuss3-tod.avi"), 1.5, 3.4).MaxBy(x => x.Length)!;
        var shot = PictureToneRig.Deaths(5, 1).Single();
        var steps = shot.Of(ShotFrameKind.Palette).TakeLast(202).ToList();
        var remake = Doubles(shot.Between(steps[0].From, steps[^1].To));
        Assert.InRange(original.Length / Rate, 1600, 1650);
        Assert.InRange(remake.Length / Rate, 1600, 1650);
        for (var at = 0.05; at < 0.95; at += 0.05)
            AssertClose(Level(At(original, at)), Level(At(remake, at)), 0.08);

        var sonic = Sounds(ReadAvi("s5_63_c8-sonic.avi"), 2.1, 3.9).MaxBy(x => x.Length)!;
        shot = PictureToneRig.Fire(7919, 12, 75, 200);
        steps = shot.Of(ShotFrameKind.Palette);
        remake = Doubles(shot.Between(steps[0].From + 1, steps[^1].To - 1));
        AssertClose(Level(sonic), Level(remake), 0.03);
        AssertClose(HighLevel(sonic), HighLevel(remake), 0.1);

        static double[] At(double[] x, double share) => x.AsSpan((int)(share * x.Length), 882).ToArray();
    }
}
