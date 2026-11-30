using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Computer;

/// <summary>
/// The object of a computer player (Turbo Pascal object of unit U0129, docs/analyse/runde.md section 6.5,
/// docs/analyse/computer.md): the plan of the next shot and the decision for the shop. The game asks it for one command
/// per call of the input routine (O7:0EF7, control 3: virtual method +4); every kind plans when no plan is open and then
/// turns the plan into a command (<see cref="Execute"/>, U129:01D0).
/// </summary>
/// <remarks>
/// Layout (14h bytes, docs/formate/spielstand.md "Intelligenz"): +00h kind, +02h plan open (byte), +03h power, +05h angle,
/// +07h direction, +09h weapon, +0Bh byte (unused), +0Ch target, +0Eh decision for the shop, +10h player, +12h VMT. The
/// first 12h bytes are what the helper mechanism copies (<see cref="PlanWithHelper"/>).
/// </remarks>
public abstract class Intelligence
{
    /// <summary>
    /// [ORIGINAL] U129:0000 (BOMB.EXE 0x02930): the common init every constructor calls with the set of the kind.
    /// Plan, target values and +0Bh 0, target −1, then the decision +0Eh = Random(4) + 1 until it lies in
    /// <paramref name="decisions"/>; the constructor then sets the player (U129:01BF) and the kind.
    /// </summary>
    /// <remarks>
    /// The init also sets the globals DS:47AE and DS:47B4 to the Real −1; their readers are the kinds of Welle 2 and they
    /// are not modelled here.
    /// </remarks>
    /// <param name="random">Turbo Pascal Random(n) of the game (called with n = 4).</param>
    protected Intelligence(ComputerKind kind, int player, Func<int, int> random, IReadOnlySet<int> decisions)
    {
        ArgumentNullException.ThrowIfNull(random);
        ArgumentNullException.ThrowIfNull(decisions);
        Target = -1;
        int d;
        do
        {
            var pick = random(4);
            if (pick is < 0 or > 3)
                throw new InvalidOperationException($"Random(4) returned {pick}.");
            d = pick + 1;
        }
        while (!decisions.Contains(d));

        Decision = d;
        Player = player;
        Kind = kind;
    }

    /// <summary>+00h: the kind (written last by the constructor; copied with the helper mechanism).</summary>
    public ComputerKind Kind { get; set; }

    /// <summary>+02h: a plan is open (set by the planning, cleared by the fire command).</summary>
    public bool Planned { get; set; }

    /// <summary>+03h: power of the plan.</summary>
    public int PlanPower { get; set; }

    /// <summary>+05h: angle of the plan.</summary>
    public int PlanAngle { get; set; }

    /// <summary>+07h: direction of the plan (±1).</summary>
    public int PlanDirection { get; set; }

    /// <summary>+09h: weapon of the plan.</summary>
    public int PlanWeapon { get; set; }

    /// <summary>+0Bh: byte, set to 0 by the init; no reader found.</summary>
    public int Field0B { get; set; }

    /// <summary>+0Ch: target player of the guidance (U129:01A6 gives it to the target selection O9:092E), −1 none.</summary>
    public int Target { get; set; }

    /// <summary>+0Eh: decision for the shop 1..4 (U129:018D gives it to O3:0E1F; 0 never buys).</summary>
    public int Decision { get; set; }

    /// <summary>+10h: number of the record the intelligence reads (U129:01BF; the shuffle O3:0000 sets it too).</summary>
    public int Player { get; set; }

    /// <summary>
    /// The decisions of the init per kind. [ORIGINAL] the set constants of the constructors (Mr. Stupid U129:04EA,
    /// BOMB.EXE 0x02E1A) and the probe (computer.py init, docs/analyse/computer.md section 2): Rifleman and Twanger
    /// {1..4}, the others {1, 2, 4}.
    /// </summary>
    public static IReadOnlySet<int> DecisionsOf(ComputerKind kind) =>
        kind is ComputerKind.Rifleman or ComputerKind.Twanger ? AllDecisions : NoThree;

    private static readonly HashSet<int> AllDecisions = [1, 2, 3, 4];
    private static readonly HashSet<int> NoThree = [1, 2, 4];

    /// <summary>
    /// Constructor of the kind (O2:0078 with Self = nil): the common init with the set of the kind. Kinds without a port
    /// of their target method yet exist (their init is the same and belongs to saved games and the shop) but cannot plan.
    /// </summary>
    public static Intelligence Create(ComputerKind kind, int player, TurboPascalRandom random)
    {
        ArgumentNullException.ThrowIfNull(random);
        return Create(kind, player, random.Next);
    }

    /// <inheritdoc cref="Create(ComputerKind, int, TurboPascalRandom)"/>
    public static Intelligence Create(ComputerKind kind, int player, Func<int, int> random) => kind switch
    {
        ComputerKind.MrStupid => new MrStupid(player, random),
        ComputerKind.Lobber => new Lobber(player, random),
        ComputerKind.WindlessWit => new WindlessWit(player, random),
        ComputerKind.WindMaster => new WindMaster(player, random),
        >= ComputerKind.Lobber and <= ComputerKind.WindMaster => new PendingIntelligence(kind, player, random),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Kinds are 1..7."),
    };

    /// <summary>
    /// Virtual method +4 (the target method of the kind): the next command of the turn. Every kind plans only while
    /// <see cref="Planned"/> is false and then calls <see cref="Execute"/>.
    /// </summary>
    public abstract TurnCommand NextCommand(ComputerContext context);

    /// <summary>
    /// [ORIGINAL] U129:01D0 (BOMB.EXE 0x02B00, docs/analyse/runde.md section 6.5 C2, probe computer.py befehl): one
    /// command per call from the plan. A plan weapon without stock goes down (below 0 to 12) until one has stock; the plan
    /// power is cut to 10 · energy, for the laser to its stock, and to at least 0. The command is 5 (fire), then angle
    /// (1/2 by direction), power (3/4), direction (6), weapon (8) – the last one wins. Power steps of 100 and 10 are made
    /// here on the record (± 90, ± 9) before the turn adds its ± 1. Fire clears the plan.
    /// </summary>
    public TurnCommand Execute(PlayfieldTank tank)
    {
        ArgumentNullException.ThrowIfNull(tank);
        var guard = 0;
        while (tank.Stock[PlanWeapon] < 1)
        {
            PlanWeapon--;
            if (PlanWeapon < 0)
                PlanWeapon = 12;
            if (++guard > TurnPlayer.Weapons)
                throw new InvalidOperationException("[APPROX] U129:01D6 loops forever when no weapon 0..12 has stock.");
        }

        // mul word: the low word of 10 · energy, compared signed (cmp ax,[es:di+3]; jnl).
        var limit = unchecked((short)(10 * (ushort)tank.Energy));
        if (limit < PlanPower)
            PlanPower = limit;
        if (PlanWeapon == TurnPlayer.Laser && tank.Stock[TurnPlayer.Laser] < PlanPower)
            PlanPower = tank.Stock[TurnPlayer.Laser];
        if (PlanPower < 0)
            PlanPower = 0;

        var command = TurnCommand.Fire;
        // Trunc((dir − 1) / 2) with Real division: 0 for direction +1, −1 for −1.
        var half = (tank.Direction - 1) / 2;
        if (tank.Angle < PlanAngle)
            command = (TurnCommand)(1 - half);
        if (tank.Angle > PlanAngle)
            command = (TurnCommand)(half + 2);
        if (tank.Power > PlanPower)
            command = TurnCommand.PowerDown;
        if (tank.Power < PlanPower)
            command = TurnCommand.PowerUp;
        if (tank.Direction != PlanDirection)
            command = TurnCommand.FlipDirection;
        if (tank.Weapon != PlanWeapon)
            command = TurnCommand.NextWeapon;

        if (command == TurnCommand.PowerDown && Word(tank.Power - PlanPower) > 99)
            tank.Power = Word(tank.Power - 90);
        if (command == TurnCommand.PowerDown && Word(tank.Power - PlanPower) > 9)
            tank.Power = Word(tank.Power - 9);
        if (command == TurnCommand.PowerUp && Word(PlanPower - tank.Power) > 99)
            tank.Power = Word(tank.Power + 90);
        if (command == TurnCommand.PowerUp && Word(PlanPower - tank.Power) > 9)
            tank.Power = Word(tank.Power + 9);
        if (command == TurnCommand.Fire)
            Planned = false;
        return command;
    }

    /// <summary>
    /// The helper mechanism of Lob &amp; Shoot and Wind Master (docs/analyse/runde.md section 6.5 C6). [ORIGINAL] U129:14D4
    /// (BOMB.EXE 0x03E04) while no plan is open: construct a helper of <paramref name="helperKind"/> for the same player
    /// (its init draws Random(4)!), move the first 12h bytes of the table object DS:3BE8 + 4 · player into it, call its
    /// target method (the command is dropped), move the 12h bytes back, dispose the helper; then U129:01D0 of the owner.
    /// </summary>
    /// <remarks>
    /// [APPROX] Until Welle 2 the only kind that can plan as a helper is Mr. Stupid, which the original never uses as one
    /// (R4-D4 = D); the copy itself follows the original. The table object is the owner itself (the game installs each
    /// intelligence there, O2:0078).
    /// </remarks>
    public TurnCommand PlanWithHelper(ComputerKind helperKind, ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Planned)
        {
            var helper = Create(helperKind, Player, context.Random.Next);
            helper.CopyFieldsFrom(this);
            helper.NextCommand(context);
            CopyFieldsFrom(helper);
        }

        return Execute(context.Tank(Player));
    }

    /// <summary>Move of the first 12h bytes (12CE:0566): every field except the VMT, the kind and the player included.</summary>
    internal void CopyFieldsFrom(Intelligence other)
    {
        ArgumentNullException.ThrowIfNull(other);
        Kind = other.Kind;
        Planned = other.Planned;
        PlanPower = other.PlanPower;
        PlanAngle = other.PlanAngle;
        PlanDirection = other.PlanDirection;
        PlanWeapon = other.PlanWeapon;
        Field0B = other.Field0B;
        Target = other.Target;
        Decision = other.Decision;
        Player = other.Player;
    }

    private static int Word(int v) => unchecked((short)v);
}

/// <summary>
/// A kind of Welle 2 whose target method is not ported yet: created with the common init only.
/// </summary>
public sealed class PendingIntelligence : Intelligence
{
    internal PendingIntelligence(ComputerKind kind, int player, Func<int, int> random)
        : base(kind, player, random, DecisionsOf(kind))
    {
    }

    public override TurnCommand NextCommand(ComputerContext context) =>
        throw new NotSupportedException(
            $"Computer kind {Kind} plans from Welle 2 of round 4 (docs/arbeitspakete.md, docs/analyse/runde.md section 6.5).");
}
