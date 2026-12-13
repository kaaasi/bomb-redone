using BombRedone.Tests.Support;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Status screens and the dialog "SAVE GAME" of DOSBox session 7, blocks B–E (spur abgleich-s7,
/// docs/analyse/bildvergleich-s7.md section 6): each block saved its lead-in at the status screen and loaded it again, so
/// the status before the save and after loading shows the records of the saved game. The mouse cursor of the recording is
/// left out. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class MenuScreensS7Tests(ITestOutputHelper output)
{
    /// <summary>
    /// The status of the saved game (games played = +04h of the file, total +18h); the cursor at (160, 100), in block D
    /// where the mouse player left it (295, 19).
    /// </summary>
    [GameDataTheory]
    [InlineData("s7_22_b-laden-wertung.png", "s7-2-schild-vorlauf.TWS", 160, 100)]
    [InlineData("s7_53_c-status-13.png", "s7-4-lenkung-vorlauf.TWS", 160, 100)]
    [InlineData("s7_84_d-status-11.png", "s7-5-maus-vorlauf.TWS", 295, 19)]
    [InlineData("s7_110_e-status-1.png", "s7-6-blitz-vorlauf.TWS", 160, 100)]
    public void Status_of_the_saved_game_matches(string picture, string save, int cursorX, int cursorY)
    {
        var image = S7Saves.Load(save);
        S7Pictures.AssertStatus(picture, image.Records.InOrder.Select(r => r.Account), image.Globals.Game,
            image.Globals.GamesToPlay, (cursorX, cursorY), output);
    }

    /// <summary>The dialog with the name GAME1 (autosave off) over the status screen; the cursor at its place in the picture.</summary>
    [GameDataTheory]
    [InlineData("s7_21_b-save-dialog.png", 160, 100)]
    [InlineData("s7_54_c-save-dialog.png", 160, 100)]
    [InlineData("s7_85_d-save-dialog.png", 295, 19)]
    [InlineData("s7_111_e-save-dialog.png", 160, 100)]
    public void Save_dialog_matches(string picture, int pointerX, int pointerY)
    {
        var (pixels, _) = S7Pictures.Read(picture);
        var dialog = SaveDialogPictureTests.Open("GAME1", autosave: false);
        var diff = SaveDialogPictureTests.Differences(pixels, dialog.Screen, (pointerX, pointerY));
        output.WriteLine($"{picture}: {diff.Count} pixels outside the pointer " + string.Join(" ", diff.Take(10)));
        SaveDialogPictureTests.AssertEqual(pixels, dialog.Screen, (pointerX, pointerY));
    }
}
