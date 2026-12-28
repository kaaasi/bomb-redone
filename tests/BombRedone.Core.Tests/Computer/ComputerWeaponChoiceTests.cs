using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Tests.Turn;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// A computer whose choice of a weapon finds nothing usable takes one it still has (#484, decision R9-D7): the original turns
/// for ever or searches for ever there. Synthetic, no original data.
/// </summary>
public sealed class ComputerWeaponChoiceTests
{
    private const int Laser = TurnPlayer.Laser;
    private const int Battles = 10;
    private const int Turns = 8;
    private const int MaxWaits = 20_000;

    /// <summary>
    /// Rounds in which player 1 has nothing but the given stock at each of his turns: every turn ends with a shot of
    /// <paramref name="weapon"/>. Nobody dies, so the Lobber gets to the shots that follow from his impacts.
    /// </summary>
    [Theory]
    [InlineData(ComputerKind.Rifleman, WallKind.Elastic, 2, 5, 50)]
    [InlineData(ComputerKind.Rifleman, WallKind.None, 4, 1, 1)]
    [InlineData(ComputerKind.Rifleman, WallKind.None, 3, 1, 100)]
    [InlineData(ComputerKind.Twanger, WallKind.Elastic, 2, 5, 50)]
    [InlineData(ComputerKind.Twanger, WallKind.None, 2, 5, 50)]
    [InlineData(ComputerKind.Lobber, WallKind.None, 4, 1, 0)]
    [InlineData(ComputerKind.Lobber, WallKind.None, 3, 2, 0)]
    [InlineData(ComputerKind.Lobber, WallKind.None, 4, 1, 50)]
    [InlineData(ComputerKind.Lobber, WallKind.None, 12, 1, 0)]
    [InlineData(ComputerKind.Lobber, WallKind.None, 6, 1, 100)]
    [InlineData(ComputerKind.LobAndShoot, WallKind.None, 4, 1, 0)]
    [InlineData(ComputerKind.LobAndShoot, WallKind.Elastic, 4, 1, 50)]
    public void The_only_weapon_left_is_shot(ComputerKind kind, WallKind wall, int weapon, int stock, int laser) =>
        TurnWithoutWeaponTests.WithTimeLimit(() =>
        {
            for (uint battle = 1; battle <= Battles; battle++)
                PlayRound(battle, kind, wall, weapon, stock, laser);
        });

    private static void PlayRound(uint battle, ComputerKind kind, WallKind wall, int weapon, int stock, int laser)
    {
        var random = new TurboPascalRandom(battle * 0x9E3779B1);
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, (int)wall, 0, 0xFFFF, 2, false), random);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
        {
            p.SetDefaultStocks();
            p.Computer = Intelligence.Create(p.Number == 1 ? kind : ComputerKind.MrStupid, p.Number, random);
        }

        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(), null, random);
        var play = new RoundPlay(field, players, session, new RoundSettings(10, 0, 75, true), random, new StartPlayer(1, 1));
        var turns = 0;
        var tank = players[0].Tank;
        Stock();
        foreach (var point in play.Play(p =>
        {
            var waits = 0;
            foreach (var _ in session.Play(p.Number, PlayerControl.Computer))
                Assert.True(++waits < MaxWaits, $"Battle {battle}: the turn never ends.");
            Assert.Equal(TurnCommand.Fire, session.Commands[^1]);
            if (p.Number == 1)
                Assert.Equal((weapon, stock, laser), (tank.Weapon, tank.Stock[weapon], tank.Stock[Laser]));
            return turns++ < Turns ? new TurnOutcome() : null;
        }))
        {
            // The shot has used the weapon up and hurt somebody.
            if (point.Kind != RoundPointKind.AfterShot)
                continue;
            Stock();
            foreach (var p in players)
                ComputerProbeTests.SetInternal(p.Tank, nameof(PlayfieldTank.Energy), 100);
        }

        Assert.Equal(Turns + 1, turns);

        void Stock()
        {
            Array.Clear(tank.Stock);
            tank.Stock[Laser] = laser;
            tank.Stock[weapon] = stock;
        }
    }

    /// <summary>The search of U129:01D0 goes down from the plan and passes over the laser only while it has at most 100.</summary>
    [Theory]
    [InlineData(1, 100, 4)]
    [InlineData(1, 1, 4)]
    [InlineData(1, 101, Laser)]
    [InlineData(4, 100, 4)]
    [InlineData(2, 100, 2)]
    [InlineData(Laser, 100, 4)]
    public void The_search_of_the_command_passes_over_the_rest_of_the_laser(int plan, int laser, int expected)
    {
        var tank = Tank((2, 1), (4, 1), (Laser, laser));
        tank.Weapon = 1;
        var computer = new MrStupid(1, new TurboPascalRandom(0)) { PlanWeapon = plan };
        computer.Execute(tank);
        Assert.Equal(expected, computer.PlanWeapon);
    }

    /// <summary>[ORIGINAL] The laser that is the weapon already stays (probe computer.py befehl, case 28).</summary>
    [Fact]
    public void The_chosen_laser_stays()
    {
        var tank = Tank((2, 1), (Laser, 50));
        tank.Weapon = Laser;
        var computer = new MrStupid(1, new TurboPascalRandom(0)) { PlanWeapon = Laser };
        computer.Execute(tank);
        Assert.Equal(Laser, computer.PlanWeapon);
    }

    /// <summary>
    /// The Lobber with an impact on the target plans weapon 1. [ORIGINAL] 1 → 11 → 0 come first; [APPROX] then 12 down to 2.
    /// </summary>
    [Theory]
    [InlineData(1, 1, 2, 4, 12)]
    [InlineData(11, 11, 12, 2)]
    [InlineData(0, 0, 12, 10, 2)]
    [InlineData(12, 12, 10, 2)]
    [InlineData(10, 10, 4, 13)]
    [InlineData(4, 4, 3, 2)]
    [InlineData(3, 3, 2, 17)]
    [InlineData(2, 2)]
    public void The_lobber_takes_a_weapon_it_still_has(int expected, params int[] weapons)
    {
        foreach (var laser in (int[])[0, 100])
            Assert.Equal(expected, LobberPlan(Tank([.. weapons.Select(w => (w, 1)), (Laser, laser)])));
    }

    [Fact]
    public void The_lobber_takes_a_usable_laser() => Assert.Equal(Laser, LobberPlan(Tank((4, 1), (Laser, 101))));

    /// <summary>Computers do not buy the weapons 13 to 17: with nothing else the search still ends with an error.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Weapons_13_to_17_are_not_searched(int laser)
    {
        var tank = Tank((13, 1), (14, 1), (15, 1), (16, 1), (17, 1), (Laser, laser));
        TurnWithoutWeaponTests.WithTimeLimit(() =>
        {
            Assert.Throws<InvalidOperationException>(() => LobberPlan(tank));
            Assert.Throws<InvalidOperationException>(() => new MrStupid(1, new TurboPascalRandom(0)) { PlanWeapon = 1 }.Execute(tank));
        });
    }

    private static PlayfieldTank Tank(params (int Weapon, int Stock)[] stocks)
    {
        var tank = ComputerProbeTests.Tanks(1)[0];
        ComputerProbeTests.SetInternal(tank, nameof(PlayfieldTank.Energy), 100);
        foreach (var (weapon, stock) in stocks)
            tank.Stock[weapon] = stock;
        return tank;
    }

    /// <summary>The weapon a Lobber plans for its third shot; the empty shot log puts the impacts on the target.</summary>
    private static int LobberPlan(PlayfieldTank own)
    {
        var target = ComputerProbeTests.Tanks(2)[1];
        target.Team = 2;
        foreach (var tank in new[] { own, target })
            ComputerProbeTests.SetInternal(tank, nameof(PlayfieldTank.Active), true);
        ComputerProbeTests.SetInternal(own, nameof(PlayfieldTank.Field5E), 3);
        ComputerProbeTests.SetInternal(own, nameof(PlayfieldTank.X), 100);
        var lobber = new Lobber(1, new TurboPascalRandom(0));
        lobber.NextCommand(new ComputerContext([own, target], WallKind.None, new TurboPascalRandom(1), new ShotLog(2)));
        Assert.Equal(2, lobber.Target);
        return lobber.PlanWeapon;
    }
}
