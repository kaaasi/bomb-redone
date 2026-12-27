using System.Security.Cryptography;
using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Key overview "Control List" (U431:1A63) against the probe tools/reverse-engineering/tastenhilfe.py (docs/analyse/tastenhilfe.md
/// §3): the original code drawn over the start screen (x + 3y) mod 256 with the reference font of DOSBox 0.74-3 (the BIOS
/// font of the emulated PC, DefaultFont 8 x 8); SHA-256 of the 64,000 palette indices.
/// </summary>
public class KeyHelpScreenOriginalTests
{
    public static TheoryData<PlayerControl, string> Pictures => new()
    {
        { PlayerControl.Keyboard, "1d7baeb1b818404a3f5cef3bad19778e9b9cec0d265092240e8f67a6ad58fd26" },
        { PlayerControl.Mouse, "9275518aa1592087de7c091a32d51c9fe92c40982b74846f1b0ebdb3d24ba2fe" },
        { PlayerControl.Computer, "14679784c171c2bd3b7c5b685b882c7264b22a4fe91d95e9ba6be515ca07eb4b" },
        { PlayerControl.None, "0e352d7d0bb7dfbca1343b503c1d44657f0dce68636a51456cfdbe69ab95d273" },
    };

    internal static Surface StartScreen()
    {
        var screen = new Surface();
        for (var y = 0; y < 200; y++)
            for (var x = 0; x < 320; x++)
                screen.Pixels[y * 320 + x] = (byte)(x + 3 * y);
        return screen;
    }

    private static BitmapFont ReferenceFont()
    {
        var path = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException(
                "Reference font missing (tools/claude/fetch-reference.sh fetches schriften/ to ~/referenz).");
        return BitmapFontSource.ReadReference(path);
    }

    [GameDataTheory]
    [MemberData(nameof(Pictures))]
    public void Overview_is_equal_to_the_probe(PlayerControl control, string sha256)
    {
        _ = TestGameData.Load();
        var help = new KeyHelpScreen(ReferenceFont(), StartScreen(), control, () => new bool[0x200], () => null);
        Assert.Equal(sha256, Convert.ToHexStringLower(SHA256.HashData(help.Screen.Pixels)));
    }

    /// <summary>Without a changed key the picture is that of the original.</summary>
    [GameDataTheory]
    [MemberData(nameof(Pictures))]
    public void Overview_with_no_changed_key_is_equal_to_the_probe(PlayerControl control, string sha256)
    {
        _ = TestGameData.Load();
        var help = new KeyHelpScreen(ReferenceFont(), StartScreen(), control, () => new bool[0x200], () => null,
            new Dictionary<TurnKey, string>());
        Assert.Equal(sha256, Convert.ToHexStringLower(SHA256.HashData(help.Screen.Pixels)));
    }

    /// <summary>With only the direction changed the picture is that of the original but for the text right of "Keyboard:".</summary>
    [GameDataFact]
    public void A_changed_direction_adds_only_its_text()
    {
        _ = TestGameData.Load();
        var help = new KeyHelpScreen(ReferenceFont(), StartScreen(), PlayerControl.Keyboard, () => new bool[0x200], () => null,
            new Dictionary<TurnKey, string> { [TurnKey.Direction] = "Num 0" });
        var original = (string)Pictures.Single(p => (PlayerControl)((object[])p)[0] == PlayerControl.Keyboard)[1];
        Assert.NotEqual(original, Convert.ToHexStringLower(SHA256.HashData(help.Screen.Pixels)));
        for (var y = 17; y < 25; y++)
            for (var x = 91; x < 91 + 23 * 8; x++)
                help.Screen[x, y] = 0;
        Assert.Equal(original, Convert.ToHexStringLower(SHA256.HashData(help.Screen.Pixels)));
    }

    /// <summary>The keys of a keyboard player do not show in the overview of anybody else.</summary>
    [GameDataTheory]
    [MemberData(nameof(Pictures))]
    public void Changed_keys_show_for_keyboard_players_only(PlayerControl control, string sha256)
    {
        _ = TestGameData.Load();
        var help = new KeyHelpScreen(ReferenceFont(), StartScreen(), control, () => new bool[0x200], () => null,
            TurnKeys.All.ToDictionary(k => k, _ => "Space"));
        Assert.Equal(control != PlayerControl.Keyboard,
            sha256 == Convert.ToHexStringLower(SHA256.HashData(help.Screen.Pixels)));
    }
}
