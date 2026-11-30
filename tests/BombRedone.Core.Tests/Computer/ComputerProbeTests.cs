using System.Globalization;
using System.Reflection;
using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// The common part of the computer players and Mr. Stupid against the original code run in the probe
/// (docs/analyse/computer.md): the init of every kind (O2:0078 with U129:0000), the command routine U129:01D0 and the
/// planning of Mr. Stupid U129:0578. Expected values from <c>python3 -I tools/reverse-engineering/computer.py</c>
/// <c>init</c>, <c>befehl</c>, <c>plan</c> (ComputerProbeData.cs).
/// </summary>
public sealed class ComputerProbeTests
{
    public sealed record InitCase(int Nr, int Kind, string Seed, string Object, string RandSeed, int Randoms)
    {
        public override string ToString() => $"init {Nr}";
    }

    public sealed record CommandCase(int Nr, string ObjectBefore, string RecordBefore, int Command, string ObjectAfter,
        string RecordAfter)
    {
        public override string ToString() => $"command {Nr}";
    }

    public sealed record PlanCase(int Nr, string Seed, int Players, int Walls, int Player, string RecordBefore,
        int Command, string ObjectAfter, int PowerAfter, string RandSeed, int Randoms)
    {
        public override string ToString() => $"plan {Nr}";
    }

    public static TheoryData<InitCase> Inits => Data(ComputerProbeData.Inits);

    public static TheoryData<CommandCase> Commands => Data(ComputerProbeData.Commands);

    public static TheoryData<PlanCase> Plans => Data(ComputerProbeData.Plans);

    private static TheoryData<T> Data<T>(IEnumerable<T> cases)
    {
        var data = new TheoryData<T>();
        foreach (var c in cases)
            data.Add(c);
        return data;
    }

    [Theory]
    [MemberData(nameof(Inits))]
    public void Init_draws_the_decision_like_the_original(InitCase c)
    {
        var random = new TurboPascalRandom(Seed(c.Seed));
        var intelligence = Intelligence.Create((ComputerKind)c.Kind, 3, random);

        Assert.Equal(c.Object, Text(intelligence));
        Assert.Equal(c.RandSeed, random.Seed.ToString("X8", CultureInfo.InvariantCulture));
        Assert.Equal(Steps(Seed(c.Seed), c.Randoms), random.Seed);
    }

    [Theory]
    [MemberData(nameof(Commands))]
    public void Command_routine_01D0_matches_the_original(CommandCase c)
    {
        var tanks = Tanks(2);
        SetRecord(tanks[0], c.RecordBefore);
        var mr = new MrStupid(1, new TurboPascalRandom(0));
        SetObject(mr, c.ObjectBefore);

        var command = mr.Execute(tanks[0]);

        Assert.Equal(c.Command, (int)command);
        Assert.Equal(c.ObjectAfter, Text(mr));
        Assert.Equal(c.RecordAfter, Record(tanks[0]));
    }

    [Theory]
    [MemberData(nameof(Plans))]
    public void Mr_Stupid_plans_like_the_original(PlanCase c)
    {
        var tanks = Tanks(c.Players);
        SetRecord(tanks[c.Player - 1], c.RecordBefore);
        var random = new TurboPascalRandom(0);
        var mr = new MrStupid(c.Player, random);
        random.SetSeed(Seed(c.Seed));

        var command = mr.NextCommand(new ComputerContext(tanks, (WallKind)c.Walls, random));

        Assert.Equal(c.Command, (int)command);
        Assert.Equal(c.ObjectAfter, Text(mr));
        Assert.Equal(c.PowerAfter, tanks[c.Player - 1].Power);
        Assert.Equal(c.RandSeed, random.Seed.ToString("X8", CultureInfo.InvariantCulture));
        Assert.Equal(Steps(Seed(c.Seed), c.Randoms), random.Seed);
    }

    [Fact]
    public void The_probe_data_cover_every_kind_every_command_and_every_wall()
    {
        Assert.Equal(Enumerable.Range(1, 7), ComputerProbeData.Inits.Select(c => c.Kind).Distinct().Order());
        // U129:01D0 returns 1..6 and 8, never 7 (previous weapon) or 9/10 (Herb/Vick).
        Assert.Equal([1, 2, 3, 4, 5, 6, 8], ComputerProbeData.Commands.Select(c => c.Command).Distinct().Order());
        Assert.Equal(Enumerable.Range(0, 6), ComputerProbeData.Plans.Select(c => c.Walls).Distinct().Order());
        Assert.Contains(ComputerProbeData.Inits, c => c.Randoms > 1);
    }

    internal static uint Seed(string hex) => uint.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

    /// <summary>RandSeed after <paramref name="n"/> calls of Random (one step each).</summary>
    internal static uint Steps(uint seed, int n)
    {
        var r = new TurboPascalRandom(seed);
        for (var i = 0; i < n; i++)
            r.Next(2);
        return r.Seed;
    }

    /// <summary>Object fields as computer.py obj_text: kind,plan,power,angle,dir,weapon,0B,target,decision,player.</summary>
    internal static string Text(Intelligence i) => string.Create(CultureInfo.InvariantCulture,
        $"{(int)i.Kind},{(i.Planned ? 1 : 0)},{i.PlanPower},{i.PlanAngle},{i.PlanDirection},{i.PlanWeapon},{i.Field0B},"
        + $"{i.Target},{i.Decision},{i.Player}");

    internal static void SetObject(Intelligence i, string text)
    {
        var v = text.Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        i.Kind = (ComputerKind)v[0];
        i.Planned = v[1] != 0;
        i.PlanPower = v[2];
        i.PlanAngle = v[3];
        i.PlanDirection = v[4];
        i.PlanWeapon = v[5];
        i.Field0B = v[6];
        i.Target = v[7];
        i.Decision = v[8];
        i.Player = v[9];
    }

    /// <summary>Record fields as computer.py record_text: angle,power,dir,energy,weapon;stocks 0..17.</summary>
    internal static string Record(PlayfieldTank t) => string.Create(CultureInfo.InvariantCulture,
        $"{t.Angle},{t.Power},{t.Direction},{t.Energy},{t.Weapon};{string.Join(",", t.Stock)}");

    internal static void SetRecord(PlayfieldTank t, string text)
    {
        var parts = text.Split(';');
        var v = parts[0].Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        SetInternal(t, nameof(t.Angle), v[0]);
        SetInternal(t, nameof(t.Power), v[1]);
        SetInternal(t, nameof(t.Direction), v[2]);
        SetInternal(t, nameof(t.Energy), v[3]);
        t.Weapon = v[4];
        var stocks = parts[1].Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        stocks.CopyTo(t.Stock, 0);
    }

    /// <summary>Records 1..n (the constructor is internal: records come from the playfield set-up in the game).</summary>
    internal static List<PlayfieldTank> Tanks(int n)
    {
        var ctor = typeof(PlayfieldTank).GetConstructor(BindingFlags.NonPublic | BindingFlags.Instance, [typeof(int)])!;
        return Enumerable.Range(1, n).Select(i => (PlayfieldTank)ctor.Invoke([i])).ToList();
    }

    internal static void SetInternal(PlayfieldTank tank, string property, object value) =>
        typeof(PlayfieldTank).GetProperty(property, BindingFlags.Public | BindingFlags.Instance)!
            .GetSetMethod(nonPublic: true)!.Invoke(tank, [value]);
}
