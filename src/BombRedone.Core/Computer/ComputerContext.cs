using BombRedone.Core.Graphics;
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
    /// <param name="screen">The screen the sight lines read and draw on (video memory A000:0); the kinds restore it.</param>
    public ComputerContext(IReadOnlyList<PlayfieldTank> tanks, WallKind wall, TurboPascalRandom random,
        IndexBuffer? screen = null)
    {
        ArgumentNullException.ThrowIfNull(tanks);
        ArgumentNullException.ThrowIfNull(random);
        Tanks = tanks;
        Wall = wall;
        Random = random;
        Screen = screen;
    }

    public IReadOnlyList<PlayfieldTank> Tanks { get; }

    /// <summary>Number of players N (DS:47DA).</summary>
    public int Players => Tanks.Count;

    /// <summary>Wall of the round (DS:47EC).</summary>
    public WallKind Wall { get; }

    public TurboPascalRandom Random { get; }

    /// <summary>
    /// The screen (video memory) for the kinds with sight lines (Rifleman U129:0F0A): they read colour 2 with GetPixel
    /// UCC8:0BFF and draw with PutPixel UCC8:0BB6, then restore the whole screen from the save buffer, so it is unchanged
    /// afterwards. Null where no kind reads it.
    /// </summary>
    public IndexBuffer? Screen { get; }

    /// <summary>Record of player <paramref name="number"/> (1..N).</summary>
    public PlayfieldTank Tank(int number) => Tanks[number - 1];
}
