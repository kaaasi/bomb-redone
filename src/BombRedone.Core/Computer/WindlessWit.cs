using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// Windless Wit (kind 5, docs/analyse/runde.md section 6.5 C7, docs/analyse/computer.md section 9.3): picks a random
/// opponent, marks it with a cross of ellipses and solves the throw without wind for a random angle, up to 41 tries.
/// </summary>
public sealed class WindlessWit : Intelligence
{
    /// <summary>[ORIGINAL] Real48 constant at U129:197D (CX:SI:DI = CD7C:CCCC:4CCC): 0.05.</summary>
    private static readonly Real48 Twentieth = Real48.FromHex("7CCDCCCCCC4C");

    /// <summary>
    /// [ORIGINAL] U129:1612 (BOMB.EXE 0x03F42): init with the set {1, 2, 4}, player, kind 5 (computer.md section 2).
    /// </summary>
    public WindlessWit(int player, Func<int, int> random)
        : base(ComputerKind.WindlessWit, player, random, DecisionsOf(ComputerKind.WindlessWit))
    {
    }

    /// <inheritdoc cref="WindlessWit(int, Func{int, int})"/>
    public WindlessWit(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// [ORIGINAL] U129:1660 (BOMB.EXE 0x03F90), probe computer_wurf.py plan (Windless Wit cases): while no plan is open
    /// the target, the cross, then the tries; then U129:01D0.
    /// </summary>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Tank(Player);
        if (Planned)
            return Execute(self);

        // [ORIGINAL] U129:1673–1698: viewport copy UCC8:0006 (no drawing), screen into the save buffer.
        context.Drawings.Add(ComputerDrawing.SaveScreen());
        var target = PickTarget(this, context, self);
        DrawCross(context, Player, target, 2);
        context.Drawings.Add(ComputerDrawing.RestoreScreen());

        // [ORIGINAL] U129:182B–1A93: up to 41 tries (the loop ends when one fits or after try 41).
        var tries = 0;
        bool fits;
        do
        {
            fits = true;
            tries++;
            var x = Word(target.X - self.X);
            var y = Word(target.Y - self.Y);
            PlanDirection = x > 0 ? 1 : -1;
            PlanAngle = context.Random.Next(90);
            var a = PlanAngle;

            // Muzzle: X − Dir · (Cos(a) · 8), Y + Sin(a) · 8 − 1 (U129:18A9–1929).
            x = Word((Real48.FromInt32(x)
                      - Real48.FromInt32(PlanDirection) * (Real48.CosDegrees(a) * Eight)).Trunc());
            y = Word((Real48.FromInt32(y) + Real48.SinDegrees(a) * Eight).Trunc() - 1);

            // v² = |X · 0.05 · X / (Y + Tan(a) · |X|)|, v = Sqrt, w = Tan(a) · v (U129:192C–19DE).
            var tan = TanDegrees(a);
            var denominator = Real48.FromInt32(y) + tan * Real48.FromInt32(Word(Math.Abs(x)));
            var rx = Real48.FromInt32(x);
            var v = Real48.Sqrt(Abs(rx * Twentieth * rx / Divisor.NonZero(denominator)));
            var w = tan * v;
            var power = Real48.Distance(w * Fifty, v * Fifty).Trunc();

            // [APPROX] R8-D2: with the replaced denominator the power (about 354 · |X| / Cos(a), always below 2^31) can
            // exceed a word. It is limited to 32767 like the one of Wind Master (U129:2052) instead of cut to its low
            // word, so the check of the energy below sees that it is too much; as try 41 it ends as 10 · energy in
            // U129:01D0 like every other try 41 with too much power.
            PlanPower = denominator.IsZero ? Math.Min(power, short.MaxValue) : Word(power);

            // [ORIGINAL] U129:1A24–1A85: too flat for a target above, or more power than 10 · energy.
            // X = 0 has the power 0 and, with the replaced divisor, a slope steeper than every angle.
            var slope = Abs(Real48.FromInt32(y) / Divisor.NonZero(Real48.FromInt32(x)));
            if (tan < slope && y < 0)
                fits = false;
            if (unchecked((short)(10 * (ushort)self.Energy)) < PlanPower)
                fits = false;
        }
        while (!fits && tries <= 40);

        PlanWeapon = BestWeapon(self);
        Planned = true;
        return Execute(self);
    }

    internal static readonly Real48 Eight = Real48.FromInt32(8);

    internal static readonly Real48 Fifty = Real48.FromInt32(50);

    /// <summary>
    /// [ORIGINAL] U129:1698–16EE (Wind Master U129:1B98–1BEE): target +0Ch = Random(N) + 1 until it is alive, not the
    /// own player and of another team.
    /// </summary>
    internal static PlayfieldTank PickTarget(Intelligence self, ComputerContext context, PlayfieldTank own)
    {
        var guard = 0;
        while (true)
        {
            if (++guard > 100000)
                throw new InvalidOperationException("[APPROX] U129:1698 loops forever when no opponent is left.");
            self.Target = context.Random.Next(context.Players) + 1;
            var t = context.Tank(self.Target);
            if (t.Active && self.Target != self.Player && t.Team != own.Team)
                return t;
        }
    }

    /// <summary>
    /// [ORIGINAL] U129:16F0–1811 (Wind Master U129:1BF0–1D11, 10 rounds): SetColor(P + 19), then per round for
    /// c = −15..15 the ellipses (15, |c|) and (|c|, 15) around the target in colour P + 19 (UCC8:017D) and the same two
    /// copied back from the save buffer (UCC8:0687).
    /// </summary>
    internal static void DrawCross(ComputerContext context, int player, PlayfieldTank target, int rounds)
    {
        var d = context.Drawings;
        d.Add(ComputerDrawing.SetColor(player + 19));
        for (var k = 1; k <= rounds; k++)
        {
            for (var c = -15; c <= 15; c++)
            {
                var r = Math.Abs(c);
                d.Add(ComputerDrawing.Ellipse(target.X, target.Y, 15, r, player + 19));
                d.Add(ComputerDrawing.Ellipse(target.X, target.Y, r, 15, player + 19));
                d.Add(ComputerDrawing.CopyEllipse(target.X, target.Y, 15, r));
                d.Add(ComputerDrawing.CopyEllipse(target.X, target.Y, r, 15));
            }
        }
    }

    /// <summary>[ORIGINAL] U129:1A96–1AD3: weapon 11, replaced by every weapon 1..4 with stock (the highest wins).</summary>
    internal static int BestWeapon(PlayfieldTank self)
    {
        var weapon = 11;
        for (var i = 1; i <= 4; i++)
        {
            if (self.Stock[i] > 0)
                weapon = i;
        }

        return weapon;
    }

    /// <summary>[ORIGINAL] 0B25:00BD (BOMB.EXE 0x0C9AD): Sin(a) / Cos(a) of the degree table; 90° is runtime error 200.</summary>
    internal static Real48 TanDegrees(int degrees) => Real48.SinDegrees(degrees) / Real48.CosDegrees(degrees);

    /// <summary>and dh, 7Fh: the sign bit cleared.</summary>
    internal static Real48 Abs(Real48 value) => value.IsNegative ? -value : value;

    internal static int Word(int v) => unchecked((short)v);

    internal static int Word(long v) => unchecked((short)v);
}
