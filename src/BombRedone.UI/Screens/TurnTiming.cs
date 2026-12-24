using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>
/// How long the original computes and draws in a turn between its delays (#444, R7-D13 = B), as <see cref="ShotTiming"/> does
/// for the pictures of a shot. It comes on top of Delay(TS) and the tones of 10 ms.
/// </summary>
/// <remarks>
/// [APPROX] Instructions of the original code counted in the probe, 3000 per millisecond (DOSBox <c>cycles=fixed 3000</c>,
/// docs/analyse/zug.md section 9). The recordings of the original agree: 23.4 ms per step of the angle and 20.6 to 21.1 of
/// the power with sound (s7_01, probe 23.2 and 20.6 to 21.0), 15.36 and 12.62 ms for a computer (1302 steps), 5.45 ms without
/// sound (s10_13). The 0.04 ms of the input routine O7:0EF7 are part of the last work of each command; a pass without a key
/// is left at Delay(TS) alone (0.5 % shorter, nothing is seen or heard in it).
/// </remarks>
internal static class TurnTiming
{
    /// <summary>Time of a wait of the kind <see cref="TurnWaitKind.Work"/>.</summary>
    public static TimeSpan Time(TurnWait wait) => TimeSpan.FromMilliseconds(wait.Work switch
    {
        TurnWork.PollMouse => 0.21,
        TurnWork.PollComputer => 0.12,          // 0.03 to 0.30, depending on the kind and the direction
        TurnWork.Barrel => 3.4,
        TurnWork.Flip => 3.4,                   // 1.4 for a level barrel, 2.1 for an upright one
        TurnWork.Number => 0.29 + 0.77 * wait.Value,
        TurnWork.Arrow => 0.84,
        TurnWork.Weapon => 0.49,
        TurnWork.Guidance => 0.10,
        _ => throw new ArgumentOutOfRangeException(nameof(wait), wait.Work, "No time for this work."),
    });
}
