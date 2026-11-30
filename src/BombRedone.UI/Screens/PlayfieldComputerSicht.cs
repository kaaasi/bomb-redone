using BombRedone.Core.Computer;
using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>
/// The sight lines of the computer players on the playfield (spur computer-sicht, docs/analyse/computer.md section 10.1).
/// The Rifleman (U129:0F0A) and the Twanger (U129:2200) draw them into video memory while they plan and copy the whole
/// screen back from the save buffer DS:E5BC (Rifleman once, Twanger with wall 1–3 twice: all lines, then the target's
/// line); Core computes them on a copy (<see cref="ISightLines.Drawings"/>), this helper shows each drawing for one frame,
/// starting with the frame in which the plan was made.
/// </summary>
/// <remarks>
/// [APPROX] How long the lines stay visible in the original is the computing time of the plan (no Delay in U129:0F0A or
/// U129:2200, they vanish with the Move at U129:1424, 2913, 2DD2); the remake shows each drawing for one frame.
/// </remarks>
internal sealed class PlayfieldComputerSicht
{
    private readonly IReadOnlyList<TurnPlayer> _players;
    private readonly Dictionary<ISightLines, int> _plans = new(ReferenceEqualityComparer.Instance);
    private readonly Queue<IReadOnlyList<(int Address, byte Color)>> _pending = new();
    private readonly List<(int Address, byte Old)> _outside = [];

    public PlayfieldComputerSicht(IReadOnlyList<TurnPlayer> players)
    {
        ArgumentNullException.ThrowIfNull(players);
        _players = players;
        foreach (var p in players)
        {
            if (p.Computer is ISightLines s)
                _plans[s] = s.Plans;
        }
    }

    /// <summary>Pixels drawn by the last call (address, colour).</summary>
    public List<(int Address, byte Color)> Shown { get; } = [];

    /// <summary>
    /// Call after the field of the frame was taken from Core: puts back the pixels outside the field that the previous
    /// call covered (the field itself is fresh), queues the drawings of every plan made since the previous call and draws
    /// the next one. True when it drew lines (the caller keeps them for this frame).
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
            if (p.Computer is not ISightLines s)
                continue;
            if (_plans.TryGetValue(s, out var n) && n == s.Plans)
                continue;
            _plans[s] = s.Plans;
            foreach (var drawing in s.Drawings)
            {
                if (drawing.Count > 0)
                    _pending.Enqueue(drawing);
            }
        }

        if (_pending.Count == 0)
            return false;
        foreach (var (a, color) in _pending.Dequeue())
        {
            if (!InField(a))
                _outside.Add((a, screen.Pixels[a]));
            screen.Pixels[a] = color;
            Shown.Add((a, color));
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
