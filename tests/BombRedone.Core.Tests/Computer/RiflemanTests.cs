using BombRedone.Core.Computer;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Synthetic tests of the Rifleman (no original data); the comparison with the original is
/// <see cref="ComputerSichtProbeTests"/>.
/// </summary>
public sealed class RiflemanTests
{
    [Fact]
    public void Rifleman_is_created_with_decisions_one_to_four_and_needs_the_screen()
    {
        var i = Intelligence.Create(ComputerKind.Rifleman, 1, new TurboPascalRandom(0x12345678));
        Assert.IsType<Rifleman>(i);
        Assert.InRange(i.Decision, 1, 4);
        var e = Assert.Throws<InvalidOperationException>(() =>
            i.NextCommand(new ComputerContext(ComputerProbeTests.Tanks(2), WallKind.None, new TurboPascalRandom(0))));
        Assert.Contains("screen", e.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Terrain_on_the_line_lowers_the_value_and_lines_read_earlier_lines()
    {
        // Player 1 at (100, 100), players 2 and 3 at (140, 100) and (180, 100): both lines run along y = 100.
        var (tanks, screen) = Field(3, (100, 100), (140, 100), (180, 100));
        for (var x = 120; x < 125; x++)
            screen[x, 100] = 2;
        var r = new Rifleman(1, new TurboPascalRandom(0));
        var before = (byte[])screen.Pixels.Clone();
        r.NextCommand(new ComputerContext(tanks, WallKind.None, new TurboPascalRandom(0), screen: screen));

        // The line to player 2 meets the five terrain pixels; the line to player 3 runs over them after they were
        // recoloured to 2 + 19 and loses nothing; it covers the first line.
        Assert.Equal(995, r.Values[2]);
        Assert.Equal(1000, r.Values[3]);
        Assert.Equal(3, r.Target);
        Assert.Equal(before, screen.Pixels);
        Assert.Equal(80, r.SightLines.Count);
        Assert.All(r.SightLines, p => Assert.Equal(3 + 19, p.Color));
    }

    [Theory]
    [InlineData(10, 1)]      // distance 10 + 4 below every radius: no bigger weapon
    [InlineData(40, 3)]      // above 15 and 30
    [InlineData(80, 4)]      // above 60
    public void Free_sight_takes_the_highest_weapon_whose_radius_is_below_the_distance(int dx, int weapon)
    {
        var (tanks, screen) = Field(2, (100, 100), (100 + dx, 100));
        for (var w = 1; w <= 4; w++)
            tanks[0].Stock[w] = 1;
        var r = new Rifleman(1, new TurboPascalRandom(0));
        r.NextCommand(new ComputerContext(tanks, WallKind.None, new TurboPascalRandom(0), screen: screen));
        Assert.Equal(weapon, r.PlanWeapon);
        Assert.Equal(1000, r.PlanPower);
        Assert.Equal(1, r.PlanDirection);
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
