using BombRedone.Core.Computer;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Synthetic tests of the Twanger (no original data); the comparison with the original is
/// <see cref="ComputerSichtProbeTests"/> (rounds 13–15).
/// </summary>
public sealed class TwangerTests
{
    [Fact]
    public void Without_a_wall_the_twanger_plans_with_a_helper_rifleman()
    {
        var i = Intelligence.Create(ComputerKind.Twanger, 1, new TurboPascalRandom(0x12345678));
        var t = Assert.IsType<Twanger>(i);
        var (tanks, screen) = Field(2, (100, 100), (200, 100));
        var random = new TurboPascalRandom(7);
        var expected = new TurboPascalRandom(7);
        expected.Next(4);                                  // init of the helper Rifleman

        t.NextCommand(new ComputerContext(tanks, WallKind.None, random, screen: screen));

        Assert.Equal(expected.Seed, random.Seed);          // free sight: the Rifleman itself draws nothing
        Assert.Equal(ComputerKind.Twanger, t.Kind);
        Assert.Equal((2, 1000, 1), (t.Target, t.PlanPower, t.PlanDirection));
        Assert.Single(t.Drawings);
        Assert.All(t.Drawings[0], p => Assert.Equal(2 + 19, p.Color));
        Assert.Equal(1, t.Plans);
    }

    [Fact]
    public void With_a_wall_the_nearest_of_the_free_lines_is_the_target_and_the_shot_goes_over_the_ceiling()
    {
        var (tanks, screen) = Field(3, (100, 100), (200, 100), (160, 100));
        var before = (byte[])screen.Pixels.Clone();
        var t = new Twanger(1, new TurboPascalRandom(0));
        t.NextCommand(new ComputerContext(tanks, WallKind.Elastic, new TurboPascalRandom(0), screen: screen));

        Assert.Equal(before, screen.Pixels);
        Assert.Equal(3, t.Target);
        Assert.Equal([0, 0, 900, 1000], t.Values.Take(4));        // tie at 1000: 1000 − distance, the target redrawn
        Assert.Equal([0, 0, 2, 2], t.Ranks.Take(4));
        Assert.Equal(2, t.Drawings.Count);
        Assert.Contains(t.Drawings[0], p => p.Color == 2 + 19);
        Assert.All(t.Drawings[1], p => Assert.Equal(3 + 19, p.Color));
        Assert.Contains(t.Drawings[1], p => p.Address / 320 == 28);    // the line touches the ceiling
        Assert.InRange(t.PlanPower, 950, 1000);
        // ArcTan(|(0 + 2 · 72) / 60|) = 67.38°
        Assert.Equal((67, 1, 1), (t.PlanAngle, t.PlanDirection, t.PlanWeapon));
    }

    [Fact]
    public void Of_two_equally_near_and_ranked_opponents_the_first_is_the_target()
    {
        // #237: [ORIGINAL] U129:28CF jng – only a larger value replaces the target, so a tie keeps the lower number.
        var (tanks, screen) = Field(3, (160, 100), (100, 100), (220, 100));
        var t = new Twanger(1, new TurboPascalRandom(0));
        t.NextCommand(new ComputerContext(tanks, WallKind.Elastic, new TurboPascalRandom(0), screen: screen));

        Assert.Equal(t.Ranks[2], t.Ranks[3]);
        Assert.NotEqual(0, t.Ranks[2]);
        Assert.Equal(2, t.Target);
        Assert.Equal((1000, 940), (t.Values[2], t.Values[3]));   // the target redrawn, the other 1000 − 60
    }

    [Fact]
    public void Terrain_on_the_way_up_costs_three_per_pixel()
    {
        var (tanks, screen) = Field(2, (100, 100), (200, 100));
        for (var y = 86; y <= 92; y++)
        {
            for (var x = 90; x <= 115; x++)
                screen[x, y] = 2;
        }

        var t = new Twanger(1, new TurboPascalRandom(0));
        t.NextCommand(new ComputerContext(tanks, WallKind.Sticky, new TurboPascalRandom(0), screen: screen));

        Assert.Equal(2, t.Target);
        Assert.InRange(t.Values[2], 900, 997);
        Assert.Equal(0, (1000 - t.Values[2]) % 3);
        Assert.Equal(1, t.PlanWeapon);
    }

    [Fact]
    public void The_twanger_with_a_wall_needs_the_screen()
    {
        var (tanks, _) = Field(2, (100, 100), (200, 100));
        var e = Assert.Throws<InvalidOperationException>(() => new Twanger(1, new TurboPascalRandom(0))
            .NextCommand(new ComputerContext(tanks, WallKind.Accelerate, new TurboPascalRandom(0))));
        Assert.Contains("screen", e.Message, StringComparison.Ordinal);
    }

    private static (List<PlayfieldTank> Tanks, IndexBuffer Screen) Field(int n, params (int X, int Y)[] at)
    {
        var tanks = ComputerProbeTests.Tanks(n);
        for (var i = 0; i < n; i++)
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
