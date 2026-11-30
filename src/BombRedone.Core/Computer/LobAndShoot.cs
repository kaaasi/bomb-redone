using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// Lob &amp; Shoot (kind 4, docs/analyse/runde.md section 6.5 C6, docs/analyse/computer.md section 10.2): plans with a
/// helper Rifleman when the round has wall 1–3, otherwise with a helper Lobber.
/// </summary>
public sealed class LobAndShoot : Intelligence, ISightLines
{
    /// <summary>[ORIGINAL] U129:1466 (BOMB.EXE 0x03D96): init with the set {1, 2, 4}, player, kind 4.</summary>
    public LobAndShoot(int player, Func<int, int> random)
        : base(ComputerKind.LobAndShoot, player, random, DecisionsOf(ComputerKind.LobAndShoot))
    {
    }

    /// <inheritdoc cref="LobAndShoot(int, Func{int, int})"/>
    public LobAndShoot(int player, TurboPascalRandom random)
        : this(player, (random ?? throw new ArgumentNullException(nameof(random))).Next)
    {
    }

    /// <summary>
    /// The values of the helper Rifleman of the last plan with wall 1–3 (index 0 unused), all 0 after a plan with the
    /// Lobber. [ORIGINAL] probe computer_sicht.py runde, rounds 9–12: the words +16h.. after the plan show exactly these
    /// (docs/analyse/computer.md section 10.2); how they get there was not traced, no reader is known.
    /// </summary>
    public IReadOnlyList<short> Values { get; private set; } = new short[11];

    /// <summary>
    /// The sight lines of the helper Rifleman of the last plan (one drawing, restored at U129:1424); empty after a plan
    /// with the Lobber, whose circle and crosses go to <see cref="ComputerContext.Drawings"/> like those of the Lobber
    /// itself.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<(int Address, byte Color)>> Drawings { get; private set; } = [];

    /// <inheritdoc/>
    public int Plans { get; private set; }

    /// <summary>The command of the helper in the last plan with a helper (dropped by the original), null before.</summary>
    public TurnCommand? HelperCommand { get; private set; }

    /// <summary>
    /// [ORIGINAL] U129:14D4 (BOMB.EXE 0x03E04), probe computer_sicht.py runde (rounds 9–12). While no plan is open: wall
    /// of the round in the set U129:14B4 = {1, 2, 3} → helper Rifleman (constructor U129:0E9C, U129:150A), otherwise
    /// helper Lobber (U129:06A8, U129:157E), each with Self = nil and the player +10h; its init draws Random(4). Move of
    /// the first 12h bytes of the table object DS:3BE8 + 4 · player into the helper (the kind 4 included), its target
    /// method with its own U129:01D0 (command dropped, U129:153B/15AF), the 12h bytes back, Done with dispose (VMT +8).
    /// Then U129:01D0 of the own object (U129:15E6).
    /// </summary>
    /// <remarks>
    /// The init of the helper sets DS:47AE/47B4 to −1 (section 10.2); the Lobber port does not read them (rounds 9–11 match
    /// the probe all the same), so nothing is reset here.
    /// </remarks>
    public override TurnCommand NextCommand(ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Planned)
        {
            Intelligence helper = context.Wall is WallKind.Sticky or WallKind.Elastic or WallKind.Accelerate
                ? new Rifleman(Player, context.Random.Next)
                : new Lobber(Player, context.Random.Next);
            HelperCommand = PlanThrough(helper, context);
            var sight = helper as ISightLines;
            Values = sight?.Values ?? new short[11];
            Drawings = sight?.Drawings ?? [];
            Plans++;
        }

        return Execute(context.Tank(Player));
    }
}
