using System.Security.Cryptography;
using System.Text;
using BombRedone.Core.Battle;
using BombRedone.Core.Numerics;

namespace BombRedone.Core.Tests.Battle;

/// <summary>
/// <c>Str(Real:w:d)</c> against the runtime of BOMB.EXE (12CE:1BDE, docs/analyse/statistik.md ST12): the same inputs as
/// <c>string_inputs()</c> of tools/reverse-engineering/statistik.py, a / b (· 100) with RealFloat, RealDiv and RealMul.
/// </summary>
public class StatisticTextProbeTests
{
    private static IEnumerable<(int A, int B, bool Percent)> Inputs()
    {
        for (var b = 1; b <= 40; b++)
            for (var a = -5; a <= 3 * b; a++)
                yield return (a, b, false);
        for (var b = 1; b <= 100; b++)
            for (var a = 0; a <= b; a++)
                yield return (a, b, true);
        foreach (var a in new[] { 0, 1, 7, 99, 100, 999, 1000, 9999, 32767, 65535, 100000, -1, -99, -32768, int.MaxValue })
            yield return (a, 1, false);
    }

    private static string Line((int A, int B, bool Percent) input)
    {
        var value = Real48.FromInt32(input.A);
        if (input.B != 1)
            value /= Real48.FromInt32(input.B);
        if (input.Percent)
            value *= Real48.FromInt32(100);
        var bytes = value.ToBytes();
        var hex = $"{bytes[5]:X2}{bytes[4]:X2}{bytes[3]:X2}{bytes[2]:X2}{bytes[1]:X2}{bytes[0]:X2}";
        return $"{input.A};{input.B};{(input.Percent ? 1 : 0)};{hex};{value.Trunc()};{StatisticText.Str(value, 5, 2)};" +
               $"{StatisticText.Str(value, 5, 1)};{StatisticText.Str(value, 3, 0)};{StatisticText.Str(value, 3, 1)}\n";
    }

    [Fact]
    public void Samples_match_the_runtime()
    {
        var lines = Inputs().Select(Line).ToList();
        for (var i = 0; i < StatisticTextProbeData.Samples.Length; i++)
            Assert.Equal(StatisticTextProbeData.Samples[i], lines[97 * i].TrimEnd('\n'));
    }

    [Fact]
    public void All_values_match_the_runtime()
    {
        var text = string.Concat(Inputs().Select(Line));
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.Latin1.GetBytes(text))).ToLowerInvariant();
        Assert.Equal(StatisticTextProbeData.Hash, hash);
    }

    [Theory]
    [InlineData(21, 20, 1, "  1.0")]
    [InlineData(41, 40, 2, " 1.02")]
    [InlineData(1, 8, 2, " 0.13")]
    [InlineData(-1, 3, 0, " -0")]
    public void Exact_halves_round_as_the_twelve_digits_lie(int a, int b, int decimals, string expected)
    {
        var value = Real48.FromInt32(a) / Real48.FromInt32(b);
        Assert.Equal(expected, StatisticText.Str(value, decimals == 0 ? 3 : 5, decimals));
    }
}
