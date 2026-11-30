using BombRedone.Core.Numerics;
using BombRedone.Core.Turn;
using static BombRedone.Core.Computer.WindlessWit;

namespace BombRedone.Core.Computer;

/// <summary>
/// Wind Master (kind 7, docs/analyse/runde.md section 6.5 C8, docs/analyse/computer.md section 9.7): like Windless Wit,
/// but the angle is Random(180) and the throw is solved with the wind of the round, up to 41 tries.
/// </summary>
public sealed class WindMaster : Intelligence
{
    /// <summary>[ORIGINAL] Real48 constant at U129:1E18 (CD7C:CCCC:CCCC): −0.05.</summary>
    private static readonly Real48 MinusTwentieth = Real48.FromHex("7CCDCCCCCCCC");

    /// <summary>[ORIGINAL] U129:1E80 (0080:0000:0000): 0.5.</summary>
    private static readonly Real48 Half = Real48.FromHex("800000000000");

    /// <summary>[ORIGINAL] U129:1E8C (008D:0000:1C40): 5000.</summary>
    private static readonly Real48 FiveThousand = Real48.FromHex("8D000000401C");

    /// <summary>[ORIGINAL] U129:1D3A (008A:0000:7A00): 1000, the power of a try that fails before the solution.</summary>
    private static readonly Real48 Thousand = Real48.FromHex("8A000000007A");

    /// <summary>[ORIGINAL] U129:2052 and U129:2079 (008F:0000:7FFE and FFFE): ±32767.</summary>
    private static readonly Real48 MaxPower = Real48.FromHex("8F000000FE7F");

    private static readonly Real48 MinPower = Real48.FromHex("8F000000FEFF");

    /// <summary>[ORIGINAL] U129:1B12 (BOMB.EXE 0x04442): init with the set {1, 2, 4}, player, kind 7.</summary>
    public WindMaster(int player, Func<int, int> random)
        : base(ComputerKind.WindMaster, player, random, DecisionsOf(ComputerKind.WindMaster))
    {
    }

    /// <inheritdoc cref="WindMaster(int, Func{int, int})"/>
    public WindMaster(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// [ORIGINAL] U129:1B60 (BOMB.EXE 0x04490), probe computer_wurf.py plan (Wind Master cases): while no plan is open
    /// the target, ten rounds of the cross (no restore of the whole screen afterwards), then the tries; then U129:01D0.
    /// </summary>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var self = context.Tank(Player);
        if (Planned)
            return Execute(self);

        // [ORIGINAL] U129:1B73–1B98: viewport copy UCC8:0006 (no drawing), screen into the save buffer.
        context.Drawings.Add(ComputerDrawing.SaveScreen());
        var target = PickTarget(this, context, self);
        DrawCross(context, Player, target, 10);

        // [ORIGINAL] U129:1D3A–2113: up to 41 tries.
        var tries = 0;
        bool fits;
        do
        {
            var power = Thousand;
            fits = true;
            tries++;
            var x = Word(target.X - self.X);
            var y = Word(target.Y - self.Y);
            PlanAngle = context.Random.Next(180);
            var a = PlanAngle;

            // Muzzle: X − Cos(a) · 8, Y + Sin(a) · 8 − 1 (U129:1DAA–1E15).
            x = Word((Real48.FromInt32(x) - Real48.CosDegrees(a) * Eight).Trunc());
            y = Word((Real48.FromInt32(y) + Real48.SinDegrees(a) * Eight).Trunc() - 1);

            var rx = Real48.FromInt32(x);
            var ry = Real48.FromInt32(Word(-y));
            var sin = Real48.SinDegrees(a);
            var cos = Real48.CosDegrees(a);
            var wind = Real48.FromInt32(context.Wind) * Half / FiveThousand;

            // [ORIGINAL] U129:1EA2–1F1C: no solution for Sin = 0, Cos = 0 or a zero denominator.
            if (Real48.Compare(sin, Real48.Zero) == 0)
                fits = false;
            if (Real48.Compare(cos, Real48.Zero) == 0)
                fits = false;
            if (Real48.Compare(wind * sin - MinusTwentieth * cos, Real48.Zero) == 0)
                fits = false;

            if (fits)
            {
                // [ORIGINAL] U129:1F29–2027: t² = (X · Sin − Y · Cos) / (W · Sin − g · Cos), t² > 0;
                // power = (X − W · t²) / (Sqrt(t²) · Cos).
                var denominator = wind * sin - MinusTwentieth * cos;
                var square = (rx * sin - ry * cos) / denominator;
                if (Real48.Compare(square, Real48.Zero) <= 0)
                    fits = false;
                if (fits)
                    power = (rx - wind * square) / (Real48.Sqrt(square) * cos);
            }

            // [ORIGINAL] U129:202A–20A8: · 50, limited to ±32767.
            power *= Fifty;
            if (Real48.Compare(power, MaxPower) > 0)
                power = MaxPower;
            if (Real48.Compare(power, MinPower) < 0)
                power = MinPower;
            PlanPower = Word(power.Trunc());

            // [ORIGINAL] U129:20AC–2105: direction from the angle, then the checks of power and energy.
            PlanDirection = 1;
            if (PlanAngle > 90)
            {
                PlanAngle = 180 - PlanAngle;
                PlanDirection = -1;
            }

            if (PlanPower < 0)
                fits = false;
            if (unchecked((short)(10 * (ushort)self.Energy)) < PlanPower)
                fits = false;
        }
        while (!fits && tries <= 40);

        PlanWeapon = BestWeapon(self);
        Planned = true;
        return Execute(self);
    }
}
