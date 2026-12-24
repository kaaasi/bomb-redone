using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// Twanger (kind 6, U129:2192/2200; text C9 of docs/analyse/runde.md section 6.5, docs/analyse/computer.md section 10.4
/// to 10.6): with wall 1–3 it rates every player by sight lines bounced off the ceiling (y = 28) and shoots over the
/// ceiling with nearly full power; without wall 1–3 it plans with a helper Rifleman.
/// </summary>
public sealed class Twanger : Intelligence, ISightLines
{
    /// <summary>[ORIGINAL] U129:2192 (BOMB.EXE 0x04AC2): init with the set U129:2172 = {1..4}, player, kind 6.</summary>
    public Twanger(int player, Func<int, int> random)
        : base(ComputerKind.Twanger, player, random, DecisionsOf(ComputerKind.Twanger))
    {
    }

    /// <inheritdoc cref="Twanger(int, Func{int, int})"/>
    public Twanger(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// Words +14h + 2i (i = 1..N) after the last plan with wall 1–3: 0 except for the players tied for the best sight,
    /// who hold 1000 − Trunc(distance), and the target, which holds its value of the second drawing. The object is 40h
    /// bytes (VMT DS:004A).
    /// </summary>
    public short[] Values { get; } = new short[11];

    /// <summary>
    /// Words +2Ah + 2i (i = 1..N) after the last plan with wall 1–3: the rank of the players tied for the best sight, 0
    /// for the others.
    /// </summary>
    public short[] Ranks { get; } = new short[11];

    IReadOnlyList<short> ISightLines.Values => Values;

    /// <summary>
    /// With wall 1–3 two drawings (all sight lines, restored at U129:2913; the target's line again, restored at
    /// U129:2DD2), without wall the one of the helper Rifleman (U129:1424).
    /// </summary>
    public IReadOnlyList<IReadOnlyList<(int Address, byte Color)>> Drawings { get; private set; } = [];

    /// <inheritdoc/>
    public int Plans { get; private set; }

    /// <summary>The command of the helper in the last plan with a helper (dropped by the original), null before.</summary>
    public TurnCommand? HelperCommand { get; private set; }

    // [ORIGINAL] U129:2D3B, 2DEE: power Random(51) + 950; a value above 990 means free sight.
    private const int PowerRange = 51, PowerBase = 950, FreeSight = 990;

    // [ORIGINAL] U129:234C, 23B0: the ceiling the lines bounce off (field top, docs/analyse/runde.md section 3).
    private const int Ceiling = 28;

    // [ORIGINAL] U129:2E0B–2E23: radius per weapon 2, 3, 4 (as the Rifleman).
    private static readonly int[] Radius = [0, 0, 15, 30, 60];

    /// <summary>
    /// [ORIGINAL] U129:2200 (BOMB.EXE 0x04B30), probe computer_sicht.py runde (rounds 13–15). While no plan is open: with
    /// wall 1–3 (set U129:21E0) <see cref="PlanWithBounce"/>, otherwise the helper Rifleman (U129:2EC6–2F35, as Lob &amp;
    /// Shoot: its init draws Random(4), its own U129:01D0 runs and its command is dropped). Then U129:01D0.
    /// </summary>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Planned)
        {
            if (context.Wall is WallKind.Sticky or WallKind.Elastic or WallKind.Accelerate)
            {
                PlanWithBounce(context);
            }
            else
            {
                // The steps of PlanWithHelper, keeping the helper for its sight lines.
                var helper = new Rifleman(Player, context.Random.Next);
                HelperCommand = PlanThrough(helper, context);
                Drawings = helper.Drawings;
            }

            Plans++;
        }

        return Execute(context.Tank(Player));
    }

    /// <summary>
    /// [ORIGINAL] U129:2226–2EC4. Save the screen, SetColor(player + 19), weapon 1. Per player i = 1..N value 1000; −1 for
    /// the shooter, the dead and his team (the shooter included). For the others the bounced line
    /// (<see cref="DrawBounce"/>) in colour i + 19 with direction −1 when x_i &lt; x. Ranks: a running rank goes up with
    /// every new maximum (rank 1, maximum 0 at the start) and is given to each player at the maximum so far; all ranks below the highest are
    /// cleared. Values cleared; each ranked player gets 1000 − Trunc(Sqrt((x − x_i)² + (y − y_i)²)); the target +0Ch is the
    /// first with the highest value above 0. Screen back (U129:2913), target value 1000, its line again with direction −1
    /// for a smaller target number, screen back (U129:2DD2). Power Random(51) + 950, angle
    /// Trunc(Deg(ArcTan(|(y − y_t + 2 · (y_t − 28)) / (x_t − x)|))), direction by the sign of x_t − x, weapon 1; with
    /// value &gt; 990 the highest weapon 2..4 with stock whose radius is below Sqrt((x_t − x)² + (y − y_t)²), else the
    /// laser when its stock &gt; 100.
    /// </summary>
    private void PlanWithBounce(ComputerContext context)
    {
        var screen = context.Screen ?? throw new InvalidOperationException(
            "The Twanger reads the screen (U129:2502 GetPixel); the context has none.");
        var self = context.Tank(Player);
        var n = context.Players;
        var lines = (byte[])screen.Pixels.Clone();
        PlanWeapon = 1;
        for (var i = 1; i <= n; i++)
        {
            var other = context.Tank(i);
            Values[i] = 1000;
            if (i == Player || !other.Active || other.Team == self.Team)
                Values[i] = -1;
            if (Values[i] == -1)
                continue;
            PlanDirection = (short)(other.X - self.X) < 0 ? -1 : 1;
            Values[i] = DrawBounce(lines, self, other, i, PlanDirection, Values[i]);
        }

        // U129:26B2–27DC: ranks of the running maximum, all but the highest cleared.
        Array.Clear(Ranks);
        short best = 0, rank = 1;
        for (var i = 1; i <= n; i++)
        {
            if (Values[i] > best)
            {
                rank++;
                best = Values[i];
                Ranks[i] = rank;
            }
            else if (Values[i] == best)
            {
                Ranks[i] = rank;
            }
        }

        short top = 0;
        for (var i = 1; i <= n; i++)
        {
            if (Ranks[i] >= top)
                top = Ranks[i];
        }

        for (var i = 1; i <= n; i++)
        {
            if (Ranks[i] < top)
                Ranks[i] = 0;
        }

        // U129:27DE–28F5: the nearest of the ranked players.
        Target = 0;
        Array.Clear(Values);
        for (var i = 1; i <= n; i++)
        {
            if (Ranks[i] == 0)
                continue;
            var other = context.Tank(i);
            var d = Real48.Distance(Real48.FromInt32((short)(self.X - other.X)), Real48.FromInt32((short)(self.Y - other.Y)));
            Values[i] = (short)(1000 - d.Trunc());
        }

        best = 0;
        for (var i = 1; i <= n; i++)
        {
            if (Values[i] > best)
            {
                best = Values[i];
                Target = i;
            }
        }

        if (Target == 0)
        {
            throw new InvalidOperationException(
                "[APPROX] U129:28F7 takes player record 0 when no player has a value above 0 (no living opponent).");
        }

        var first = Rifleman.Diff(screen.Pixels, lines);
        lines = (byte[])screen.Pixels.Clone();
        var target = context.Tank(Target);
        Values[Target] = 1000;
        PlanDirection = Target < Player ? -1 : 1;
        Values[Target] = DrawBounce(lines, self, target, Target, PlanDirection, Values[Target]);
        Drawings = [first, Rifleman.Diff(screen.Pixels, lines)];

        var a = (short)(target.X - self.X);
        PlanPower = context.Random.Next(PowerRange) + PowerBase;
        PlanAngle = (short)Real48.RadiansToDegrees(Real48.ArcTan(Slope(self, target))).Trunc();
        PlanDirection = a < 0 ? -1 : 1;
        if (PlanAngle < 0)
            PlanAngle = (short)-PlanAngle;
        PlanWeapon = 1;
        if (Values[Target] > FreeSight)
        {
            var b = (short)(self.Y - target.Y);
            for (var w = 2; w <= 4; w++)
            {
                if (self.Stock[w] > 0 && Real48.Distance(Real48.FromInt32(a), Real48.FromInt32(b)) > Real48.FromInt32(Radius[w]))
                    PlanWeapon = w;
            }
        }

        if (Values[Target] <= FreeSight && self.Stock[TurnPlayer.Laser] > 100)
            PlanWeapon = TurnPlayer.Laser;
        Planned = true;
    }

    /// <summary>
    /// |(y − y_o + 2 · (y_o − 28)) / (x_o − x)|: the slope to the mirror image of <paramref name="other"/> above the
    /// ceiling. [ORIGINAL] U129:2352–2375 (Div 12CE:11CE, sign bit cleared with <c>and dh,7Fh</c>).
    /// [APPROX] R8-D2: x_o = x divides by 0.001, the shot goes straight up (89°).
    /// </summary>
    private static Real48 Slope(PlayfieldTank self, PlayfieldTank other)
    {
        var a = (short)(other.X - self.X);
        var b = (short)(self.Y - other.Y);
        var c = (short)(other.Y - Ceiling);
        var q = Real48.FromInt32((short)(b + c + c)) / Divisor.NonZero(Real48.FromInt32(a));
        return q.IsNegative ? -q : q;
    }

    /// <summary>
    /// [ORIGINAL] U129:22FE–26A4 (and U129:2928–2CD4 for the target): t = ArcTan(<see cref="Slope"/>), h = y − 28 (DS:4748),
    /// w = Trunc(dir · h / (Sin t / Cos t)) (DS:4746, low words). Up to the ceiling Trunc(d) steps k (d = Sqrt(w² + h²)):
    /// pixel (Trunc(x + w / d · k), Trunc(y − h / d · k)), value − 3 on colour 2; from the ceiling point (e, f) = (x + w,
    /// y − h) to the other tank (w = x_o − e, h = y_o − f) the same with (Trunc(e + w / d · k), Trunc(f + h / d · k)), value
    /// − 1. Each pixel is read (GetPixel UCC8:0BFF) before it gets the colour (PutPixel UCC8:0BB6), so later lines read
    /// the earlier ones.
    /// </summary>
    /// <remarks>
    /// DS:4746/4748 are also the loop variables of overlays O2–O9 (written there before they are read); the remake keeps
    /// them local.
    /// </remarks>
    private static short DrawBounce(byte[] lines, PlayfieldTank self, PlayfieldTank other, int number, int direction,
        short value)
    {
        var color = (byte)(number + 19);
        var t = Real48.ArcTan(Slope(self, other));
        var h = (short)(self.Y - Ceiling);
        var tan = Real48.Sin(t) / Real48.Cos(t);
        // [APPROX] R8-D2: slope 0 (y + y_o = 56) divides by 0.001; w keeps the low word, as for every flat line.
        var w = (short)(Real48.FromInt32((short)(direction * h)) / Divisor.NonZero(tan)).Trunc();
        value = Line(lines, self.X, self.Y, w, h, -1, 3, color, value);
        var e = (short)(self.X + w);
        var f = (short)(self.Y - h);
        return Line(lines, e, f, (short)(other.X - e), (short)(other.Y - f), 1, 1, color, value);
    }

    private static short Line(byte[] lines, int x, int y, short w, short h, int sign, int cost, byte color, short value)
    {
        var d = Real48.Distance(Real48.FromInt32(w), Real48.FromInt32(h));
        var steps = (short)d.Trunc();
        var rx = Real48.FromInt32(x);
        var ry = Real48.FromInt32(y);
        for (var k = 1; k <= steps; k++)
        {
            var rk = Real48.FromInt32(k);
            var px = (short)Real48.Add(rx, Real48.FromInt32(w) / d * rk).Trunc();
            var dy = Real48.FromInt32(h) / d * rk;
            var py = (short)(sign < 0 ? Real48.Subtract(ry, dy) : Real48.Add(ry, dy)).Trunc();
            if (Pixels.Get(lines, px, py) == 2)
                value = (short)(value - cost);
            Pixels.Put(lines, px, py, color);
        }

        return value;
    }
}
