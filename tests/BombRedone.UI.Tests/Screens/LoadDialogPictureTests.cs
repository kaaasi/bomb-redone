using BombRedone.Core.Save;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Dialog "Select Game to Load:" against the DOSBox pictures of sessions 2, 3 and 6 (README bilder/runde-1). The menu
/// background with its frame comes from the main menu (Random(2) picks the frame, docs/analyse/runde.md section 4);
/// only the mouse pointer may differ. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class LoadDialogPictureTests
{
    private static MenuScreen Menu(int pick) =>
        new(MenuFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()), new MenuSettings(), _ => pick, (_, m) => m);

    private static MemorySaveStorage Files(params string[] names)
    {
        var storage = new MemorySaveStorage();
        foreach (var name in names)
            storage.Write(name, [0]);
        return storage;
    }

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    /// <summary>
    /// The frame of the menu background is not known per picture: the test takes the pick (0 or 1) that leaves only the
    /// pointer as difference.
    /// </summary>
    private static void AssertPicture(string pictureName, Func<MenuScreen, LoadDialog> open, (int X, int Y) pointer)
    {
        var (pixels, _) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(pictureName));
        var counts = new List<int>();
        var first = "";
        foreach (var pick in new[] { 0, 1 })
        {
            var dialog = open(Menu(pick));
            var differences = SaveDialogPictureTests.Differences(pixels, dialog.Screen, pointer);
            if (differences.Count == 0)
                return;
            if (counts.Count == 0 || differences.Count < counts.Min())
                first = string.Join(" ", differences.Take(16).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}"));
            counts.Add(differences.Count);
        }

        Assert.Fail($"{pictureName}: pixels differ for both frames ({string.Join(", ", counts)}); {first}");
    }

    [GameDataFact]
    public void Session_2_shows_GAME1_and_after_Right_GAME2()
    {
        AssertPicture("s2_36_load-game1.png", m => new LoadDialog(m, new SaveSession(Files("GAME2", "GAME1")), _ => null),
            (66, 148));
        AssertPicture("s2_37_load-game2.png", m =>
        {
            var dialog = new LoadDialog(m, new SaveSession(Files("GAME2", "GAME1")), _ => null);
            dialog.Update(TimeSpan.Zero, Keys(BiosKey.Right));
            return dialog;
        }, (210, 179));
    }

    [GameDataFact]
    public void Session_3_shows_GAME1()
    {
        AssertPicture("s3_19_laden-menue-game1.png",
            m => new LoadDialog(m, new SaveSession(Files("GAME1", "GAME2")), _ => null), (43, 150));
    }

    /// <summary>Session 6: BOSS, GAME1 … GAME6 in the folder; Right five resp. six times shows GAME5 resp. GAME6.</summary>
    [GameDataTheory]
    [InlineData("s6_07_nr3-laden-auswahl-game5.png", 5)]
    [InlineData("s6_20_nr4-laden-auswahl-game6.png", 6)]
    public void Session_6_shows_the_chosen_game(string pictureName, int rights)
    {
        AssertPicture(pictureName, m =>
        {
            var dialog = new LoadDialog(m, new SaveSession(Files("GAME1", "GAME2", "GAME3", "GAME4", "GAME5", "GAME6",
                "BOSS")), _ => null);
            dialog.Update(TimeSpan.Zero, Keys([.. Enumerable.Repeat(BiosKey.Right, rights)]));
            return dialog;
        }, (160, 100));
    }
}
