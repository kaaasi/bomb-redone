using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// Lobber (kind 2, docs/analyse/runde.md section 6.5 C4, docs/analyse/computer.md section 9.2): lobs the first two shots
/// at angle 75 and then interpolates the power from its last two impacts in the shot log.
/// </summary>
public sealed class Lobber : Intelligence
{
    private static readonly Real48 Half = Real48.One / Real48.FromInt32(2);

    /// <summary>[ORIGINAL] U129:06A8 (BOMB.EXE 0x02FD8): init with the set {1, 2, 4}, player, kind 2.</summary>
    public Lobber(int player, Func<int, int> random)
        : base(ComputerKind.Lobber, player, random, DecisionsOf(ComputerKind.Lobber))
    {
    }

    /// <inheritdoc cref="Lobber(int, Func{int, int})"/>
    public Lobber(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// [ORIGINAL] U129:06F6 (BOMB.EXE 0x03026), probe computer_wurf.py plan (cases 0–44): target selection while no plan
    /// is open, then always the direction to the target (which can set +5Eh of the own record back to 1), then the plan of
    /// shot 1, 2 or 3 and later, then U129:01D0.
    /// </summary>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Tank(Player);
        var n = context.Players;
        if (!Planned)
            SelectTarget(context, self, n);

        // [ORIGINAL] U129:091A–099A, also with an open plan.
        if (Target > n)
            Target = 1;
        if ((Target > Player && PlanDirection == -1) || (Target < Player && PlanDirection == 1))
            self.Field5E = 1;
        PlanDirection = Target > Player ? 1 : -1;

        if (self.Field5E == 1 && !Planned)
        {
            PlanAngle = 75;
            PlanPower = context.Random.Next(100) + 100;
            Planned = true;
        }

        if (self.Field5E == 2 && !Planned)
        {
            PlanAngle = 75;
            PlanPower = context.Random.Next(200) + 200;
            Planned = true;
        }

        if (self.Field5E > 2 && !Planned)
            Interpolate(context, self);

        return Execute(self);
    }

    /// <summary>[ORIGINAL] U129:0709–0917.</summary>
    private void SelectTarget(ComputerContext context, PlayfieldTank self, int n)
    {
        Target = Player;
        PlanWeapon = 1;
        if (Math.Abs(PlanDirection) != 1)
            PlanDirection = 1;
        var step = PlanDirection;
        // RealCmp(Random, 0.5); ja skips: the direction turns for Random <= 0.5.
        if (self.Field5E == 1 && context.Random.NextReal() <= Half)
            step = -step;

        if (self.Field5E < 3)
        {
            // [ORIGINAL] U129:0792–0814: the next living player of another team in the direction, cyclic.
            var guard = 0;
            do
            {
                if (++guard > n + 1)
                    throw new InvalidOperationException("[APPROX] U129:0792 loops forever when no opponent is left.");
                Target = Word(Target + step);
                if (Target > n)
                    Target = 1;
                if (Target < 1)
                    Target = n;
            }
            while (!IsOpponent(context, self, Target));

            return;
        }

        // [ORIGINAL] U129:081A–0917: the living opponent nearest to the last impact (entry +5Eh − 1); none leaves the
        // target on the own player.
        var last = context.Log.Entry(Player, Word(self.Field5E - 1)).X;
        var best = 32767L;
        for (var i = 1; i <= n; i++)
        {
            var distance = Distance(last, context.Tank(i).X);
            if (distance < best && i != Player && context.Tank(i).Active && context.Tank(i).Team != self.Team)
            {
                Target = i;
                best = distance;
            }
        }
    }

    /// <summary>
    /// [ORIGINAL] U129:0A3F–0E62: crosses at the impacts, power from the last two impacts (mod 32767 is the remainder of
    /// the LongInt division 12CE:0AB8), weapon by the miss of the second last one, all drawn between a save and a restore
    /// of the screen.
    /// </summary>
    private void Interpolate(ComputerContext context, PlayfieldTank self)
    {
        var drawings = context.Drawings;
        var log = context.Log;
        var target = context.Tank(Target);
        drawings.Add(ComputerDrawing.SaveScreen());
        drawings.Add(ComputerDrawing.SetColor(Player + 19));
        drawings.Add(ComputerDrawing.Circle(target.X, Word(target.Y - 2), 7));

        var shots = self.Field5E;
        var top = Word(shots - 2);
        var i = 1;
        long offset = 0;
        long miss = 0;
        for (; ; i++)
        {
            var jTop = Word(shots - 1);
            for (var j = i + 1; j <= jTop; j++)
            {
                var a = log.Entry(Player, i);
                var b = log.Entry(Player, j);
                drawings.Add(ComputerDrawing.Line(Word(a.X - 5), Word(a.Y - 5), Word(a.X + 5), Word(a.Y + 5)));
                drawings.Add(ComputerDrawing.Line(Word(a.X - 5), Word(a.Y + 5), Word(a.X + 5), Word(a.Y - 5)));
                var dx = Word(b.X - a.X);
                if (dx == 0)
                    dx = 1;
                long dp = Word(b.Power - a.Power);
                if (dp == 0)
                    dp = 1;
                var slope = Real48.FromInt32((int)dp) / Real48.FromInt32(dx);
                miss = Word(target.X - a.X);
                offset = (Real48.FromInt32((int)miss) * slope).Trunc() % 32767L;
                Planned = true;
            }

            if (i >= top)
                break;
        }

        PlanPower = Word((int)(log.Entry(Player, i).Power + offset));
        if (PlanPower < 0)
            PlanPower = Word(-PlanPower * 2);

        // [ORIGINAL] U129:0D66–0DD3: Abs of the LongInt miss (12CE:0B3E).
        var abs = Math.Abs(miss);
        if (abs > 5)
            PlanWeapon = 2;
        if (abs > 15)
            PlanWeapon = 3;
        if (abs > 30)
            PlanWeapon = 4;

        // [ORIGINAL] U129:0DD9–0E4E: 4 → 3 → 2 → 1 → 11 → 0 while there is no stock.
        while (self.Stock[PlanWeapon] < 1)
        {
            PlanWeapon = PlanWeapon switch
            {
                11 => 0,
                1 => 11,
                2 => 1,
                3 => 2,
                4 => 3,
                _ => AnyWeapon(self) ?? throw new InvalidOperationException(
                    $"[APPROX] U129:0DD9 loops forever for weapon {PlanWeapon} without stock."),
            };
        }

        drawings.Add(ComputerDrawing.RestoreScreen());
    }

    /// <summary>
    /// [APPROX] R9-D7: the first usable weapon of 12, 11, …, 2, null if there is none. The original goes on searching at 0
    /// forever (#484).
    /// </summary>
    private static int? AnyWeapon(PlayfieldTank self)
    {
        for (var weapon = 12; weapon >= 2; weapon--)
        {
            if (IsUsable(self, weapon))
                return weapon;
        }

        return null;
    }

    private bool IsOpponent(ComputerContext context, PlayfieldTank self, int number)
    {
        var t = context.Tank(number);
        return t.Active && number != Player && t.Team != self.Team;
    }

    /// <summary>|a − b| of 16-bit words as LongInt (cwd, xor, sub, cwd): −32768 stays negative.</summary>
    private static long Distance(int a, int b)
    {
        var d = (short)(a - b);
        return d == short.MinValue ? short.MinValue : Math.Abs(d);
    }

    private static int Word(int v) => unchecked((short)v);
}
