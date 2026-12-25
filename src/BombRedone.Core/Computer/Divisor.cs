using BombRedone.Core.Numerics;

namespace BombRedone.Core.Computer;

/// <summary>
/// The one place where the planning of the computer players replaces a divisor of 0 (docs/analyse/computer.md section 9.10).
/// </summary>
public static class Divisor
{
    /// <summary>[APPROX] R8-D2: 0.001 as Real48 (the nearest value, as One / 1000 gives it).</summary>
    public static readonly Real48 Replacement = Real48.FromHex("778D976E1203");

    /// <summary>
    /// [APPROX] R8-D2 (user, 24.12.2026; #467): a divisor of exactly 0 becomes 0.001; every other value, however small,
    /// stays bit-identical. The original divides by the 0 and ends with runtime error 200 (12CE:11CE).
    /// </summary>
    public static Real48 NonZero(Real48 divisor) => divisor.IsZero ? Replacement : divisor;
}
