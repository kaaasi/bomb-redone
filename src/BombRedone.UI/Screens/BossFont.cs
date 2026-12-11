using System.Security.Cryptography;
using BombRedone.Formats;

namespace BombRedone.UI.Screens;

/// <summary>
/// The 8 × 16 characters of the text mode 80 × 25 that the boss screen shows (<see cref="BossScreen"/>), 256 characters of
/// 16 rows from the top, bit 7 = left pixel.
/// </summary>
/// <remarks>
/// [ORIGINAL] Under the reference DOSBox 0.74-3 (decision R1-D1) the text mode draws the array <c>int10_font_16</c> of
/// <c>src/ints/int10_memory.cpp</c>; it lies, like the 8 × 8 DefaultFont, only in the reference repository
/// (<c>schriften/dosbox-0.74-3-vga-8x16.bin</c>, decision B2 = A of the user, 11.12.2026, docs/analyse/speichern.md) and is
/// found in the folders of <see cref="BitmapFontSource.DefaultSearchDirectories"/>. A file with that name but another
/// SHA-256 is an error.
/// </remarks>
public sealed class BossFont
{
    /// <summary>Height of a character cell.</summary>
    public const int CellHeight = 16;

    /// <summary>File name of the reference font in the reference repository.</summary>
    public const string ReferenceFileName = "dosbox-0.74-3-vga-8x16.bin";

    /// <summary>SHA-256 of the reference font (array int10_font_16 of DOSBox 0.74-3, 4096 bytes).</summary>
    public const string ReferenceSha256 = "c7dd5990fa5401649cf69e9bbb4c8a51f86865939b9318281a27de7f314eda3a";

    private const int Size = 256 * CellHeight;

    private readonly byte[] _rows;

    /// <summary>A font from 4096 bytes (256 characters × 16 rows).</summary>
    public BossFont(ReadOnlySpan<byte> rows)
    {
        if (rows.Length != Size)
            throw new ArgumentException($"An 8 x 16 font has {Size} bytes, not {rows.Length}.", nameof(rows));
        _rows = rows.ToArray();
    }

    /// <summary>True if the font is the reference font of DOSBox, false for the stand-in of <see cref="FromBitmapFont"/>.</summary>
    public bool IsReference { get; private init; }

    /// <summary>The 16 rows of <paramref name="code"/>.</summary>
    public ReadOnlySpan<byte> GetRows(byte code) => _rows.AsSpan(code * CellHeight, CellHeight);

    /// <summary>Reads and checks the reference font.</summary>
    /// <exception cref="FormatException">The file is not the expected reference font (size or SHA-256).</exception>
    public static BossFont ReadReference(string path)
    {
        var bytes = File.ReadAllBytes(path);
        var hash = Convert.ToHexStringLower(SHA256.HashData(bytes));
        if (hash != ReferenceSha256)
            throw new FormatException(
                $"{path} is not the 8 x 16 font of DOSBox 0.74-3: SHA-256 {hash}, expected {ReferenceSha256}.");
        return new BossFont(bytes) { IsReference = true };
    }

    /// <summary>
    /// A stand-in from an 8 × 8 font, every row twice. [APPROX] Only used without the reference font (decision B2: option C
    /// as fallback); the characters then are as wide but differ in shape from the BIOS characters of the original.
    /// </summary>
    public static BossFont FromBitmapFont(BitmapFont font)
    {
        ArgumentNullException.ThrowIfNull(font);
        var rows = new byte[Size];
        for (var c = 0; c < Math.Min(256, font.CharCount); c++)
        {
            var glyph = font.GetRows((byte)c);
            for (var y = 0; y < BitmapFont.CellSize; y++)
            {
                rows[c * CellHeight + 2 * y] = glyph[y];
                rows[c * CellHeight + 2 * y + 1] = glyph[y];
            }
        }

        return new BossFont(rows);
    }

    /// <summary>
    /// The reference font from the first of <paramref name="searchDirectories"/> that has it, otherwise the stand-in from
    /// <paramref name="fallback"/>.
    /// </summary>
    public static BossFont Load(IEnumerable<string> searchDirectories, BitmapFont fallback)
    {
        ArgumentNullException.ThrowIfNull(searchDirectories);
        var path = searchDirectories.Select(d => Path.Combine(d, ReferenceFileName)).FirstOrDefault(File.Exists);
        return path is null ? FromBitmapFont(fallback) : ReadReference(path);
    }

    /// <summary><see cref="Load(IEnumerable{string}, BitmapFont)"/> with the folders of the DefaultFont.</summary>
    public static BossFont Load(BitmapFont fallback) => Load(BitmapFontSource.DefaultSearchDirectories(), fallback);
}
