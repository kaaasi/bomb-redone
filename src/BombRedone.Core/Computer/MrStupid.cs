using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// Mr. Stupid (kind 1, docs/analyse/runde.md section 6.5 C3, docs/analyse/computer.md section 4): shoots in a random
/// direction without looking at targets or wind.
/// </summary>
public sealed class MrStupid : Intelligence
{
    /// <summary>[ORIGINAL] U129:050A (BOMB.EXE 0x02E3A): init with the set U129:04EA = {1, 2, 4}, player, kind 1.</summary>
    public MrStupid(int player, Func<int, int> random)
        : base(ComputerKind.MrStupid, player, random, DecisionsOf(ComputerKind.MrStupid))
    {
    }

    /// <inheritdoc cref="MrStupid(int, Func{int, int})"/>
    public MrStupid(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// [ORIGINAL] U129:0578 (BOMB.EXE 0x02EA8), probe computer.py plan/zug: while no plan is open, weapon 11 (Hand
    /// Grenade) or the highest of 1..4 with stock, angle Random(90); with a bouncing wall (Sticky, Elastic, Accelerate:
    /// set U129:0558) direction Random(3) − 1 until ±1 and power Random(5000) + 20, otherwise direction +1 for players up
    /// to N div 2, −1 above, and power Random(300) + 20. Then U129:01D0.
    /// </summary>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var tank = context.Tank(Player);
        if (!Planned)
        {
            PlanWeapon = 11;
            for (var w = 1; w <= 4; w++)
            {
                if (tank.Stock[w] > 0)
                    PlanWeapon = w;
            }

            PlanAngle = context.Random.Next(90);
            if (context.Wall is WallKind.Sticky or WallKind.Elastic or WallKind.Accelerate)
            {
                do
                {
                    PlanDirection = context.Random.Next(3) - 1;
                }
                while (Math.Abs(PlanDirection) != 1);

                PlanPower = context.Random.Next(5000) + 20;
            }
            else
            {
                PlanDirection = context.Players / 2 >= Player ? 1 : -1;
                PlanPower = context.Random.Next(300) + 20;
            }

            Planned = true;
        }

        return Execute(tank);
    }
}
