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
    /// Constructor of the kind (O2:0078 with Self = nil): the common init with the set of the kind.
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
        ComputerKind.Rifleman => new Rifleman(player, random),
        ComputerKind.Twanger => new Twanger(player, random),
        ComputerKind.Lobber => new Lobber(player, random),
        ComputerKind.WindlessWit => new WindlessWit(player, random),
        ComputerKind.WindMaster => new WindMaster(player, random),
        ComputerKind.LobAndShoot => new LobAndShoot(player, random),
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
    /// [APPROX] R9-D7: the search passes over a laser with at most 100. The original takes it; the turn does not (O7:0EF7), so
    /// it never ends (#484). Only a laser that is the weapon of the record already stays, as in the original.
    /// </summary>
    public TurnCommand Execute(PlayfieldTank tank)
    {
        ArgumentNullException.ThrowIfNull(tank);
        var guard = 0;
        while (!IsUsable(tank, PlanWeapon) && !(tank.Stock[PlanWeapon] > 0 && tank.Weapon == PlanWeapon))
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

    /// <summary>The turn can shoot the weapon: stock, the laser from 101 (O7:0EF7, <see cref="TurnSession"/>).</summary>
    protected static bool IsUsable(PlayfieldTank tank, int weapon)
    {
        ArgumentNullException.ThrowIfNull(tank);
        return tank.Stock[weapon] > (weapon == TurnPlayer.Laser ? 100 : 0);
    }

    /// <summary>
    /// The helper mechanism of Lob &amp; Shoot and Twanger (docs/analyse/runde.md section 6.5 C6, docs/analyse/computer.md
    /// section 10.2). [ORIGINAL] U129:14D4 (BOMB.EXE 0x03E04) while no plan is open: construct a helper of
    /// <paramref name="helperKind"/> for the same player (its init draws Random(4)!), then <see cref="PlanThrough"/>;
    /// then U129:01D0 of the owner.
    /// </summary>
    /// <remarks>
    /// The original uses Rifleman and Lobber as helpers (<see cref="LobAndShoot"/>, <see cref="Twanger"/>, compared with
    /// the probe computer_sicht.py runde); this general form takes any kind. The table object is the owner itself (the
    /// game installs each intelligence there, O2:0078). Test aid: the game does not call it, Lob &amp; Shoot and Twanger
    /// call <see cref="PlanThrough"/> themselves to keep the helper (its command and sight lines); the tests of the
    /// helper mechanism (IntelligenceTests) use this form with any helper kind (#239).
    /// </remarks>
    public TurnCommand PlanWithHelper(ComputerKind helperKind, ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        if (!Planned)
            PlanThrough(Create(helperKind, Player, context.Random.Next), context);

        return Execute(context.Tank(Player));
    }

    /// <summary>
    /// [ORIGINAL] U129:14D4–15E6 (Lob &amp; Shoot; helper made at U129:150A/157E, its command dropped at U129:153B/15AF),
    /// U129:2EC6–2F35 (Twanger): move the first 12h bytes of the table object
    /// DS:3BE8 + 4 · player into the constructed <paramref name="helper"/> (the kind of the owner included), call its
    /// target method with its own U129:01D0 (the command is dropped, the record may already be stepped), move the 12h
    /// bytes back; the caller disposes the helper. Returns the dropped command of the helper.
    /// </summary>
    protected TurnCommand PlanThrough(Intelligence helper, ComputerContext context)
    {
        ArgumentNullException.ThrowIfNull(helper);
        helper.CopyFieldsFrom(this);
        var command = helper.NextCommand(context);
        CopyFieldsFrom(helper);
        return command;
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
