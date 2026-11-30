using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>Synthetic tests of the intelligence object (no original data).</summary>
public sealed class IntelligenceTests
{
    [Fact]
    public void Kinds_of_Welle_2_are_created_but_do_not_plan_yet()
    {
        var random = new TurboPascalRandom(0x12345678);
        var tanks = ComputerProbeTests.Tanks(2);
        Assert.IsType<Lobber>(Intelligence.Create(ComputerKind.Lobber, 1, random));
        Assert.IsType<WindlessWit>(Intelligence.Create(ComputerKind.WindlessWit, 1, random));
        Assert.IsType<WindMaster>(Intelligence.Create(ComputerKind.WindMaster, 1, random));
        foreach (var kind in new[] { ComputerKind.Rifleman, ComputerKind.LobAndShoot, ComputerKind.Twanger })
        {
            var i = Intelligence.Create(kind, 1, random);
            Assert.Equal(kind, i.Kind);
            var e = Assert.Throws<NotSupportedException>(() =>
                i.NextCommand(new ComputerContext(tanks, WallKind.None, random)));
            Assert.Contains("Welle 2", e.Message, StringComparison.Ordinal);
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => Intelligence.Create(0, 1, random));
        Assert.Throws<ArgumentOutOfRangeException>(() => Intelligence.Create((ComputerKind)8, 1, random));
    }

    [Fact]
    public void Execute_without_any_stock_reports_the_endless_loop_of_the_original()
    {
        var tanks = ComputerProbeTests.Tanks(1);
        var mr = new MrStupid(1, new TurboPascalRandom(0)) { PlanWeapon = 3 };
        Assert.Throws<InvalidOperationException>(() => mr.Execute(tanks[0]));
    }

    [Fact]
    public void A_whole_plan_ends_with_fire_after_the_steps_of_the_turn()
    {
        // The turn applies each command (O7:040C); 01D0 makes the power steps of 100 and 10 on the record itself.
        var tanks = ComputerProbeTests.Tanks(2);
        ComputerProbeTests.SetRecord(tanks[1], "75,200,-1,100,1;100,30,0,0,0,0,0,0,0,0,0,100,0,0,0,0,0,0");
        var random = new TurboPascalRandom(0xFE45D765);
        var mr = new MrStupid(2, new TurboPascalRandom(0));
        var context = new ComputerContext(tanks, WallKind.None, random);
        var commands = new List<TurnCommand>();
        TurnCommand c;
        do
        {
            c = mr.NextCommand(context);
            commands.Add(c);
            Apply(tanks[1], c);
        }
        while (c != TurnCommand.Fire && commands.Count < 1000);

        // Probe computer.py zug, case 0: 3x6,1x50,5 – power 200 -> 167 in steps of 10 and 1, angle 75 -> 25.
        Assert.Equal(Enumerable.Repeat(TurnCommand.PowerDown, 6).Concat(Enumerable.Repeat(TurnCommand.AnglePlus, 50))
            .Append(TurnCommand.Fire), commands);
        Assert.Equal((25, 167), (tanks[1].Angle, tanks[1].Power));
        Assert.False(mr.Planned);
        Assert.Equal(0x655B54E3u, random.Seed);
    }

    [Fact]
    public void The_helper_draws_its_init_plans_on_a_copy_and_the_owner_executes_the_copied_plan()
    {
        var tanks = ComputerProbeTests.Tanks(4);
        ComputerProbeTests.SetRecord(tanks[0], "45,300,1,100,0;99,30,0,0,0,0,0,0,0,0,0,5,0,0,0,0,0,0");
        var owner = Intelligence.Create(ComputerKind.LobAndShoot, 1, new TurboPascalRandom(0));
        owner.Decision = 2;
        owner.Target = 3;

        var random = new TurboPascalRandom(0x00000014);
        var command = owner.PlanWithHelper(ComputerKind.MrStupid, new ComputerContext(tanks, WallKind.None, random));

        // The same plan made directly after the two Random(4) of the helper's init (seed 14h: 3, then 4).
        var expectedRandom = new TurboPascalRandom(0x00000014);
        Assert.Equal(2, expectedRandom.Next(4));
        Assert.Equal(3, expectedRandom.Next(4));
        var direct = new MrStupid(1, new TurboPascalRandom(0));
        var reference = ComputerProbeTests.Tanks(4);
        ComputerProbeTests.SetRecord(reference[0], "45,300,1,100,0;99,30,0,0,0,0,0,0,0,0,0,5,0,0,0,0,0,0");
        direct.NextCommand(new ComputerContext(reference, WallKind.None, expectedRandom));

        Assert.Equal(expectedRandom.Seed, random.Seed);
        // Kind, decision and target travel into the helper and back unchanged; the plan comes from the helper.
        Assert.Equal(ComputerKind.LobAndShoot, owner.Kind);
        Assert.Equal((2, 3), (owner.Decision, owner.Target));
        Assert.Equal((direct.PlanAngle, direct.PlanDirection, direct.PlanWeapon, direct.PlanPower, direct.Planned),
            (owner.PlanAngle, owner.PlanDirection, owner.PlanWeapon, owner.PlanPower, owner.Planned));
        // The helper's 01D0 already stepped the record (weapon 0 -> plan 1: command 8, no power step), the owner's
        // 01D0 runs again on the same record.
        Assert.Equal(TurnCommand.NextWeapon, command);

        // With a plan open no helper is made and no Random is drawn.
        var seed = random.Seed;
        owner.PlanWithHelper(ComputerKind.MrStupid, new ComputerContext(tanks, WallKind.None, random));
        Assert.Equal(seed, random.Seed);
    }

    [Fact]
    public void The_helper_copy_can_step_the_power_twice_in_one_call()
    {
        // Helper and owner each run 01D0 on the same record: two power steps of 100 in the first call.
        var tanks = ComputerProbeTests.Tanks(2);
        ComputerProbeTests.SetRecord(tanks[0], "45,800,1,100,1;99,30,0,0,0,0,0,0,0,0,0,5,0,0,0,0,0,0");
        var owner = Intelligence.Create(ComputerKind.LobAndShoot, 1, new TurboPascalRandom(0));
        var random = new TurboPascalRandom(0x12345678);
        var command = owner.PlanWithHelper(ComputerKind.MrStupid, new ComputerContext(tanks, WallKind.None, random));
        Assert.InRange(owner.PlanPower, 20, 319);
        Assert.Equal(TurnCommand.PowerDown, command);
        Assert.Equal(800 - 99 - 99, tanks[0].Power);
    }

    private static void Apply(PlayfieldTank t, TurnCommand c)
    {
        switch (c)
        {
            case TurnCommand.AnglePlus: ComputerProbeTests.SetInternal(t, nameof(t.Angle), t.Angle + t.Direction); break;
            case TurnCommand.AngleMinus: ComputerProbeTests.SetInternal(t, nameof(t.Angle), t.Angle - t.Direction); break;
            case TurnCommand.PowerDown: ComputerProbeTests.SetInternal(t, nameof(t.Power), t.Power - 1); break;
            case TurnCommand.PowerUp: ComputerProbeTests.SetInternal(t, nameof(t.Power), t.Power + 1); break;
        }
    }
}
