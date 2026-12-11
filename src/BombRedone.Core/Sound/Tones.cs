namespace BombRedone.Core.Sound;

/// <summary>The fixed tone sequences of the original (docs/analyse/ton.md section 3); every one only with sound on.</summary>
internal static class Tones
{
    private static readonly int[] LaunchHz = [111, 222, 333, 444, 555, 666, 777, 888, 999, 1111, 1333, 1777, 2111];

    /// <summary>[ORIGINAL] O4:01F5–02DF (BOMB.OVR 0x10EFA), MIRV O4:1B0D–1BF7: launch of the ballistic weapons and the MIRV.</summary>
    private static readonly int[] LaunchMs = [3, 3, 5, 5, 5, 5, 5, 5, 5, 9, 13, 17, 20];

    /// <summary>[ORIGINAL] O4:389D–3987 (BOMB.OVR 0x145A2): launch of the laser, same tones, longer delays.</summary>
    private static readonly int[] LaserLaunchMs = [6, 6, 9, 9, 9, 9, 9, 9, 9, 20, 33, 33, 40];

    /// <summary>The launch sequence and NoSound.</summary>
    public static void Launch(SoundOut output, bool laser = false)
    {
        var ms = laser ? LaserLaunchMs : LaunchMs;
        for (var i = 0; i < LaunchHz.Length; i++)
            output.Tone(LaunchHz[i], ms[i]);
        output.NoSound();
    }

    /// <summary>
    /// [ORIGINAL] O4:1190–11D8 (BOMB.OVR 0x11E95), MIRV O4:2C90–2CD8: the shot leaves the field upwards (iy &lt; −5000, wall
    /// none or warp).
    /// </summary>
    public static void Lost(SoundOut output)
    {
        output.Tone(1525, 15);
        output.Tone(4674, 5);
        output.Tone(222, 10);
        output.Tone(121, 14);
        output.NoSound();
    }

    /// <summary>[ORIGINAL] O4:0C11–0C2F (BOMB.OVR 0x11916), MIRV O4:24C5: flight tone 600 − 2 · iy (16-bit shift, LongInt difference).</summary>
    public static int Flight(int iy) => 600 - (short)(iy << 1);
}
