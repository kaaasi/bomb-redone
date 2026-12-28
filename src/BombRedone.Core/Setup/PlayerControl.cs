namespace BombRedone.Core.Setup;

/// <summary>
/// Who controls a player: the word array DS:E5A6 (index = player number) of the original.
/// [ORIGINAL] O2:0216 (BOMB.OVR 0x007FE) sets 1 for every player; O2:509C (BOMB.OVR 0x05684) sets 0 for players above
/// the player count; the player selection O2:52DD sets 1, 2 or 3 (BOMB.OVR 0x05F40, 0x05F8C, 0x05FD8).
/// </summary>
public enum PlayerControl
{
    /// <summary>Not playing (players above the count chosen in the main menu).</summary>
    None = 0,

    /// <summary>"KEYBOARD".</summary>
    Keyboard = 1,

    /// <summary>"MOUSE".</summary>
    Mouse = 2,

    /// <summary>"COMPUTER".</summary>
    Computer = 3,

    /// <summary>
    /// [APPROX] "GAMEPAD", only in the remake (decision R9-D5 = C). The turn runs like that of the keyboard; without a gamepad the
    /// keyboard steers. A saved game with such a player does not suit the original, which knows no value 4.
    /// </summary>
    Gamepad = 4,
}
