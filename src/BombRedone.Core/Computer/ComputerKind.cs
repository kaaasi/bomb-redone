namespace BombRedone.Core.Computer;

/// <summary>
/// Kind of a computer player (intelligence field +00h). The numbers are the indices of
/// <see cref="Setup.ComputerOpponents.Names"/>: O2:0078 (BOMB.OVR 0x00660) compares the player name with the names
/// 1..7 and calls the matching constructor.
/// </summary>
/// <remarks>
/// [ORIGINAL] docs/analyse/computer.md section 2 (probe computer.py init): constructor, VMT and target method per kind;
/// Twanger is U129:2192/2200, Wind Master U129:1B12/1B60.
/// </remarks>
public enum ComputerKind
{
    MrStupid = 1,
    Lobber = 2,
    Rifleman = 3,
    LobAndShoot = 4,
    WindlessWit = 5,
    Twanger = 6,
    WindMaster = 7,
}
