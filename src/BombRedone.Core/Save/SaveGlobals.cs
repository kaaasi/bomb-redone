using System.Buffers.Binary;
using BombRedone.Formats;

namespace BombRedone.Core.Save;

/// <summary>
/// The 26 global values of a saved game (file offset 30, 41 bytes) as plain values: what the game sequence and the round
/// hold in their variables when the game is saved. Names and evidence: docs/formate/spielstand.md, table "Globale Werte".
/// </summary>
/// <remarks>
/// [ORIGINAL] Order and sizes of the BlockWrite calls in O3:3B54 (T2b, BOMB.OVR 0x0C6FC); the probe saves every original
/// saved game again byte for byte (docs/analyse/speichern.md SP1). Integers keep the 16 bits of the variables.
/// </remarks>
public sealed record SaveGlobals
{
    /// <summary>DS:47D8: size of the last impact (O6), 0 after a CRI in the terrain (#267).</summary>
    public int LastImpactSize { get; init; }

    /// <summary>DS:47E2: current game of the battle.</summary>
    public int Game { get; init; } = 1;

    /// <summary>DS:47E4: wind setting of this round (option, or Random(5) for RND).</summary>
    public int RoundWind { get; init; }

    /// <summary>DS:47E6: player number, helper of the round (T7f); unrelated memory in some saved games, kept raw.</summary>
    public int RoundPlayerHelper { get; init; }

    /// <summary>DS:47E8: no access in the code; kept raw.</summary>
    public int Unknown47E8 { get; init; }

    /// <summary>DS:47EA: pass counter of the round (T7c).</summary>
    public int RoundPass { get; init; }

    /// <summary>DS:47EC: wall of this round (option, or Random(5) for RND).</summary>
    public int RoundWall { get; init; }

    /// <summary>DS:47EE: player on turn (byte).</summary>
    public int PlayerToMove { get; init; }

    /// <summary>DS:4812: all players are computers.</summary>
    public bool AllComputers { get; init; }

    /// <summary>DS:4814: wall of this round in {Sticky, Elastic, Accelerate}.</summary>
    public bool RoundWallStopsOrBounces { get; init; }

    /// <summary>DS:4815: wall of this round is Warp.</summary>
    public bool RoundWallWarps { get; init; }

    /// <summary>DS:E8A2: wind value of the round (signed).</summary>
    public int WindValue { get; init; }

    /// <summary>DS:E8A4: option Crumble Percent.</summary>
    public int CrumblePercent { get; init; }

    /// <summary>DS:E8A6: games of the battle.</summary>
    public int GamesToPlay { get; init; } = 10;

    /// <summary>DS:E8A8: option wind 0..5.</summary>
    public int Wind { get; init; }

    /// <summary>DS:E8AA: option walls 0..5.</summary>
    public int Wall { get; init; }

    /// <summary>DS:E8AC: option background 0..10.</summary>
    public int Background { get; init; }

    /// <summary>DS:E8AE: background mask (bit n = background n), unsigned.</summary>
    public int BackgroundMask { get; init; } = 0xFFFF;

    /// <summary>DS:E8B2: flying sound.</summary>
    public bool FlySound { get; init; }

    /// <summary>DS:E8B3: sound effects.</summary>
    public bool SoundEffects { get; init; }

    /// <summary>DS:E8B4: invisible shots.</summary>
    public bool InvisibleShot { get; init; }

    /// <summary>DS:E8B5: shot trail.</summary>
    public bool ShotTrail { get; init; }

    /// <summary>DS:E8B8: tanks fall.</summary>
    public bool TanksFall { get; init; }

    /// <summary>DS:E8BA: computers can buy.</summary>
    public bool ComputersBuy { get; init; }

    /// <summary>DS:E8BC: Team Play.</summary>
    public bool TeamPlay { get; init; }

    /// <summary>The values of a saved game.</summary>
    public static SaveGlobals From(SavedGameGlobals g)
    {
        ArgumentNullException.ThrowIfNull(g);
        return new SaveGlobals
        {
            LastImpactSize = g.LastImpactSize,
            Game = g.CurrentGame,
            RoundWind = (short)g.RoundWind,
            RoundPlayerHelper = g.RoundPlayerHelper,
            Unknown47E8 = g.Unknown47E8,
            RoundPass = g.RoundPass,
            RoundWall = (short)g.RoundWall,
            PlayerToMove = g.PlayerToMove,
            AllComputers = g.AllComputers,
            RoundWallStopsOrBounces = g.RoundWallStopsOrBounces,
            RoundWallWarps = g.RoundWallWarps,
            WindValue = g.WindValue,
            CrumblePercent = g.CrumblePercent,
            GamesToPlay = g.GamesToPlay,
            Wind = (short)g.Wind,
            Wall = (short)g.Wall,
            Background = g.Background,
            BackgroundMask = g.UserBackgroundMask,
            FlySound = g.FlySound,
            SoundEffects = g.SoundEffects,
            InvisibleShot = g.InvisibleShot,
            ShotTrail = g.ShotTrail,
            TanksFall = g.TanksFall,
            ComputersBuy = g.ComputersBuy,
            TeamPlay = g.TeamPlay,
        };
    }

    /// <summary>
    /// Writes the 41 bytes with <paramref name="players"/> as DS:47DA. Booleans are written as 0/1; <paramref name="raw"/>
    /// (the bytes as loaded, optional) keeps a Boolean byte other than 0/1 if the value did not change.
    /// </summary>
    /// <remarks>
    /// [APPROX] How BOMB.EXE treats Boolean bytes other than 0 and 1 is not traced (as in GameConfig); the game itself only
    /// writes 0 and 1.
    /// </remarks>
    public void Write(Span<byte> target, int players, byte[]? raw = null)
    {
        if (target.Length < SavedGameGlobals.Size)
            throw new ArgumentException("The globals need 41 bytes.", nameof(target));
        var buffer = new byte[SavedGameGlobals.Size];
        var at = 0;

        void Word(int value)
        {
            BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(at), unchecked((short)value));
            at += 2;
        }

        void Flag(bool value)
        {
            buffer[at] = raw is { Length: SavedGameGlobals.Size } && raw[at] != 0 == value ? raw[at] : (byte)(value ? 1 : 0);
            at++;
        }

        Word(LastImpactSize);
        Word(players);
        Word(Game);
        Word(RoundWind);
        Word(RoundPlayerHelper);
        Word(Unknown47E8);
        Word(RoundPass);
        Word(RoundWall);
        buffer[at++] = unchecked((byte)PlayerToMove);
        Flag(AllComputers);
        Flag(RoundWallStopsOrBounces);
        Flag(RoundWallWarps);
        Word(WindValue);
        Word(CrumblePercent);
        Word(GamesToPlay);
        Word(Wind);
        Word(Wall);
        Word(Background);
        Word(BackgroundMask);
        Flag(FlySound);
        Flag(SoundEffects);
        Flag(InvisibleShot);
        Flag(ShotTrail);
        Flag(TanksFall);
        Flag(ComputersBuy);
        Flag(TeamPlay);
        buffer.CopyTo(target);
    }
}
