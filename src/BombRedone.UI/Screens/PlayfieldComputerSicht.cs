using BombRedone.Core.Computer;
using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>
/// The sight lines of the computer players on the playfield (spur computer-sicht, docs/analyse/computer.md section 10.1).
/// The Rifleman (U129:0F0A) draws them into video memory while it plans and copies the whole screen back from the save
/// buffer DS:E5BC at the end of the plan; Core computes them on a copy (<see cref="Rifleman.SightLines"/>), this helper
/// shows them on the screen of the frame in which the plan was made.
/// </summary>
/// <remarks>
/// [APPROX] How long the lines stay visible in the original is the computing time of the plan (no Delay in U129:0F0A,
/// they vanish with the Move at U129:1424); the remake shows them for one frame.
/// </remarks>
internal sealed class PlayfieldComputerSicht
{
    private readonly IReadOnlyList<TurnPlayer> _players;
    private readonly Dictionary<Rifleman, int> _plans = new(ReferenceEqualityComparer.Instance);
    private readonly List<(int Address, byte Old)> _outside = [];

    public PlayfieldComputerSicht(IReadOnlyList<TurnPlayer> players)
    {
        ArgumentNullException.ThrowIfNull(players);
        _players = players;
        foreach (var p in players)
        {
            if (p.Computer is Rifleman r)
                _plans[r] = r.Plans;
        }
    }

    /// <summary>Pixels drawn by the last call (address, colour).</summary>
    public List<(int Address, byte Color)> Shown { get; } = [];

    /// <summary>
    /// Call after the field of the frame was taken from Core: puts back the pixels outside the field that the previous
    /// call covered (the field itself is fresh) and draws the lines of every plan made since the previous call. True when
    /// it drew lines (the caller keeps them for this frame).
    /// </summary>
    public bool Overlay(Surface screen)
    {
        ArgumentNullException.ThrowIfNull(screen);
        foreach (var (a, old) in _outside)
            screen.Pixels[a] = old;
        _outside.Clear();
        Shown.Clear();
        foreach (var p in _players)
        {
            if (p.Computer is not Rifleman r)
                continue;
            if (_plans.TryGetValue(r, out var n) && n == r.Plans)
                continue;
            _plans[r] = r.Plans;
            foreach (var (a, color) in r.SightLines)
            {
                if (!InField(a))
                    _outside.Add((a, screen.Pixels[a]));
                screen.Pixels[a] = color;
                Shown.Add((a, color));
            }
        }

        return Shown.Count > 0;
    }

    private static bool InField(int address)
    {
        var (y, x) = Math.DivRem(address, Surface.OriginalWidth);
        return x is >= PlayfieldScreen.FieldLeft and <= PlayfieldScreen.FieldRight
            && y is >= PlayfieldScreen.FieldTop and <= PlayfieldScreen.FieldBottom;
    }
}
