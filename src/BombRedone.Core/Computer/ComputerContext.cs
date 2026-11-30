using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;

namespace BombRedone.Core.Computer;

/// <summary>
/// What an intelligence reads while it plans: the player records 1..N (DS:402E + 74h · n), the wall of the round
/// (DS:47EC), the random generator (RandSeed), the shot log (DS:4A80), the wind (DS:E8A2) and, for the sight lines of
/// Rifleman and Twanger, the screen A000:0 as palette indices (<see cref="Screen"/>; they read it and restore it). The
/// circle, crosses and target crosses of Lobber, Windless Wit and Wind Master are collected in <see cref="Drawings"/> instead; the
/// view replays them on its own screen (<see cref="ComputerCanvas"/>).
/// </summary>
public sealed class ComputerContext
{
    private readonly ShotLog? _log;

    /// <param name="tanks">Records of players 1..N in order (index 0 = player 1); N = DS:47DA.</param>
    /// <param name="log">The shot log of the round (read by the Lobber from its third shot on).</param>
    /// <param name="screen">The screen the sight lines read and draw on (video memory A000:0); the kinds restore it.</param>
    public ComputerContext(IReadOnlyList<PlayfieldTank> tanks, WallKind wall, TurboPascalRandom random,
        ShotLog? log = null, IndexBuffer? screen = null)
    {
        ArgumentNullException.ThrowIfNull(tanks);
        ArgumentNullException.ThrowIfNull(random);
        Tanks = tanks;
        Wall = wall;
        Random = random;
        Screen = screen;
        _log = log;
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

    /// <summary>Wind of the round (DS:E8A2), read by Wind Master.</summary>
    public int Wind { get; init; }

    /// <summary>The shot log DS:4A80 of the round.</summary>
    public ShotLog Log => _log ?? throw new InvalidOperationException(
        "This planning reads the shot log DS:4A80; the turn has none (TurnSession.ShotLog is set by RoundPlay).");

    /// <summary>The drawing calls of the planning in order (screen saves, lines, circles, restores).</summary>
    public List<ComputerDrawing> Drawings { get; } = [];

    /// <summary>Record of player <paramref name="number"/> (1..N).</summary>
    public PlayfieldTank Tank(int number) => Tanks[number - 1];
}
