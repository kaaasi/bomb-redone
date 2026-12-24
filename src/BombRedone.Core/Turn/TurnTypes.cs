using BombRedone.Core.Playfield;

namespace BombRedone.Core.Turn;

/// <summary>Commands of the input routine O7:0EF7 (docs/analyse/runde.md section 6.2).</summary>
public enum TurnCommand
{
    None = 0,

    /// <summary>Angle a := a + r (r = direction).</summary>
    AnglePlus = 1,

    /// <summary>Angle a := a − r.</summary>
    AngleMinus = 2,

    PowerDown = 3,
    PowerUp = 4,
    Fire = 5,
    FlipDirection = 6,
    PreviousWeapon = 7,
    NextWeapon = 8,
    ToggleHerb = 9,
    ToggleVick = 10,
}

/// <summary>Where the turn waits for the host (the poll sites of the probe, docs/analyse/zug.md section 2).</summary>
public enum TurnPollSite
{
    /// <summary>Entry of the input routine O7:0EF7.</summary>
    Input,

    /// <summary>One pass of the cheat loop O7:0FA6.</summary>
    Cheat,

    /// <summary>Tank info O9:0866: until a key is in the BIOS buffer.</summary>
    InfoKey,

    /// <summary>Tank info O9:0875: until a mouse button is down.</summary>
    InfoMouse,

    /// <summary>Target selection O9:0B33: until a key is in the BIOS buffer.</summary>
    TargetKey,

    /// <summary>Target selection O9:0CE4: one pass of the click loop.</summary>
    TargetMouse,

    /// <summary>MIRV dialog, page 1 (pattern) with keys O4:15BE / mouse O4:16B1.</summary>
    MirvKey1,
    MirvMouse1,

    /// <summary>MIRV dialog, page 2 (detonation) with keys O4:18E8 / mouse O4:19FC.</summary>
    MirvKey2,
    MirvMouse2,
}

public enum TurnWaitKind
{
    /// <summary>The host updates <see cref="TurnInput"/> (one step of the input), then resumes.</summary>
    Poll,

    /// <summary>Crt.Delay(<see cref="TurnWait.Value"/> ms).</summary>
    Delay,

    /// <summary>Crt.Sound(<see cref="TurnWait.Value"/> Hz).</summary>
    Sound,

    /// <summary>Crt.NoSound.</summary>
    NoSound,

    /// <summary>
    /// A wait-for-release loop (O7:0EF7, docs/analyse/zug.md section 4): the routine spins until every key of
    /// <see cref="TurnWait.Keys"/> is up. The host resumes once the player has let go (and may update <see cref="TurnInput"/>
    /// before); the turn then clears the keys itself. A host without time (the probe) resumes at once.
    /// </summary>
    ReleaseKeys,

    /// <summary>
    /// A loop that waits until both mouse buttons are up (O7:0E97 before the shot, the bar fields of O7:0EF7, the MIRV
    /// pages O4:13D4); resumed like <see cref="ReleaseKeys"/>.
    /// </summary>
    ReleaseButtons,

    /// <summary>
    /// The original computes or draws for <see cref="TurnWait.Work"/> without Crt.Delay (#444). Core names the work and its size
    /// (<see cref="TurnWait.Value"/>), the host knows how long it takes; a host without time (the probe) goes on at once.
    /// </summary>
    Work,
}

/// <summary>What the original computes or draws in a turn between its delays (docs/analyse/zug.md section 9).</summary>
public enum TurnWork
{
    None,

    /// <summary>
    /// The input routine O7:0EF7 with a mouse button down, what it takes longer than with the keyboard (without a button it
    /// returns at once, without a delay).
    /// </summary>
    PollMouse,

    /// <summary>The next command of a computer (O7:15A0), without the planning before its first one.</summary>
    PollComputer,

    /// <summary>O7:07D9: barrel erased, turned and drawn again.</summary>
    Barrel,

    /// <summary>O7:0CD8: barrel erased and drawn to the other side.</summary>
    Flip,

    /// <summary>Angle or power written into the header; <see cref="TurnWait.Value"/>: its digits.</summary>
    Number,

    /// <summary>The arrow of the direction in the header.</summary>
    Arrow,

    /// <summary>O7:0569: the next weapon with its 16 colour steps.</summary>
    Weapon,

    /// <summary>O7:069C: Herb or Vick on or off.</summary>
    Guidance,
}

/// <summary>What the turn coroutine yields to its host.</summary>
public readonly record struct TurnWait(TurnWaitKind Kind, TurnPollSite Site = TurnPollSite.Input, int Value = 0,
    IReadOnlyList<int>? Keys = null, TurnWork Work = TurnWork.None)
{
    public static TurnWait Poll(TurnPollSite site) => new(TurnWaitKind.Poll, site);

    public static TurnWait Delay(int ms) => new(TurnWaitKind.Delay, Value: ms);

    public static TurnWait Sound(int hz) => new(TurnWaitKind.Sound, Value: hz);

    public static TurnWait NoSound { get; } = new(TurnWaitKind.NoSound);

    public static TurnWait ReleaseKeys(IReadOnlyList<int> scancodes) => new(TurnWaitKind.ReleaseKeys, Keys: scancodes);

    public static TurnWait ReleaseButtons { get; } = new(TurnWaitKind.ReleaseButtons);

    public static TurnWait Compute(TurnWork work, int size = 0) => new(TurnWaitKind.Work, Value: size, Work: work);
}

/// <summary>Options the turn reads.</summary>
/// <param name="Sound">Sound effects (DS:E8B3).</param>
/// <param name="Delay">TS, the delay after every input poll in ms (DS:E8C4).</param>
/// <param name="TeamPlay">Team play (DS:E8BC): the tank info shows the team name.</param>
public sealed record TurnSettings(bool Sound = false, int Delay = 8, bool TeamPlay = false);

/// <summary>
/// The player record fields of the turn beyond <see cref="PlayfieldTank"/> (docs/formate/spielstand.md): name, team name,
/// the turn counter. Stocks, guidance and target are those of the tank. Kept here until the game flow merges the record
/// (spur runde).
/// </summary>
public sealed class TurnPlayer
{
    public const int Weapons = 18, Laser = 5, Mirv = 7;

    public TurnPlayer(PlayfieldTank tank, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(tank);
        Tank = tank;
        Name = name ?? "Player " + tank.Number.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    public PlayfieldTank Tank { get; }

    public int Number => Tank.Number;

    /// <summary>Name (+01h).</summary>
    public string Name { get; set; }

    /// <summary>Team name shown in the tank info with team play.</summary>
    public string TeamName { get; set; } = "";

    /// <summary>
    /// Guidance stock (+2Ah Herb for <paramref name="kind"/> 0, +2Ch Vick for 1). Stocks, guidance (+26h) and target (+28h)
    /// live in <see cref="Tank"/> only (spur waffen, docs/arbeitspakete.md); the shot takes one per shot (O4:01B7).
    /// </summary>
    public int GuidanceStock(int kind) => kind == 0 ? Tank.Herbs : Tank.Vicks;

    /// <summary>Turns taken (+70h).</summary>
    public int Turns { get; set; }

    /// <summary>The intelligence of a computer player (DS:3BE8 + 4i), null for a human.</summary>
    public Computer.Intelligence? Computer { get; set; }

    /// <summary>Money spent (+17h); cash = score − spent.</summary>
    public int Spent { get; set; }

    /// <summary>Games won (+6Ah).</summary>
    public int Wins { get; set; }

    /// <summary>
    /// Stocks of a new player record. [ORIGINAL] measured with the probe (zug.py, records after O2:0216): Lead Ball 100,
    /// weapon 1 30, weapon 11 100, everything else 0; chosen weapon 1.
    /// </summary>
    public void SetDefaultStocks()
    {
        Array.Clear(Tank.Stock);
        Tank.Stock[0] = 100;
        Tank.Stock[1] = 30;
        Tank.Stock[11] = 100;
        Tank.Herbs = 0;
        Tank.Vicks = 0;
        Tank.Weapon = 1;
    }
}

/// <summary>
/// The screen side of the turn (BGI text, windows); the UI implements it (Teil 3). Core calls it in the order of the
/// original; field pixels and the DAC are drawn by Core itself.
/// </summary>
public interface ITurnView
{
    /// <summary>O4:482C–4910: name bar and wind line of the header.</summary>
    void TurnStarted(TurnPlayer player);

    /// <summary>O7:0424–0537: the fields angle, power, direction and energy.</summary>
    void DrawFields(TurnPlayer player);

    void DrawAngle(TurnPlayer player);

    void DrawPower(TurnPlayer player);

    void DrawDirection(TurnPlayer player);

    /// <summary>O9:0040 window for <paramref name="shown"/> (the screen is saved first).</summary>
    void ShowTankInfo(TurnPlayer shown, IReadOnlyList<TurnPlayer> players);

    /// <summary>O9:08AD: the screen is restored.</summary>
    void CloseTankInfo();

    /// <summary>O9:09FC / 0C0F: the bar of the target selection (keyboard: with the current target).</summary>
    void ShowTargetBar(TurnPlayer shooter, bool mouse);

    /// <summary>O9:0ABD: "Current Target:" with the target's name.</summary>
    void DrawTarget(TurnPlayer shooter, TurnPlayer target);

    /// <summary>O9:0DB4: the screen is restored.</summary>
    void CloseTargetBar();

    /// <summary>O4:13F3 / 17A2: a page of the MIRV dialog (1 pattern, 2 detonation).</summary>
    void ShowMirvPage(int page);

    /// <summary>O4:19C4 / 1AB9: the screen is restored.</summary>
    void CloseMirv();

    /// <summary>
    /// Colour the view shows at (<paramref name="x"/>, <paramref name="y"/>) where it differs from the screen buffer of
    /// Core (header text such as the name of the player, open windows); null where the buffer of Core is what is shown.
    /// Only reads, never draws.
    /// </summary>
    byte? ShownPixel(int x, int y);

    /// <summary>
    /// What the intelligence of <paramref name="player"/> drew while it planned (docs/analyse/computer.md section 9), in
    /// order; it saves the screen first and restores it at the end. Views that show the screen replay it with
    /// <see cref="Computer.ComputerCanvas"/>.
    /// </summary>
    void ComputerDrew(TurnPlayer player, IReadOnlyList<Computer.ComputerDrawing> drawings)
    {
    }
}

/// <summary>A view that draws nothing (tests of Core, the computer).</summary>
public sealed class NullTurnView : ITurnView
{
    public static NullTurnView Instance { get; } = new();

    public void TurnStarted(TurnPlayer player) { }

    public void DrawFields(TurnPlayer player) { }

    public void DrawAngle(TurnPlayer player) { }

    public void DrawPower(TurnPlayer player) { }

    public void DrawDirection(TurnPlayer player) { }

    public void ShowTankInfo(TurnPlayer shown, IReadOnlyList<TurnPlayer> players) { }

    public void CloseTankInfo() { }

    public void ShowTargetBar(TurnPlayer shooter, bool mouse) { }

    public void DrawTarget(TurnPlayer shooter, TurnPlayer target) { }

    public void CloseTargetBar() { }

    public void ShowMirvPage(int page) { }

    public void CloseMirv() { }

    public byte? ShownPixel(int x, int y) => null;
}
