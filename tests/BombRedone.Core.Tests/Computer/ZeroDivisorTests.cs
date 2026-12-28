using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BombRedone.Core.Computer;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Divisors that become 0 while a computer player plans (#467, decision R8-D2): no runtime error, everything else as
/// before. Synthetic, no original data.
/// </summary>
public sealed class ZeroDivisorTests
{
    private const int Energy = 100;

    [Fact]
    public void Windless_wit_survives_a_zero_denominator_and_takes_the_next_try()
    {
        // Angle 0 and a target one pixel lower: Y = 1 + 0 − 1 = 0, so Y + Tan(0) · |X| = 0.
        var seed = SeedFor(0, 60);
        var (wit, random) = PlanWit((100, 100), (200, 101), seed);

        Assert.Equal(Steps(seed, 3), random.Seed);      // target, the zero try, the fitting try: the draws of the original
        Assert.Equal(60, wit.PlanAngle);
        Assert.InRange(wit.PlanPower, 1, 10 * Energy);
    }

    [Fact]
    public void Windless_wit_survives_the_zero_denominator_of_45_degrees()
    {
        // Tan(45) is exactly 1: X = Trunc(100 − 5.66) = 94, Y = Trunc(−99 + 5.66) − 1 = −94, so Y + |X| = 0.
        var seed = SeedFor(45, 70);
        var (wit, random) = PlanWit((100, 180), (200, 81), seed, zeroAt: 45);

        Assert.Equal(Steps(seed, 3), random.Seed);
        Assert.Equal(70, wit.PlanAngle);
    }

    [Theory]
    [InlineData(100)]   // uncut power 32526: fits into a word
    [InlineData(196)]   // uncut power 66468: the low word 932 seems to fit 10 · energy
    [InlineData(150)]   // uncut power 50204: the low word is negative and would pass the check
    public void The_power_of_a_replaced_denominator_is_checked_before_it_is_cut_to_a_word(int dx)
    {
        var seed = SeedFor(0, 60);
        var (wit, random) = PlanWit((50, 100), (50 + dx, 101), seed);

        Assert.Equal(Steps(seed, 3), random.Seed);
        Assert.Equal(60, wit.PlanAngle);
    }

    /// <summary>
    /// [ORIGINAL] The limit 32767 belongs to the replaced denominator only: a small one that is not 0 keeps the low word like
    /// U129:19DE, here 0, which passes the check of the energy (#466, review of #470).
    /// </summary>
    [Fact]
    public void The_power_of_a_small_denominator_is_still_cut_to_a_word()
    {
        var tanks = Tanks((281, 180), (100, 29));
        ComputerProbeTests.SetInternal(tanks[0], nameof(PlayfieldTank.Energy), 19);
        var seed = SeedFor(40, 70);
        var random = new TurboPascalRandom(seed);
        var wit = new WindlessWit(1, new TurboPascalRandom(0));

        wit.NextCommand(new ComputerContext(tanks, WallKind.None, random));

        Assert.Equal(Steps(seed, 2), random.Seed);      // target and one try
        Assert.Equal((40, 0), (wit.PlanAngle, wit.PlanPower));
    }

    [Theory]
    [InlineData(100)]
    [InlineData(196)]
    [InlineData(150)]
    public void A_replaced_denominator_in_try_41_shoots_with_full_power(int dx)
    {
        // Energy 1: the limit 10 is below the power of every angle, so all tries fail; the seed gives try 41 the angle 0.
        var tanks = Tanks((50, 100), (50 + dx, 101));
        ComputerProbeTests.SetInternal(tanks[0], nameof(PlayfieldTank.Energy), 1);
        var wit = new WindlessWit(1, new TurboPascalRandom(0));
        var seed = SeedWithTry41(0);
        var random = new TurboPascalRandom(seed);

        var command = wit.NextCommand(new ComputerContext(tanks, WallKind.None, random));

        Assert.Equal(Steps(seed, 42), random.Seed);
        Assert.True(Enum.IsDefined(command));
        Assert.Equal((0, 1, 10), (wit.PlanAngle, wit.PlanDirection, wit.PlanPower));    // cut to 10 · energy by U129:01D0
        Assert.True(wit.Planned);
    }

    [Theory]
    [InlineData(130)]   // target below: power 0 lets the shell drop on it
    [InlineData(101)]   // Y = 0 as well: both divisors 0
    [InlineData(60)]    // target above: every try with X = 0 is too flat
    public void Windless_wit_survives_a_target_straight_at_the_muzzle(int y)
    {
        // Angle 0: the muzzle is 8 pixels to the right, so X = 0 for a target there.
        var tanks = Tanks((100, 100), (108, y));
        var seed = SeedFor(0, 60);
        var random = new TurboPascalRandom(seed);
        var wit = new WindlessWit(1, new TurboPascalRandom(0));

        wit.NextCommand(new ComputerContext(tanks, WallKind.None, random));

        if (y == 60)
            Assert.NotEqual(Steps(seed, 2), random.Seed);
        else
            Assert.Equal((Steps(seed, 2), 0, 0), (random.Seed, wit.PlanAngle, wit.PlanPower));
    }

    [Theory]
    [InlineData(100, 100, 100, 150)]    // same column: x_t − x = 0
    [InlineData(100, 28, 200, 28)]      // slope 0: both at the ceiling line, Sin t / Cos t = 0
    [InlineData(100, 40, 200, 16)]      // slope 0 below the ceiling: w = h / 0.001
    [InlineData(100, 156, 200, -100)]   // slope 0, w above the word
    [InlineData(100, 28, 100, 28)]      // both
    public void Twanger_survives_a_zero_divisor(int x, int y, int tx, int ty)
    {
        var tanks = Tanks((x, y), (tx, ty));
        var random = new TurboPascalRandom(5);
        var twanger = new Twanger(1, new TurboPascalRandom(0));

        twanger.NextCommand(new ComputerContext(tanks, WallKind.Elastic, random, screen: new IndexBuffer()));

        Assert.Equal(Steps(5, 1), random.Seed);         // only the power
        Assert.Equal(2, twanger.Target);
        Assert.InRange(twanger.PlanPower, 950, 1000);
        Assert.Equal(x == tx && y != 28 ? 89 : 0, twanger.PlanAngle);
    }

    [Fact]
    public void Near_zero_denominators_of_windless_wit_never_leave_the_range_of_trunc()
    {
        // Divisors other than 0 stay as they are, also very small ones. For every angle and |X| up to 640 the two Y next to
        // −Tan(a) · |X| have the smallest denominators; the largest power stays far below 2^31 (runtime error 207).
        var largest = 0;
        for (var a = 0; a < 90; a++)
        {
            var tan = Real48.SinDegrees(a) / Real48.CosDegrees(a);
            for (var x = 1; x <= 640; x++)
            {
                var rx = Real48.FromInt32(x);
                var near = -(tan * rx).Trunc();
                for (var y = near - 1; y <= near + 1; y++)
                {
                    var denominator = Real48.FromInt32(y) + tan * rx;
                    if (denominator.IsZero)
                        continue;
                    var q = rx * (Real48.One / Real48.FromInt32(20)) * rx / denominator;
                    var v = Real48.Sqrt(q.IsNegative ? -q : q);
                    var fifty = Real48.FromInt32(50);
                    largest = Math.Max(largest, Real48.Distance(tan * v * fifty, v * fifty).Trunc());
                }
            }
        }

        Assert.InRange(largest, 1, 1 << 30);
    }

    [Fact]
    public void Only_a_divisor_of_exactly_zero_becomes_one_thousandth()
    {
        Assert.Equal(Real48.One / Real48.FromInt32(1000), Divisor.NonZero(Real48.Zero));
        Assert.Equal(Divisor.Replacement, Divisor.NonZero(-Real48.Zero));               // exponent 0 with the sign bit
        foreach (var hex in new[] { "010000000000", "010000000080", "778C976E1203", "810000000080" })
            Assert.Equal(hex, Divisor.NonZero(Real48.FromHex(hex)).ToHex());
    }

    [Fact]
    public void The_cosine_of_the_twanger_slope_is_never_zero()
    {
        // Steepest slopes: every numerator over the replaced divisor.
        for (var c = 0; c <= 32768; c++)
            Assert.False(Real48.Cos(Real48.ArcTan(Real48.FromInt32(c) / Divisor.Replacement)).IsZero);
    }

    [Fact]
    public void Wind_master_never_divides_by_zero()
    {
        // Winds ±500 at 45° and 135° make W · Sin − g · Cos = 0, which the original itself rejects (U129:1EA2–1F1C).
        for (var wind = -2000; wind <= 2000; wind++)
        {
            var tanks = Tanks((100, 100), (100 + wind % 9, 100 + wind % 7));
            ComputerProbeTests.SetInternal(tanks[0], nameof(PlayfieldTank.Energy), 0);   // all 41 tries
            var random = new TurboPascalRandom((uint)wind * 0x9E3779B1);
            var master = new WindMaster(1, new TurboPascalRandom(0));
            master.NextCommand(new ComputerContext(tanks, WallKind.None, random) { Wind = wind });
            Assert.True(master.Planned);
        }
    }

    /// <summary>
    /// Random positions, energies, winds and walls for every kind. The hash was computed with the planning before R8-D2
    /// (main 03f3d75): plans without a zero divisor are bit-identical, the number and order of the random draws included.
    /// </summary>
    [Fact]
    public void Plans_without_a_zero_divisor_are_bit_identical_to_the_planning_before()
    {
        var text = new StringBuilder();
        var zeros = 0;
        var dice = new TurboPascalRandom(0x20261224);
        for (var k = 0; k < 23500; k++)
        {
            var kind = k < 3500 ? (ComputerKind)(k % 7 + 1) : ComputerKind.WindlessWit;
            var n = dice.Next(9) + 2;
            // The regular grid of the tanks (at least 26 pixels apart), standing between 32 and 189.
            var tanks = Tanks(Enumerable.Range(0, n).Select(i => (16 + i * (289 / (n - 1)), 32 + dice.Next(158))).ToArray());
            var log = new ShotLog(n);
            var player = dice.Next(n) + 1;
            ComputerProbeTests.SetInternal(tanks[player - 1], nameof(PlayfieldTank.Energy), dice.Next(100) + 1);
            ComputerProbeTests.SetInternal(tanks[player - 1], nameof(PlayfieldTank.Field5E), dice.Next(2) + 1);
            var random = new TurboPascalRandom((uint)(dice.Next(32767) * 65536 + dice.Next(32767)));
            var computer = Intelligence.Create(kind, player, random);
            var context = new ComputerContext(tanks, (WallKind)dice.Next(5), random, log, new IndexBuffer())
            {
                Wind = dice.Next(400) - 200,
            };
            var start = random.Seed;
            var command = computer.NextCommand(context);
            if (computer is WindlessWit && HasZeroTry(tanks, player, computer.Target, start, random.Seed))
            {
                zeros++;
                continue;
            }

            text.Append(CultureInfo.InvariantCulture, $"{k}:{command},{computer.PlanPower},{computer.PlanAngle},")
                .Append(CultureInfo.InvariantCulture, $"{computer.PlanDirection},{computer.PlanWeapon},{computer.Target},")
                .Append(CultureInfo.InvariantCulture, $"{random.Seed:X8};");
        }

        Assert.Equal(18, zeros);                                    // these ended in runtime error 200 before
        Assert.Equal("2186D34515F39DDE6D9A0ADFDBD8589E91AF9E22B40DE16B7497B03EDED47A51", Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(text.ToString()))));
    }

    /// <summary>One of the tries between the two generator states has a zero divisor.</summary>
    private static bool HasZeroTry(List<PlayfieldTank> tanks, int player, int target, uint start, uint end)
    {
        var random = new TurboPascalRandom(start);
        while (random.Next(tanks.Count) + 1 != target)
        {
        }

        var (self, other) = (tanks[player - 1], tanks[target - 1]);
        while (random.Seed != end)
        {
            var a = random.Next(90);
            var eight = Real48.FromInt32(8);
            var direction = Real48.FromInt32(other.X > self.X ? 1 : -1);
            var x = (Real48.FromInt32(other.X - self.X) - direction * (Real48.CosDegrees(a) * eight)).Trunc();
            var y = (Real48.FromInt32(other.Y - self.Y) + Real48.SinDegrees(a) * eight).Trunc() - 1;
            var tan = Real48.SinDegrees(a) / Real48.CosDegrees(a);
            if (x == 0 || (Real48.FromInt32(y) + tan * Real48.FromInt32(Math.Abs(x))).IsZero)
                return true;
        }

        return false;
    }

    private static (WindlessWit Wit, TurboPascalRandom Random) PlanWit((int X, int Y) self, (int X, int Y) target,
        uint seed, int zeroAt = 0)
    {
        var tanks = Tanks(self, target);
        var x = (Real48.FromInt32(target.X - self.X) - Real48.CosDegrees(zeroAt) * Real48.FromInt32(8)).Trunc();
        var y = (Real48.FromInt32(target.Y - self.Y) + Real48.SinDegrees(zeroAt) * Real48.FromInt32(8)).Trunc() - 1;
        Assert.Equal(0, zeroAt == 0 ? y : y + x);  // the case really has the zero denominator
        var random = new TurboPascalRandom(seed);
        var wit = new WindlessWit(1, new TurboPascalRandom(0));
        wit.NextCommand(new ComputerContext(tanks, WallKind.None, random));
        return (wit, random);
    }

    private static uint Steps(uint seed, int n) => ComputerProbeTests.Steps(seed, n);

    /// <summary>A seed that picks player 2 of 2 and then draws the two angles.</summary>
    private static uint SeedFor(int first, int second) => FindSeed(r => r.Next(90) == first && r.Next(90) == second);

    private static uint SeedWithTry41(int angle) => FindSeed(r =>
    {
        for (var i = 1; i <= 40; i++)
            r.Next(90);
        return r.Next(90) == angle;
    });

    private static uint FindSeed(Func<TurboPascalRandom, bool> fits)
    {
        for (uint seed = 1; ; seed++)
        {
            var random = new TurboPascalRandom(seed * 0x9E3779B1);
            var start = random.Seed;
            if (random.Next(2) == 1 && fits(random))
                return start;
        }
    }

    private static List<PlayfieldTank> Tanks(params (int X, int Y)[] at)
    {
        var tanks = ComputerProbeTests.Tanks(at.Length);
        for (var i = 0; i < at.Length; i++)
        {
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.X), at[i].X);
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.Y), at[i].Y);
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.Active), true);
            ComputerProbeTests.SetInternal(tanks[i], nameof(PlayfieldTank.Energy), Energy);
            tanks[i].Team = i + 1;
            tanks[i].Stock[1] = 10;
        }

        return tanks;
    }
}
