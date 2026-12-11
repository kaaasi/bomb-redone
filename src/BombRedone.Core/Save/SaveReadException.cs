namespace BombRedone.Core.Save;

/// <summary>
/// A listed saved game that cannot be read any more (gone or locked between the load dialog and the read).
/// </summary>
/// <remarks>
/// [APPROX] Decision R4-B4 (11.12.2026, docs/entscheidungen.md): the remake reports "Save File is not valid!" like a wrong
/// header and returns to the main menu. The original reports nothing (docs/analyse/speichern.md SP15: O3:3FE4 opens with
/// Reset under {$I-}, BOMB.OVR 0x0CABB, every BlockRead is skipped, the header check at 0x0CBB2 passes) and plays on with the
/// old memory contents.
/// </remarks>
public sealed class SaveReadException(string name, Exception inner)
    : IOException("Saved game " + name + " cannot be read: " + inner.Message, inner)
{
    /// <summary>The save name (upper case, without ".TWS").</summary>
    public string Name { get; } = name;
}
