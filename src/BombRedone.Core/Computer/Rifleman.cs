using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// A kind that draws sight lines into video memory while it plans and copies the screen back from the save buffer
/// DS:E5BC afterwards (Rifleman, Twanger). The remake computes them on a copy of the screen; the view shows them.
/// </summary>
public interface ISightLines
{
    /// <summary>Number of plans made (for tests and the view).</summary>
    int Plans { get; }

    /// <summary>The words +14h + 2i (i = 1..N) of the object after the last plan; index 0 unused.</summary>
    IReadOnlyList<short> Values { get; }

    /// <summary>
    /// Per restore of the screen in the last plan: the pixels that differed from the screen before it (address
    /// x + 320 · y and colour, in address order).
    /// </summary>
    IReadOnlyList<IReadOnlyList<(int Address, byte Color)>> Drawings { get; }
}

/// <summary>
/// Rifleman (kind 3, docs/analyse/runde.md section 6.5 C5, docs/analyse/computer.md section 10): rates every player by
/// the terrain on the straight line to it and shoots straight at the best one with full power.
/// </summary>
public sealed class Rifleman : Intelligence, ISightLines
{
    /// <summary>[ORIGINAL] U129:0E9C (BOMB.EXE 0x037CC): init with the set U129:0E7C = {1..4}, player, kind 3.</summary>
    public Rifleman(int player, Func<int, int> random)
        : base(ComputerKind.Rifleman, player, random, DecisionsOf(ComputerKind.Rifleman))
    {
    }

    /// <inheritdoc cref="Rifleman(int, Func{int, int})"/>
    public Rifleman(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// The value per player of the last plan (object words +14h + 2i, index i = 1..N; index 0 unused). They live only in
    /// the object: a saved game keeps the first 12h bytes.
    /// </summary>
    public short[] Values { get; } = new short[11];

    IReadOnlyList<short> ISightLines.Values => Values;

    /// <inheritdoc/>
    public IReadOnlyList<IReadOnlyList<(int Address, byte Color)>> Drawings => [SightLines];

    /// <summary>
    /// The pixels the sight lines of the last plan left on the screen before it was restored from the save buffer: address
    /// x + 320 · y and colour, in address order (what differs from the screen before the plan).
    /// </summary>
    public IReadOnlyList<(int Address, byte Color)> SightLines { get; private set; } = [];

    /// <summary>Number of plans made (for tests and the view).</summary>
    public int Plans { get; private set; }

    // [ORIGINAL] U129:1255, 12FF: a value above 990 means free sight (at most nine terrain pixels on the line).
    private const int FreeSight = 990;

    // [ORIGINAL] U129:1272–128A: radius per weapon 2, 3, 4 (Mark II Incinerator .. 20 Kiloton Nuke).
    private static readonly int[] Radius = [0, 0, 15, 30, 60];

    /// <summary>
    /// [ORIGINAL] U129:0F0A (BOMB.EXE 0x0383A), probe computer_sicht.py runde. While no plan is open: save the screen
    /// (Move A000:0 → DS:E5BC^), SetColor(player + 19), weapon 1; per player i = 1..N value 1000, ÷ 10 (idiv) when y_i &gt;
    /// y + 3, 0 for the dead, the shooter and his team; for a value &gt; 0 the line in Trunc(d) steps k (d = Sqrt(dx² + dy²),
    /// dx = x_i − x, dy = y_i − y): pixel (x + Trunc(dx / d · k), y + Trunc(dy / d · k)), value − 1 if it has colour 2, then
    /// PutPixel colour i + 19 (later lines read the earlier ones). Target +0Ch = first player with the highest value
    /// (start −32767). dx = x_t − x, dy = y − y_t + 4, 0 → 1. Value &gt; 990: weapon w = 2..4 with stock whose radius
    /// 15/30/60 is smaller than Sqrt(dx² + dy²) (the last wins); else laser when its stock &gt; 100. Power 1000, angle
    /// |Trunc(Deg(ArcTan(dy / dx)))|, direction −1 for a smaller target number, else +1. Target more than 4 pixels lower:
    /// angle Random(70) + 10, weapon 1, and without wall 1–3 (set U129:0EEA) power Random(280) + 20 and angle 45. Screen
    /// back from the buffer, plan open, U129:01D0.
    /// </summary>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Planned)
            Plan(context);
        return Execute(context.Tank(Player));
    }

    private void Plan(ComputerContext context)
    {
        var screen = context.Screen ?? throw new InvalidOperationException(
            "The Rifleman reads the screen (U129:0F0A GetPixel); the context has none.");
        var self = context.Tank(Player);
        var n = context.Players;
        var lines = (byte[])screen.Pixels.Clone();
        PlanWeapon = 1;
        for (var i = 1; i <= n; i++)
        {
            var other = context.Tank(i);
            int value = 1000;
            if (other.Y > (short)(self.Y + 3))
                value /= 10;
            if (!other.Active || i == Player || other.Team == self.Team)
                value = 0;
            if (value > 0)
            {
                var dx = (short)(other.X - self.X);
                var dy = (short)(other.Y - self.Y);
                var d = Real48.Distance(Real48.FromInt32(dx), Real48.FromInt32(dy));
                var steps = (short)d.Trunc();
                for (var k = 1; k <= steps; k++)
                {
                    var rk = Real48.FromInt32(k);
                    var px = (short)(self.X + (Real48.FromInt32(dx) / d * rk).Trunc());
                    var py = (short)(self.Y + (Real48.FromInt32(dy) / d * rk).Trunc());
                    if (Pixels.Get(lines, px, py) == 2)
                        value--;
                    Pixels.Put(lines, px, py, (byte)(i + 19));
                }
            }

            Values[i] = (short)value;
        }

        var best = -32767;
        Target = 0;
        for (var i = 1; i <= n; i++)
        {
            if (Values[i] > best)
            {
                best = Values[i];
                Target = i;
            }
        }

        var target = context.Tank(Target);
        var tx = (short)(target.X - self.X);
        var ty = (short)(self.Y - target.Y + 4);
        if (tx == 0)
            tx = 1;
        if (ty == 0)
            ty = 1;
        if (Values[Target] > FreeSight)
        {
            for (var w = 2; w <= 4; w++)
            {
                if (self.Stock[w] > 0 && Real48.Distance(Real48.FromInt32(tx), Real48.FromInt32(ty)) > Real48.FromInt32(Radius[w]))
                    PlanWeapon = w;
            }
        }

        if (Values[Target] <= FreeSight && self.Stock[TurnPlayer.Laser] > 100)
            PlanWeapon = TurnPlayer.Laser;
        PlanPower = 1000;
        PlanAngle = (short)Real48.RadiansToDegrees(Real48.ArcTan(Real48.FromInt32(ty) / Real48.FromInt32(tx))).Trunc();
        PlanDirection = Target < Player ? -1 : 1;
        if (PlanAngle < 0)
            PlanAngle = (short)-PlanAngle;
        if ((short)(target.Y - 4) > self.Y)
        {
            PlanAngle = context.Random.Next(70) + 10;
            if (context.Wall is not (WallKind.Sticky or WallKind.Elastic or WallKind.Accelerate))
            {
                PlanPower = context.Random.Next(280) + 20;
                PlanAngle = 45;
            }

            PlanWeapon = 1;
        }

        SightLines = Diff(screen.Pixels, lines);
        Plans++;
        Planned = true;
    }

    internal static List<(int Address, byte Color)> Diff(byte[] before, byte[] after)
    {
        var list = new List<(int, byte)>();
        for (var a = 0; a < IndexBuffer.Size; a++)
        {
            if (before[a] != after[a])
                list.Add((a, after[a]));
        }

        return list;
    }
}
