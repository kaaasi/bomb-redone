using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;

namespace BombRedone.Core.Computer;

/// <summary>
/// What an intelligence reads while it plans: the player records 1..N (DS:402E + 74h · n), the wall of the round
/// (DS:47EC) and the random generator (RandSeed). Later kinds (Welle 2) add the shot log and the screen.
/// </summary>
public sealed class ComputerContext
{
    /// <param name="tanks">Records of players 1..N in order (index 0 = player 1); N = DS:47DA.</param>
    public ComputerContext(IReadOnlyList<PlayfieldTank> tanks, WallKind wall, TurboPascalRandom random)
    {
        ArgumentNullException.ThrowIfNull(tanks);
        ArgumentNullException.ThrowIfNull(random);
        Tanks = tanks;
        Wall = wall;
        Random = random;
    }

    public IReadOnlyList<PlayfieldTank> Tanks { get; }

    /// <summary>Number of players N (DS:47DA).</summary>
    public int Players => Tanks.Count;

    /// <summary>Wall of the round (DS:47EC).</summary>
    public WallKind Wall { get; }

    public TurboPascalRandom Random { get; }

    /// <summary>Record of player <paramref name="number"/> (1..N).</summary>
    public PlayfieldTank Tank(int number) => Tanks[number - 1];
}
