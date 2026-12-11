using BombRedone.Formats;

namespace BombRedone.UI.Screens;

/// <summary>
/// The two sound options of the menu "Sound Options" (O2:09E7): global variables in the original that BOMB.CFG fills
/// (docs/formate/konfiguration.md) and the rounds read (docs/analyse/ton.md section 1).
/// </summary>
public sealed class SoundOptionsSettings
{
    /// <summary>"Effect" (DS:E8B3, BOMB.DOC "Sound Effects"): every tone of the game.</summary>
    public bool Effect { get; set; } = true;

    /// <summary>"Flying" (DS:E8B2, BOMB.DOC "Fly Sound Effects"): the flight tone, only together with <see cref="Effect"/>.</summary>
    public bool Flying { get; set; }

    /// <summary>The settings at program start: from BOMB.CFG, or the defaults of BOMBCFG.EXE (R1-D5 = C).</summary>
    public static SoundOptionsSettings ForConfig(GameConfig? config)
    {
        var c = config ?? GameConfig.BombCfgDefaults;
        return new SoundOptionsSettings { Effect = c.SoundEffects, Flying = c.FlySound };
    }

    /// <summary>[ORIGINAL] O2:0043 (BOMB.OVR 0x0062B): a non-zero byte is "ON", zero "OFF".</summary>
    public static string OnOff(bool value) => value ? "ON" : "OFF";
}
