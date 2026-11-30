using System.Globalization;
using System.Reflection;
using System.Security.Cryptography;
using BombRedone.Core.Computer;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using static BombRedone.Core.Tests.Computer.ComputerProbeTests;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Planning of Lobber, Windless Wit and Wind Master against the probe computer_wurf.py plan (docs/analyse/computer.md
/// section 9): object, record, RandSeed and every drawing call with the screen before it.
/// </summary>
public sealed class ComputerWurfProbeTests
{
    public sealed record PlanCase(int Nr, int Kind, int Players, int Player, string Seed, int Wall, int Wind, string Records,
        string Log, string ObjectBefore, int Command, string Planned, string ObjectAfter, string RecordAfter,
        string RandSeed, int Randoms, int RandomReals, string Screen, string Buffer, string Draws)
    {
        public override string ToString() => Nr.ToString(CultureInfo.InvariantCulture);
    }

    public static TheoryData<PlanCase> LobberPlans => Cases(ComputerKind.Lobber);

    [Theory]
    [MemberData(nameof(LobberPlans))]
    public void Lobber_plans_like_the_original(PlanCase c) => PlanAndCompare(c);

    public static TheoryData<PlanCase> WindlessWitPlans => Cases(ComputerKind.WindlessWit);

    [Theory]
    [MemberData(nameof(WindlessWitPlans))]
    public void Windless_wit_plans_like_the_original(PlanCase c) => PlanAndCompare(c);

    public static TheoryData<PlanCase> WindMasterPlans => Cases(ComputerKind.WindMaster);

    [Theory]
    [MemberData(nameof(WindMasterPlans))]
    public void Wind_master_plans_like_the_original(PlanCase c) => PlanAndCompare(c);

    [Fact]
    public void The_windless_wit_and_wind_master_cases_cover_every_way_out()
    {
        foreach (var kind in new[] { ComputerKind.WindlessWit, ComputerKind.WindMaster })
        {
            var cases = ComputerWurfProbeData.Plans.Where(c => c.Kind == (int)kind).ToList();
            // One try, many tries, all 41 tries; weapon 11 and a weapon 1..4; the open plan without drawing.
            Assert.Contains(cases, c => c.Randoms == 2);
            Assert.Contains(cases, c => c.Randoms > 10);
            Assert.Contains(cases, c => c.Randoms == 42);
            Assert.Contains(cases, c => Weapon(c.ObjectAfter) == 11);
            Assert.Contains(cases, c => Weapon(c.ObjectAfter) == 4);
            Assert.Contains(cases, c => c.Draws == "-");
        }

        Assert.Contains(ComputerWurfProbeData.Plans, c => c.Kind == (int)ComputerKind.WindMaster && c.Wind != 0);
    }

    [Fact]
    public void The_lobber_cases_cover_every_shot_kind_and_weapon()
    {
        var lobber = ComputerWurfProbeData.Plans.Where(c => c.Kind == (int)ComputerKind.Lobber).ToList();
        // Shot 1 (Random:Real), 2, 3 and later; the reset of +5Eh; every weapon of the miss and the way down to 0.
        Assert.Contains(lobber, c => c.RandomReals == 1);
        Assert.Contains(lobber, c => c.Records.Contains("shots=2", StringComparison.Ordinal) && c.RecordAfter.EndsWith(";shots=1", StringComparison.Ordinal));
        Assert.Equal([0, 1, 2, 4, 11], lobber.Select(c => Weapon(c.ObjectAfter)).Distinct().Order());
        Assert.Contains(lobber, c => c.Draws.Contains("Circle", StringComparison.Ordinal));
        Assert.Contains(lobber, c => Power(c.Planned) > 10000);
    }

    internal static TheoryData<PlanCase> Cases(ComputerKind kind)
    {
        var data = new TheoryData<PlanCase>();
        foreach (var c in ComputerWurfProbeData.Plans.Where(c => c.Kind == (int)kind))
            data.Add(c);
        return data;
    }

    internal static void PlanAndCompare(PlanCase c)
    {
        var tanks = Tanks(c.Players);
        var log = new ShotLog(c.Players);
        for (var i = 1; i <= c.Players; i++)
            SetUp(tanks[i - 1], i);
        foreach (var (player, field, value) in Fields(c.Records))
            Set(tanks[player - 1], field, value);
        foreach (var (player, entry) in Entries(c.Log))
            Write(log, player, entry);

        var random = new TurboPascalRandom(0);
        var intelligence = Intelligence.Create((ComputerKind)c.Kind, c.Player, random);
        SetObject(intelligence, c.ObjectBefore);
        random.SetSeed(Seed(c.Seed));
        var context = new ComputerContext(tanks, (WallKind)c.Wall, random, log) { Wind = c.Wind };

        var command = intelligence.NextCommand(context);

        Assert.Equal(c.Command, (int)command);
        Assert.Equal(c.ObjectAfter, Text(intelligence));
        var self = tanks[c.Player - 1];
        Assert.Equal(c.RecordAfter, Record(self) + ";shots=" + self.Field5E.ToString(CultureInfo.InvariantCulture));
        Assert.Equal(c.RandSeed, random.Seed.ToString("X8", CultureInfo.InvariantCulture));
        Assert.Equal(Steps(Seed(c.Seed), c.Randoms + c.RandomReals), random.Seed);
        Replay(c, context.Drawings);
    }

    /// <summary>
    /// Replays the drawing calls on the patterns of the probe and compares each call and the screen before it, then the
    /// screen and the save buffer after the planning.
    /// </summary>
    private static void Replay(PlanCase c, IReadOnlyList<ComputerDrawing> drawings)
    {
        var expected = c.Draws == "-" ? [] : c.Draws.Split(' ');
        var canvas = new ComputerCanvas(ScreenPattern(), BufferPattern());
        Assert.Equal(expected.Length, drawings.Count);
        for (var k = 0; k < expected.Length; k++)
        {
            var (name, args, hash) = ParseDraw(expected[k]);
            Assert.Equal((k, name, args), (k, Name(drawings[k]), Args(drawings[k], args)));
            Assert.Equal((k, hash), (k, Sha(canvas.Screen)[..16]));
            canvas.Apply(drawings[k]);
        }

        Assert.Equal(c.Screen, Sha(canvas.Screen));
        if (c.Draws != "-")
            Assert.Equal(c.Buffer, Sha(canvas.Buffer));
    }

    private static string Name(ComputerDrawing d) => d.Kind switch
    {
        ComputerDrawingKind.SaveScreen or ComputerDrawingKind.RestoreScreen => "Move",
        ComputerDrawingKind.Ellipse => "Ellipse017D",
        ComputerDrawingKind.CopyEllipse => "Restore0687",
        _ => d.Kind.ToString(),
    };

    /// <summary>The arguments as the probe logs them (Move: source segment and offset, target, count).</summary>
    private static string Args(ComputerDrawing d, string probe) => d.Kind switch
    {
        ComputerDrawingKind.SaveScreen => string.Join(",", -24576, 0, Segment(probe, 2), 0, -1536),
        ComputerDrawingKind.RestoreScreen => string.Join(",", Segment(probe, 0), 0, -24576, 0, -1536),
        ComputerDrawingKind.SetColor => d.Color.ToString(CultureInfo.InvariantCulture),
        ComputerDrawingKind.Circle => string.Join(",", d.X1, d.Y1, d.X2),
        ComputerDrawingKind.Line => string.Join(",", d.X1, d.Y1, d.X2, d.Y2),
        ComputerDrawingKind.Ellipse => string.Join(",", d.X1, d.Y1, d.X2, d.Y2, d.Color),
        ComputerDrawingKind.CopyEllipse => string.Join(",", d.X1, d.Y1, d.X2, d.Y2, Segment(probe, 4), Segment(probe, 5)),
        _ => throw new ArgumentOutOfRangeException(nameof(d)),
    };

    /// <summary>The segment of the save buffer is a heap address of the probe, not part of the call.</summary>
    private static string Segment(string probe, int index) => probe.Split(',')[index];

    private static (string Name, string Args, string Hash) ParseDraw(string text)
    {
        var at = text.IndexOf('@', StringComparison.Ordinal);
        var open = text.IndexOf('(', StringComparison.Ordinal);
        var close = text.IndexOf(')', StringComparison.Ordinal);
        return (text[..at], text[(open + 1)..close], text[(close + 2)..]);
    }

    /// <summary>[ORIGINAL] computer_wurf.py pattern_screen: (7x + 13y) mod 256.</summary>
    internal static byte[] ScreenPattern() => Pattern((x, y) => 7 * x + 13 * y);

    /// <summary>[ORIGINAL] computer_wurf.py pattern_buffer: (3x + 5y + 128) mod 256.</summary>
    internal static byte[] BufferPattern() => Pattern((x, y) => 3 * x + 5 * y + 128);

    private static byte[] Pattern(Func<int, int, int> f)
    {
        var b = new byte[IndexBuffer.Size];
        for (var y = 0; y < IndexBuffer.Height; y++)
        {
            for (var x = 0; x < IndexBuffer.Width; x++)
                b[y * IndexBuffer.Width + x] = (byte)f(x, y);
        }

        return b;
    }

    internal static string Sha(byte[] b) => Convert.ToHexStringLower(SHA256.HashData(b));

    /// <summary>The records of computer_wurf.py run_plan before the fields of the case.</summary>
    private static void SetUp(PlayfieldTank t, int i)
    {
        SetInternal(t, nameof(t.X), 40 + 60 * (i - 1));
        SetInternal(t, nameof(t.Y), 150);
        SetInternal(t, nameof(t.Active), true);
        t.Team = i;
        SetInternal(t, nameof(t.Energy), 100);
        SetInternal(t, nameof(t.Field5E), 1);
        t.Weapon = 0;
        SetInternal(t, nameof(t.Angle), 45);
        SetInternal(t, nameof(t.Power), 300);
        SetInternal(t, nameof(t.Direction), 1);
        Array.Clear(t.Stock);
        t.Stock[0] = 99;
        t.Stock[1] = 30;
        t.Stock[11] = 5;
    }

    private static void Set(PlayfieldTank t, string field, int value)
    {
        if (field.StartsWith("stock", StringComparison.Ordinal))
        {
            t.Stock[int.Parse(field[5..], CultureInfo.InvariantCulture)] = value;
            return;
        }

        switch (field)
        {
            case "x": SetInternal(t, nameof(t.X), value); break;
            case "y": SetInternal(t, nameof(t.Y), value); break;
            case "alive": SetInternal(t, nameof(t.Active), value != 0); break;
            case "team": t.Team = value; break;
            case "energy": SetInternal(t, nameof(t.Energy), value); break;
            case "shots": SetInternal(t, nameof(t.Field5E), value); break;
            case "weapon": t.Weapon = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(field), field, "Field of the probe not mapped.");
        }
    }

    private static IEnumerable<(int Player, string Field, int Value)> Fields(string text)
    {
        if (text == "-")
            yield break;
        foreach (var part in text.Split(' '))
        {
            var colon = part.IndexOf(':', StringComparison.Ordinal);
            var eq = part.IndexOf('=', StringComparison.Ordinal);
            yield return (int.Parse(part[..colon], CultureInfo.InvariantCulture), part[(colon + 1)..eq],
                int.Parse(part[(eq + 1)..], CultureInfo.InvariantCulture));
        }
    }

    private static IEnumerable<(int Player, int[] Entry)> Entries(string text)
    {
        if (text == "-")
            yield break;
        foreach (var part in text.Split(' '))
        {
            var colon = part.IndexOf(':', StringComparison.Ordinal);
            var player = int.Parse(part[..colon], CultureInfo.InvariantCulture);
            foreach (var e in part[(colon + 1)..].Split('|'))
                yield return (player, e.Split(',').Select(v => int.Parse(v, CultureInfo.InvariantCulture)).ToArray());
        }
    }

    /// <summary>Entry (index, angle, power, x, impact x, impact y) of the probe: words +0, +2, +4, +6, +8.</summary>
    private static void Write(ShotLog log, int player, int[] e) =>
        typeof(ShotLog).GetMethod("Write", BindingFlags.NonPublic | BindingFlags.Instance)!
            .Invoke(log, [player, e[0], e[1], e[2], e[3], e[4], e[5]]);

    private static int Weapon(string obj) => int.Parse(obj.Split(',')[5], CultureInfo.InvariantCulture);

    private static int Power(string obj) => int.Parse(obj.Split(',')[2], CultureInfo.InvariantCulture);
}
