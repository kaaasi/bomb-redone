using System.Globalization;
using System.Text;
using BombRedone.Core.Numerics;

namespace BombRedone.Core.Battle;

/// <summary>
/// Number texts of the statistics screens: <c>Str(Real:w:d)</c> and <c>IntToStr</c> of the Turbo Pascal 6.0 runtime
/// (docs/analyse/statistik.md ST12).
/// </summary>
public static class StatisticText
{
    private const int DigitCount = 12;

    /// <summary>
    /// <c>Str(value:width:decimals)</c> for decimals ≥ 0. [ORIGINAL] 12CE:1BDE (BOMB.EXE 0x15F5E) with 12CE:181B: twelve
    /// digits of the value (<see cref="Digits"/>), rounded in decimal at digit decimals + exponent + 1 (a digit ≥ '5'
    /// rounds up), a '-' for every negative value (also when it rounds to zero), right-aligned in <paramref name="width"/>.
    /// </summary>
    public static string Str(Real48 value, int width, int decimals)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(decimals);
        // 12CE:1822–1832: decimals are limited to 11.
        var d = Math.Min(decimals, 11);
        var digits = Digits(value, out var exponent);
        Round(digits, d, ref exponent);

        var text = new StringBuilder();
        var read = 0;
        char Next()
        {
            // 12CE:1907: past the end the digit is '0' and the position stays.
            var c = digits[read];
            if (c == 0)
                return '0';
            read++;
            return (char)c;
        }

        if (value.IsNegative)
            text.Append('-');
        // 12CE:189B–18AC: the integer part, or "0" below one.
        var count = exponent;
        if (count < 0)
            text.Append('0');
        else
        {
            for (; count >= 0; count--)
                text.Append(Next());
        }

        if (d != 0)
        {
            // 12CE:18B2–18C5: point, leading zeros of the fraction, then the digits.
            text.Append('.');
            var left = d;
            var zeros = true;
            while (zeros)
            {
                count++;
                if (count == 0)
                    break;
                text.Append('0');
                left--;
                zeros = left != 0;
            }

            for (left--; left >= 0; left--)
                text.Append(Next());
        }

        // 12CE:1C15–1C38: padded on the left to the width.
        return text.ToString().PadLeft(Math.Min(width, 255));
    }

    /// <summary><c>IntToStr</c> of a LongInt (UDBD:02FE): plain decimal digits with '-' for negative values.</summary>
    public static string Int(long value) => value.ToString(CultureInfo.InvariantCulture);

    /// <summary>
    /// Rounding of the digit string. [ORIGINAL] 12CE:1844–1885: keep decimals + exponent + 1 digits (at most 11 when that
    /// is 12 or more, none when it is negative); a dropped digit ≥ '5' adds one to the last kept digit, a carry over '9'
    /// drops that digit too, a carry past the first digit gives "1" and the exponent + 1.
    /// </summary>
    private static void Round(byte[] digits, int decimals, ref int exponent)
    {
        var keep = decimals + exponent + 1;
        if (keep < 0)
        {
            digits[0] = 0;
            return;
        }

        if (keep >= DigitCount)
            keep = DigitCount - 1;
        var up = digits[keep] >= '5';
        digits[keep] = 0;
        if (!up)
            return;
        for (var i = keep - 1; ; i--)
        {
            if (i < 0)
            {
                digits[0] = (byte)'1';
                digits[1] = 0;
                exponent++;
                return;
            }

            digits[i]++;
            if (digits[i] <= '9')
                return;
            digits[i] = 0;
        }
    }

    /// <summary>
    /// The twelve digits of |value| (truncated) and its decimal exponent. [ORIGINAL] 12CE:1913 (BOMB.EXE 0x15C93): the
    /// exponent is estimated as the high byte of (e − 80h) · 4Dh + 5, the value scaled by 10^−exponent (12CE:1A88) and once
    /// more by ten (12CE:1B14) when it fell below one; the digits come from the mantissa as a fixed-point number with four
    /// integer bits, multiplied by ten per digit. Zero gives twelve '0' and exponent 0. The array has a terminating 0.
    /// </summary>
    internal static byte[] Digits(Real48 value, out int exponent)
    {
        var digits = new byte[DigitCount + 1];
        if (value.IsZero)
        {
            digits.AsSpan(0, DigitCount).Fill((byte)'0');
            exponent = 0;
            return digits;
        }

        var bytes = value.ToBytes();
        bytes[5] &= 0x7F;
        var magnitude = Real48.FromBytes(bytes);
        var product = (short)((sbyte)(byte)(magnitude.Exponent - 0x80) * 0x4D);
        exponent = (sbyte)(byte)((ushort)(product + 5) >> 8);
        if (exponent == -0x27)
            exponent++;
        var scaled = Scale(magnitude, -exponent);
        if (scaled.Exponent < 0x81)
        {
            scaled = TimesTen(scaled);
            exponent--;
        }

        var raw = scaled.ToBytes();
        // DX:BX:AX with the hidden bit set and AL (the exponent) cleared, shifted to four integer bits.
        var fixedPoint = ((ulong)(raw[5] | 0x80) << 40) | ((ulong)raw[4] << 32) | ((ulong)raw[3] << 24) |
                         ((ulong)raw[2] << 16) | ((ulong)raw[1] << 8);
        fixedPoint >>= (byte)(0x84 - scaled.Exponent);
        const ulong mask = (1UL << 48) - 1;
        for (var i = 0; i < DigitCount; i++)
        {
            digits[i] = (byte)('0' + (int)(fixedPoint >> 44));
            fixedPoint &= (1UL << 44) - 1;
            fixedPoint = ((fixedPoint << 2) + fixedPoint) << 1 & mask;
        }

        return digits;
    }

    /// <summary>
    /// value · 10^power. [ORIGINAL] 12CE:1A88: the table entry 10^(|power| and not 3) times ten (|power| and 3) times
    /// (12CE:1B14), then RealMul (power ≥ 0) or RealDiv. Powers outside −38..38 leave the value unchanged.
    /// [APPROX] The table at 12CE:1AD8 is not read from the file: its entries up to 10^16 are exact Real48 values and are
    /// built here; larger powers (values beyond 10^±19) are not supported.
    /// </summary>
    private static Real48 Scale(Real48 value, int power)
    {
        if (power is < -38 or > 38)
            return value;
        var magnitude = Math.Abs(power);
        var factor = PowerOfTenThousand((magnitude & ~3) / 4);
        for (var i = 0; i < (magnitude & 3); i++)
            factor = TimesTen(factor);
        return power >= 0 ? Real48.Multiply(value, factor) : Real48.Divide(value, factor);
    }

    private static Real48 PowerOfTenThousand(int k)
    {
        if (k > 4)
            throw new NotSupportedException("Str of values beyond 10^19 is not implemented.");
        var result = Real48.One;
        for (var i = 0; i < k; i++)
            result = Real48.Multiply(result, Real48.FromInt32(10000));
        return result;
    }

    /// <summary>
    /// value · 10 for a positive value. [ORIGINAL] 12CE:1B14 (BOMB.EXE 0x15E94): mantissa (with the hidden bit, low byte
    /// cleared) plus a quarter of itself, renormalised on a carry, rounded at bit 7, exponent + 3; the sign bit is cleared.
    /// </summary>
    internal static Real48 TimesTen(Real48 value)
    {
        if (value.IsZero)
            return value;
        var b = value.ToBytes();
        var exponent = (int)b[0];
        var m = ((ulong)(b[5] | 0x80) << 40) | ((ulong)b[4] << 32) | ((ulong)b[3] << 24) | ((ulong)b[2] << 16) |
                ((ulong)b[1] << 8);
        var sum = m + (m >> 2);
        if (sum >> 48 != 0)
        {
            sum >>= 1;
            exponent++;
        }

        sum += 0x80;
        if (sum >> 48 != 0)
        {
            // 12CE:1B51: only DX takes the carry (BX:AX are zero then).
            sum = (sum & 0xFFFF_FFFF) | ((((sum >> 32) & 0xFFFF) >> 1 | 0x8000) << 32);
            exponent++;
        }

        var result = new byte[6];
        result[0] = (byte)(exponent + 3);
        result[1] = (byte)(sum >> 8);
        result[2] = (byte)(sum >> 16);
        result[3] = (byte)(sum >> 24);
        result[4] = (byte)(sum >> 32);
        result[5] = (byte)((sum >> 40) & 0x7F);
        return Real48.FromBytes(result);
    }
}
