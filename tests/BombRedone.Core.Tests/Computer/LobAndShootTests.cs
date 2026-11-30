using BombRedone.Core.Computer;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Synthetic tests of Lob &amp; Shoot (no original data); the comparison with the original is
/// <see cref="ComputerSichtProbeTests"/> (rounds 9–12).
/// </summary>
public sealed class LobAndShootTests
{
    [Fact]
    public void Lob_and_shoot_is_created_with_decisions_one_two_four()
    {
        for (uint seed = 0; seed < 20; seed++)
        {
            var i = Intelligence.Create(ComputerKind.LobAndShoot, 2, new TurboPascalRandom(seed));
            Assert.IsType<LobAndShoot>(i);
            Assert.Contains(i.Decision, new[] { 1, 2, 4 });
        }
    }

    [Theory]
    [InlineData(WallKind.Sticky)]
    [InlineData(WallKind.Elastic)]
    [InlineData(WallKind.Accelerate)]
    public void With_wall_one_to_three_a_helper_rifleman_plans_after_its_init(WallKind wall)
    {
        var (tanks, screen) = Field();
        var owner = new LobAndShoot(1, new TurboPascalRandom(0)) { Decision = 4 };
        var random = new TurboPascalRandom(0x2468ACE0);
        owner.NextCommand(new ComputerContext(tanks, wall, random, screen: screen));

        // The same plan by a Rifleman made with the same generator: its init draws Random(4) first.
        var (reference, referenceScreen) = Field();
        var expectedRandom = new TurboPascalRandom(0x2468ACE0);
        var rifleman = new Rifleman(1, expectedRandom.Next);
        rifleman.NextCommand(new ComputerContext(reference, wall, expectedRandom, screen: referenceScreen));

        Assert.Equal(expectedRandom.Seed, random.Seed);
        Assert.Equal(ComputerKind.LobAndShoot, owner.Kind);
        Assert.Equal(4, owner.Decision);
        Assert.Equal((rifleman.PlanPower, rifleman.PlanAngle, rifleman.PlanDirection, rifleman.Target),
            (owner.PlanPower, owner.PlanAngle, owner.PlanDirection, owner.Target));
        Assert.Equal(rifleman.Values, owner.Values);
        Assert.Single(owner.Drawings);
        Assert.Equal(1, owner.Plans);
        Assert.NotNull(owner.HelperCommand);
    }

    [Fact]
    public void Without_wall_a_helper_lobber_lobs_its_first_shot_and_leaves_no_sight_lines()
    {
        var (tanks, screen) = Field();
        ComputerProbeTests.SetInternal(tanks[0], nameof(PlayfieldTank.Field5E), 1);
        var owner = new LobAndShoot(1, new TurboPascalRandom(0));
        var context = new ComputerContext(tanks, WallKind.None, new TurboPascalRandom(0x13579BDF), new ShotLog(2),
            screen);
        owner.NextCommand(context);

        Assert.Equal(75, owner.PlanAngle);
        Assert.InRange(owner.PlanPower, 100, 199);
        Assert.Equal(2, owner.Target);
        Assert.Empty(owner.Drawings);
        Assert.All(owner.Values, v => Assert.Equal(0, v));
    }

    [Fact]
    public void With_a_plan_open_no_helper_is_made()
    {
        var (tanks, screen) = Field();
        var owner = new LobAndShoot(1, new TurboPascalRandom(0)) { Planned = true, PlanWeapon = 1, PlanPower = 500 };
        var random = new TurboPascalRandom(0x12345678);
        owner.NextCommand(new ComputerContext(tanks, WallKind.Elastic, random, screen: screen));
        Assert.Equal(0x12345678u, random.Seed);
        Assert.Equal(0, owner.Plans);
        Assert.Null(owner.HelperCommand);
    }

    private static (List<PlayfieldTank> Tanks, IndexBuffer Screen) Field()
    {
        var tanks = ComputerProbeTests.Tanks(2);
        (int X, int Y)[] at = [(100, 150), (200, 150)];
        for (var i = 0; i < 2; i++)
        {
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.X), at[i].X);
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.Y), at[i].Y);
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.Active), true);
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.Energy), 100);
            tanks[i].Team = i + 1;
            tanks[i].Stock[1] = 10;
        }

        return (tanks, new IndexBuffer());
    }
}
