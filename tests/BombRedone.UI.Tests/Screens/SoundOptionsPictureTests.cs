using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// "Sound Options" (B2a, O2:09E7) against the DOSBox pictures of session 2 (README bilder/runde-1: s2_02 Effect ON, Flying
/// OFF; s2_03 Effect OFF; s2_04 Effect ON again). The menu frame is the one of the main menu (Random(2), the test takes the
/// pick that leaves only the pointer as difference). Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class SoundOptionsPictureTests
{
    /// <summary>The menu with "Sound Options" chosen by Enter (the menu erases its markers before O2:09E7).</summary>
    private static SoundOptionsScreen Open(int pick)
    {
        var settings = new SoundOptionsSettings();
        var menu = new MenuScreen(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), new MenuSettings(),
            _ => pick, (choice, m) => choice == MenuChoice.SoundOptions ? new SoundOptionsScreen(m, settings) : m);
        return Assert.IsType<SoundOptionsScreen>(menu.Update(TimeSpan.Zero, Keys(BiosKey.Enter)));
    }

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static void AssertPicture(string pictureName, Action<SoundOptionsScreen> act, (int X, int Y) pointer)
    {
        var (pixels, _) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(pictureName));
        var counts = new List<int>();
        var first = "";
        foreach (var pick in new[] { 0, 1 })
        {
            var screen = Open(pick);
            act(screen);
            SettingsButton.TakeOut(screen.Menu.Screen, screen);
            var differences = SaveDialogPictureTests.Differences(pixels, screen.Menu.Screen, pointer);
            if (differences.Count == 0)
                return;
            if (counts.Count == 0 || differences.Count < counts.Min())
                first = string.Join(" ", differences.Take(24).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}"));
            counts.Add(differences.Count);
        }

        Assert.Fail($"{pictureName}: pixels differ for both frames ({string.Join(", ", counts)}); {first}");
    }

    [GameDataFact]
    public void Session_2_shows_Effect_ON_and_Flying_OFF()
    {
        AssertPicture("s2_02_sound-effect-on-flying-off.png", _ => { }, (175, 94));
    }

    /// <summary>A click with <paramref name="button"/> at (x, y) in screen pixels: pressed, then released.</summary>
    private static void Click(SoundOptionsScreen screen, MouseButtons button, int x, int y)
    {
        screen.Update(TimeSpan.Zero, new ScreenInput(Mouse: button) { MouseX = 2 * x, MouseY = y });
        screen.Update(TimeSpan.Zero, new ScreenInput { MouseX = 2 * x, MouseY = y });
    }

    /// <summary>README session 2: a left click sets a value to OFF, a right click to ON (user's observation).</summary>
    [GameDataFact]
    public void Session_2_shows_Effect_OFF_after_a_left_click_and_ON_after_a_right_click()
    {
        AssertPicture("s2_03_sound-effect-off.png", s => Click(s, MouseButtons.Left, 93, 64), (93, 64));
        AssertPicture("s2_04_sound-effect-on.png", s =>
        {
            Click(s, MouseButtons.Left, 93, 64);
            Click(s, MouseButtons.Right, 86, 64);
        }, (86, 64));
    }
}
