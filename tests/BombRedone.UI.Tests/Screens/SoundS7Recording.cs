using System.Globalization;
using BombRedone.Core.Sound;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>A tone found in a recording: time of the first and last rising edge (s), frequency and number of periods.</summary>
internal readonly record struct FoundTone(double Start, double End, double Hz, int Periods)
{
    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Start * 1000:F1} ms {Hz:F1} Hz ×{Periods}");
}

/// <summary>
/// One stretch the PC speaker sounds with one PIT divisor in a command sequence of Core: <see cref="Ms"/> is the sum of the
/// delays while it sounds (0 for tones without delay, e.g. the flight tone and the rings of an explosion);
/// <see cref="AfterSilence"/> marks a stretch that starts after NoSound (or as the first one).
/// </summary>
internal readonly record struct ExpectedTone(int Divisor, int Ms, bool AfterSilence = false)
{
    /// <summary>[ORIGINAL] Crt.Sound 11F8:02C7: the speaker sounds at 1193181 / (1234DDh div Hz).</summary>
    public double Hz => (double)SoundS7Recording.PitClock / Divisor;

    /// <summary>Periods the delays alone give (the computing time of the original comes on top).</summary>
    public double Periods => Ms * Hz / 1000;
}

/// <summary>
/// The sound check of DOSBox session 7, block A (spur abgleich-s7, part 2; docs/analyse/ton.md "Gegenprobe"): reads a
/// recording of the original (WAV of DOSBox, <c>ton/runde-1</c> of the reference repository) and compares the order and
/// frequency of its tones with a command sequence of Core. Same method as <c>tools/reverse-engineering/ton_wav.py</c>
/// (spur ton, part 5): running mean of 20 ms against DC, hysteresis of ±25 % of the peak against noise, rising edges,
/// periods grouped into tones within a tolerance; here additionally the tones without delay of Core are expected (their
/// length is the computing time of the original, so they may be missing but never out of order). Recordings are never
/// committed (AGENTS.md 2.1).
/// </summary>
internal static class SoundS7Recording
{
    public const int PitClock = 0x1234DD;

    /// <summary>Above the gap of the lowest tone (Crt.Sound changes nothing for Hz ≤ 18).</summary>
    private const double MaxGap = 1.0 / 18;

    /// <summary>
    /// The recording <paramref name="name"/>: BOMB_TON, then ton/runde-1 of the reference checkout the resolved gamedata lies
    /// in (original/gamedata there, so two levels up; like the saved games next to it, LoadResumePictureTests.StandPath),
    /// then ~/referenz/ton/runde-1.
    /// </summary>
    public static string Path(string name)
    {
        var gamedata = new DirectoryInfo(TestGameData.Load().RootDirectory);
        var resolved = gamedata.ResolveLinkTarget(returnFinalTarget: true) as DirectoryInfo ?? gamedata;
        var candidates = new List<string?>
        {
            Environment.GetEnvironmentVariable("BOMB_TON"),
            resolved.Parent?.Parent is { } checkout ? System.IO.Path.Combine(checkout.FullName, "ton", "runde-1") : null,
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "referenz", "ton", "runde-1"),
        };
        foreach (var dir in candidates)
        {
            if (dir is not null && File.Exists(System.IO.Path.Combine(dir, name)))
                return System.IO.Path.Combine(dir, name);
        }

        throw new InvalidOperationException(
            $"{name} not found (BOMB_TON, ton/runde-1 of the reference checkout of the gamedata, ~/referenz/ton/runde-1). " +
            "Load it with tools/claude/fetch-reference.sh ton.");
    }

    /// <summary>Samples (channels mixed) and sample rate of a PCM WAV file with 8 or 16 bits.</summary>
    public static (double[] Samples, int Rate) ReadWav(string path)
    {
        var data = File.ReadAllBytes(path);
        Assert.Equal("RIFF", System.Text.Encoding.ASCII.GetString(data, 0, 4));
        Assert.Equal("WAVE", System.Text.Encoding.ASCII.GetString(data, 8, 4));
        int channels = 0, rate = 0, bits = 0;
        for (var p = 12; p + 8 <= data.Length;)
        {
            var id = System.Text.Encoding.ASCII.GetString(data, p, 4);
            var size = BitConverter.ToInt32(data, p + 4);
            if (id == "fmt ")
            {
                Assert.Equal(1, BitConverter.ToInt16(data, p + 8));
                channels = BitConverter.ToInt16(data, p + 10);
                rate = BitConverter.ToInt32(data, p + 12);
                bits = BitConverter.ToInt16(data, p + 22);
            }
            else if (id == "data")
            {
                Assert.True(channels > 0 && bits is 8 or 16, "fmt chunk missing or not 8/16 bit");
                var width = bits / 8;
                var frames = Math.Min(size, data.Length - p - 8) / (width * channels);
                var samples = new double[frames];
                for (var i = 0; i < frames; i++)
                {
                    double sum = 0;
                    for (var c = 0; c < channels; c++)
                    {
                        var at = p + 8 + (i * channels + c) * width;
                        sum += width == 2 ? BitConverter.ToInt16(data, at) : data[at] - 128;
                    }

                    samples[i] = sum / channels;
                }

                return (samples, rate);
            }

            p += 8 + size + (size & 1);
        }

        throw new InvalidDataException("No data chunk.");
    }

    /// <summary>Times (s) of the rising edges: running mean of 20 ms removed, hysteresis of ±25 % of the peak.</summary>
    public static List<double> RisingEdges(double[] samples, int rate)
    {
        var half = Math.Max(1, rate / 100);
        var prefix = new double[samples.Length + 1];
        for (var i = 0; i < samples.Length; i++)
            prefix[i + 1] = prefix[i] + samples[i];
        var centred = new double[samples.Length];
        double peak = 0;
        for (var i = 0; i < samples.Length; i++)
        {
            int a = Math.Max(0, i - half), b = Math.Min(samples.Length, i + half + 1);
            centred[i] = samples[i] - (prefix[b] - prefix[a]) / (b - a);
            peak = Math.Max(peak, Math.Abs(centred[i]));
        }

        var band = 0.25 * (peak == 0 ? 1 : peak);
        var edges = new List<double>();
        var state = 0;
        for (var i = 0; i < centred.Length; i++)
        {
            var v = centred[i];
            if (v > band && state != 1)
            {
                if (state == -1)
                {
                    var prev = centred[i - 1];
                    var frac = v != prev ? (band - prev) / (v - prev) : 0;
                    edges.Add((i - 1 + frac) / rate);
                }

                state = 1;
            }
            else if (v < -band)
            {
                state = -1;
            }
        }

        return edges;
    }

    /// <summary>
    /// The tones of a recording: a tone goes on while the mean of the next k periods (at least 4 ms, k ≥ 3) stays within
    /// <paramref name="tolerance"/> (plus one sample of quantisation) of its mean period; a gap over 1/18 s ends it.
    /// Neighbours of the same frequency are joined; tones under <paramref name="minPeriods"/> periods are dropped.
    /// </summary>
    public static List<FoundTone> Tones(string path, double tolerance = 0.03, int minPeriods = 3)
    {
        var (samples, rate) = ReadWav(path);
        var edges = RisingEdges(samples, rate);
        var periods = new double[Math.Max(0, edges.Count - 1)];
        for (var i = 0; i < periods.Length; i++)
            periods[i] = edges[i + 1] - edges[i];

        var raw = new List<(int A, int B)>();
        for (var i = 0; i < periods.Length;)
        {
            if (periods[i] > MaxGap)
            {
                i++;
                continue;
            }

            var start = i;
            var j = i + 1;
            while (j < periods.Length)
            {
                var mean = (edges[j] - edges[start]) / (j - start);
                var k = Math.Max(3, (int)Math.Ceiling(0.004 / mean));
                var end = Math.Min(periods.Length, j + k);
                var gap = false;
                double sum = 0;
                for (var q = j; q < end; q++)
                {
                    gap |= periods[q] > MaxGap;
                    sum += periods[q];
                }

                if (gap)
                    break;
                var n = end - j;
                var local = sum / n;
                var allowed = tolerance + 1.0 / (rate * mean * n) + 1.0 / (rate * mean * (j - start));
                if (Math.Abs(local - mean) > allowed * mean)
                    break;
                j++;
            }

            raw.Add((start, j));
            i = j;
        }

        double Hz(int a, int b) => (b - a) / (edges[b] - edges[a]);
        var joined = new List<(int A, int B)>();
        foreach (var (a, b) in raw)
        {
            if (b - a < 2)
                continue;
            if (joined.Count > 0 && joined[^1].B == a)
            {
                var last = joined[^1];
                var shorter = Math.Min(edges[b] - edges[a], edges[last.B] - edges[last.A]);
                var reference = Hz(last.A, last.B);
                if (Math.Abs(Hz(a, b) - reference) <= (tolerance + 1.0 / (rate * shorter)) * reference)
                {
                    joined[^1] = (last.A, b);
                    continue;
                }
            }

            joined.Add((a, b));
        }

        return [.. joined.Where(t => t.B - t.A >= minPeriods).Select(t => new FoundTone(edges[t.A], edges[t.B], Hz(t.A, t.B), t.B - t.A))];
    }

    /// <summary>
    /// The stretches of <paramref name="commands"/> in order, as <c>ton_wav.py erwartet</c> reads them: Sound(Hz) with
    /// Hz ≥ 19 sets the divisor 1234DDh div Hz (Hz ≤ 18 changes nothing, [ORIGINAL] 11F8:02C7), NoSound stops, a Delay
    /// counts for the tone that sounds. Equal divisors in a row form one stretch.
    /// </summary>
    public static List<ExpectedTone> Expected(IEnumerable<SoundCommand> commands)
    {
        var tones = new List<ExpectedTone>();
        int divisor = 0;
        var on = false;
        foreach (var c in commands)
        {
            switch (c.Kind)
            {
                case SoundCommandKind.Sound when c.Value > PitClock >> 16:
                    var d = PitClock / c.Value;
                    if (!on || d != divisor)
                        tones.Add(new ExpectedTone(d, 0, !on));
                    (divisor, on) = (d, true);
                    break;
                case SoundCommandKind.NoSound:
                    on = false;
                    break;
                case SoundCommandKind.Delay when on:
                    tones[^1] = tones[^1] with { Ms = tones[^1].Ms + c.Value };
                    break;
            }
        }

        return tones;
    }

    /// <summary>Outcome of <see cref="Compare"/>.</summary>
    /// <param name="Matched">For every found tone the index of its expected tone (−1: none).</param>
    /// <param name="Unexpected">Found tones of at least 2 · min periods that match no expected tone in order.</param>
    /// <param name="Missing">Expected tones whose delays alone give at least 2 · min periods and that were not found.</param>
    /// <param name="Last">The last expected tone a found tone matched or covered (−1: none).</param>
    public sealed record Result(int[] Matched, List<FoundTone> Unexpected, List<ExpectedTone> Missing, List<string> Lines,
        int Last)
    {
        public bool Ok => Unexpected.Count == 0 && Missing.Count == 0;

        public int Found => Matched.Count(m => m >= 0);
    }

    /// <summary>
    /// The found tones in order against the expected ones: each found tone must match (within <paramref name="tolerance"/>)
    /// an expected tone at or after the one the previous found tone matched – a slowly changing tone without delay (flight
    /// tone) gives one found tone over many expected ones. Short pieces (under 2 · <paramref name="minPeriods"/> periods)
    /// that match nothing lie where two tones meet. Expected tones with delays of at least 2 · <paramref name="minPeriods"/>
    /// periods must be found, unless their frequency lies between those of the two found tones around them (merged into
    /// one of them); tones without delay may be missing (their length in the original is unknown).
    /// </summary>
    public static Result Compare(IReadOnlyList<FoundTone> found, IReadOnlyList<ExpectedTone> expected,
        double tolerance = 0.03, int minPeriods = 3)
    {
        var matched = new int[found.Count];
        var unexpected = new List<FoundTone>();
        var missing = new List<ExpectedTone>();
        var lines = new List<string>();
        var covered = new bool[expected.Count];
        var at = 0;
        var last = -1;

        bool Match(ExpectedTone e, FoundTone f) => Math.Abs(f.Hz - e.Hz) <= tolerance * e.Hz;
        bool Within(double hz, double a, double b) =>
            hz >= Math.Min(a, b) * (1 - tolerance) && hz <= Math.Max(a, b) * (1 + tolerance);

        for (var k = 0; k < found.Count; k++)
        {
            var f = found[k];
            // The next stretch after the previous match first; the same one again only if no later one matches (one
            // stretch split into two found tones).
            var m = -1;
            for (var n = last < 0 ? 0 : at + 1; n < expected.Count; n++)
            {
                if (Match(expected[n], f))
                {
                    m = n;
                    break;
                }
            }

            if (m < 0 && last >= 0 && Match(expected[at], f))
                m = at;
            matched[k] = m;
            if (m < 0)
            {
                var piece = f.Periods < 2 * minPeriods;
                if (!piece)
                    unexpected.Add(f);
                lines.Add($"{f}\t{(piece ? "transition" : "UNEXPECTED")}");
                continue;
            }

            for (var n = at; n < m; n++)
            {
                // A tone between the matches of two neighbouring found tones whose frequency lies between theirs was
                // merged into one of them (a ramp of close tones, e.g. the laser charge).
                var between = k > 0 && matched[k - 1] >= 0 && !expected[n].AfterSilence
                    && Within(expected[n].Hz, found[k - 1].Hz, f.Hz);
                if (!covered[n] && !between && expected[n].Periods >= 2 * minPeriods)
                {
                    missing.Add(expected[n]);
                    lines.Add(string.Create(CultureInfo.InvariantCulture, $"-\t{expected[n].Hz:F1} Hz\tMISSING"));
                }
            }

            // The found tone also covers the stretches right after its match that follow without NoSound and lie within
            // twice the tolerance (its frequency is the mean of the stretches it merged: a flight tone over its apex,
            // the top of the laser charge).
            var end = m;
            while (end + 1 < expected.Count && !expected[end + 1].AfterSilence
                && Math.Abs(f.Hz - expected[end + 1].Hz) <= 2 * tolerance * expected[end + 1].Hz)
                end++;
            for (var n = m; n <= end; n++)
                covered[n] = true;
            last = Math.Max(last, end);
            lines.Add(string.Create(CultureInfo.InvariantCulture, $"{f}\t#{m}..{end} {expected[m].Hz:F1} Hz"));
            at = m;
        }

        for (var n = at; n < expected.Count; n++)
        {
            if (!covered[n] && expected[n].Periods >= 2 * minPeriods)
            {
                missing.Add(expected[n]);
                lines.Add(string.Create(CultureInfo.InvariantCulture, $"-\t{expected[n].Hz:F1} Hz\tMISSING"));
            }
        }

        return new Result(matched, unexpected, missing, lines, last);
    }

    /// <summary>
    /// The longest common prefix of command sequences of the same shot with different RandSeed: the part of the sound that
    /// does not depend on the random generator (launch, flight tone, laser charge).
    /// </summary>
    public static List<SoundCommand> CommonPrefix(IReadOnlyList<IReadOnlyList<SoundCommand>> runs)
    {
        var n = runs.Min(r => r.Count);
        var k = 0;
        while (k < n && runs.All(r => r[k] == runs[0][k]))
            k++;
        return [.. runs[0].Take(k)];
    }

    /// <summary>
    /// The found tones from <paramref name="first"/> on against <paramref name="prefix"/> as <see cref="Compare"/>, up to the
    /// first found tone that matches nothing (where the random part of the sound begins). Returns the result for the
    /// compared tones and whether they reached the last stretch of the prefix (its final tones within the tolerance of the
    /// last one: a flight tone ends with a few short sub-steps).
    /// </summary>
    public static (Result Result, bool ReachedEnd, int Compared) ComparePrefix(IReadOnlyList<FoundTone> found,
        IReadOnlyList<ExpectedTone> prefix, int first = 0, double tolerance = 0.03, int minPeriods = 3)
    {
        var part = new List<FoundTone>();
        var at = 0;
        for (var k = first; k < found.Count; k++)
        {
            var f = found[k];
            var m = -1;
            for (var n = at; n < prefix.Count; n++)
            {
                if (Math.Abs(f.Hz - prefix[n].Hz) <= tolerance * prefix[n].Hz)
                {
                    m = n;
                    break;
                }
            }

            if (m < 0 && f.Periods >= 2 * minPeriods)
                break;
            part.Add(f);
            if (m >= 0)
                at = m;
        }

        var result = Compare(part, prefix, tolerance, minPeriods);
        var last = prefix[^1].Hz;
        var group = prefix.Count - 1;
        while (group > 0 && Math.Abs(prefix[group - 1].Hz - last) <= tolerance * last)
            group--;
        var reached = result.Last >= group;
        return (result, reached, part.Count);
    }
}
