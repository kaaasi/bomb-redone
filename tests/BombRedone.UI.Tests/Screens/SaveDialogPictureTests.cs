using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Dialog "SAVE GAME" and its name editor against the DOSBox pictures of sessions 3, 5 and 6 (README bilder/runde-1).
/// The pictures show the dialog on the background of the status screens; the only pixels that may differ are those of
/// the mouse pointer, which the mouse driver draws into video memory. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class SaveDialogPictureTests
{
    internal static ShopFonts Fonts() => ShopFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create());

    /// <summary>The background of the status screens (any players: the background does not depend on them).</summary>
    internal static ScoreScreen Rating(ShopFonts fonts) =>
        new(fonts, [new ScoreLine(new PlayerAccount(1, "Player 1"), (63, 0, 0))], 1, 10, buttons: true, (_, _, s) => s);

    internal static SaveDialog Open(string? name, bool autosave, MemorySaveStorage? storage = null)
    {
        var fonts = Fonts();
        var rating = Rating(fonts);
        var session = new SaveSession(storage ?? new MemorySaveStorage()) { Autosave = autosave };
        if (name is not null)
            session.Name = name;
        var image = SaveImage.ForBattle(TwoPlayers(), new SaveGlobals(), new byte[SaveImage.TeamTableSize]);
        return new SaveDialog(fonts, rating.Background, rating.Dac, session, image, _ => null);
    }

    internal static BattleRecords TwoPlayers() => new(
    [
        new BattlePlayer(new PlayerAccount(1, "Player 1"), PlayerControl.Keyboard, null, 1),
        new BattlePlayer(new PlayerAccount(2, "Player 2"), PlayerControl.Keyboard, null, 2),
    ]);

    /// <summary>Pixels that differ, outside the box around the mouse pointer (x, y)–(x + 11, y + 18) of the picture.</summary>
    internal static List<(int X, int Y, byte Picture, byte Screen)> Differences(byte[] picture, Surface screen,
        (int X, int Y)? pointer)
    {
        var result = new List<(int, int, byte, byte)>();
        for (var y = 0; y < 200; y++)
        {
            for (var x = 0; x < 320; x++)
            {
                if (pointer is { } p && x >= p.X && x <= p.X + 11 && y >= p.Y && y <= p.Y + 18)
                    continue;
                var expected = picture[y * 320 + x];
                var actual = screen[x, y];
                if (expected != actual)
                    result.Add((x, y, expected, actual));
            }
        }

        return result;
    }

    [GameDataTheory]
    [InlineData("s3_13_save-menue-game1.png", "GAME1", false, 234, 135)]
    [InlineData("s5_03_a1-save-game1.png", "GAME1", false, 160, 100)]
    [InlineData("s5_05_a2-save-autosave-on.png", "GAME2", true, 160, 100)]
    [InlineData("s5_08_a2-save-game2-dialog.png", "GAME2", true, 160, 100)]
    [InlineData("s6_06_nr3-save-game5.png", "GAME5", false, 160, 100)]
    [InlineData("s6_18_nr4-save-game6.png", "GAME6", false, 160, 100)]
    public void Dialog_is_pixel_equal_to_the_picture(string pictureName, string name, bool autosave, int pointerX,
        int pointerY)
    {
        var (pixels, _) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(pictureName));
        var dialog = Open(name, autosave);
        AssertEqual(pixels, dialog.Screen, (pointerX, pointerY));
    }

    /// <summary>
    /// Session 3, flow 1: N opens the editor with GAME1 and the cursor behind it (s3_14); Backspace clears the "1" and
    /// the cell after it, "2" is written there (s3_15); Enter closes the editor and shows the new name (s3_16).
    /// </summary>
    [GameDataFact]
    public void Name_editor_is_pixel_equal_to_the_pictures_of_session_3()
    {
        var dialog = Open("GAME1", autosave: false);
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('n')));
        Assert.True(dialog.EditingName);
        AssertEqual(Picture("s3_14_save-dateiname-game1.png"), dialog.Screen, null);

        dialog.Update(TimeSpan.Zero, Keys(0x0E08, BiosKey.Char('2')));
        AssertEqual(Picture("s3_15_save-dateiname-game2.png"), dialog.Screen, null);

        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Enter));
        Assert.False(dialog.EditingName);
        AssertEqual(Picture("s3_16_save-menue-game2.png"), dialog.Screen, (172, 120));
    }

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static byte[] Picture(string name) => PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(name)).Pixels;

    internal static void AssertEqual(byte[] picture, Surface screen, (int X, int Y)? pointer)
    {
        var differences = Differences(picture, screen, pointer);
        Assert.True(differences.Count == 0, $"{differences.Count} pixels differ, first: " +
            string.Join(" ", differences.Take(30).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Screen}")));
    }
}
