using System.Security.Cryptography;
using BombRedone.Formats;

namespace BombRedone.Formats.Tests;

public class BitmapFontSubstituteTests
{
    [Fact]
    public void TableMatchesItsChecksum() =>
        Assert.Equal(BitmapFontSubstitute.Sha256, Convert.ToHexStringLower(SHA256.HashData(BitmapFontSubstitute.Rows)));

    [Fact]
    public void HoldsTheFirst128Characters() => Assert.Equal(128, BitmapFontSubstitute.Create().CharCount);

    [Fact]
    public void CapitalAIsBitReversedFromTheSource()
    {
        // font8x8_basic.h, U+0041: { 0x0C, 0x1E, 0x33, 0x33, 0x3F, 0x33, 0x33, 0x00 } with bit 0 leftmost.
        byte[] expected = [0x30, 0x78, 0xCC, 0xCC, 0xFC, 0xCC, 0xCC, 0x00];
        Assert.Equal(expected, BitmapFontSubstitute.Create().GetRows((byte)'A').ToArray());
    }

    // Every code outside 32..126 the game draws with the 8 x 8 font (docs/formate/schriften.md, section 4):
    // 26 and 27, the arrows of "Wind" and "Direction".
    [Theory]
    [InlineData(26)]
    [InlineData(27)]
    public void EveryDrawnCodeOutsidePrintableAsciiHasPixels(byte code) =>
        Assert.Contains(BitmapFontSubstitute.Create().GetRows(code).ToArray(), row => row != 0);

    // Rows 1 and 6 hold only the head of an arrow next to its tip: right of the middle for 26, left of it for 27 (#417).
    // Bit 7 is the leftmost pixel.
    [Theory]
    [InlineData(26, 0x0F)]
    [InlineData(27, 0xF0)]
    public void ArrowsPointInTheirDirection(byte code, byte half)
    {
        var rows = BitmapFontSubstitute.Create().GetRows(code).ToArray();
        foreach (var row in new[] { rows[1], rows[6] })
        {
            Assert.NotEqual(0, row);
            Assert.Equal(0, row & ~half);
        }
    }

    [Fact]
    public void UnusedControlCharactersAndSpaceAreEmpty()
    {
        var font = BitmapFontSubstitute.Create();
        foreach (var code in Enumerable.Range(0, 33).Except([26, 27]))
            Assert.All(font.GetRows((byte)code).ToArray(), row => Assert.Equal(0, row));
    }

    [Fact]
    public void CodesAbove127AreEmptyCells() =>
        Assert.All(BitmapFontSubstitute.Create().GetRows(200).ToArray(), row => Assert.Equal(0, row));
}
