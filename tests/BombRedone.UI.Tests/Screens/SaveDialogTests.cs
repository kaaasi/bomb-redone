using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Dialog "SAVE GAME" (O3:46DE) and name editor (O3:37FF) with synthetic fonts: keys, mouse, files.</summary>
public sealed class SaveDialogTests
{
    private static readonly byte[] Dac = new byte[768];

    private static (SaveDialog Dialog, SaveSession Session, MemorySaveStorage Files, List<SaveDialogResult> Results) Open(
        string? name = null, bool autosave = false, MemorySaveStorage? files = null)
    {
        files ??= new MemorySaveStorage();
        var session = new SaveSession(files) { Autosave = autosave };
        if (name is not null)
            session.Name = name;
        var records = new BattleRecords(
        [
            new BattlePlayer(new PlayerAccount(1, "Player 1"), PlayerControl.Keyboard, null, 1),
            new BattlePlayer(new PlayerAccount(2, "Player 2"), PlayerControl.Keyboard, null, 2),
        ]);
        var image = SaveImage.ForBattle(records, new SaveGlobals(), new byte[SaveImage.TeamTableSize]);
        var results = new List<SaveDialogResult>();
        var background = new Surface();
        background.Pixels.AsSpan().Fill(33);
        var dialog = new SaveDialog(ShopScreenTests.Fonts, background, Dac, session, image, r =>
        {
            results.Add(r);
            return null;
        });
        return (dialog, session, files, results);
    }

    private static ScreenInput Keys(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    private static ScreenInput Click(int x, int y) => new(Mouse: MouseButtons.Left) { MouseX = 2 * x, MouseY = y };

    [Fact]
    public void Opening_proposes_the_first_free_GAMEn()
    {
        var files = new MemorySaveStorage();
        files.Write("GAME1", [1]);
        var (_, session, _, _) = Open(files: files);
        Assert.Equal("GAME2", session.Name);
    }

    [Fact]
    public void S_saves_under_the_name_and_ends_the_dialog()
    {
        var (dialog, _, files, results) = Open("GAME3");
        Assert.Null(dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('s'))));
        Assert.Equal([SaveDialogResult.Saved], results);
        Assert.Equal(["write:GAME3"], files.Log);
    }

    [Fact]
    public void C_ends_without_a_file_and_Q_saves_before_quitting()
    {
        var (dialog, _, files, results) = Open("GAME3");
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('c')));
        Assert.Equal([SaveDialogResult.Cancelled], results);
        Assert.Empty(files.Log);

        (dialog, _, files, results) = Open("GAME3");
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('Q')));
        Assert.Equal([SaveDialogResult.Quit], results);
        Assert.Equal(["write:GAME3"], files.Log);
    }

    [Fact]
    public void A_switches_autosave_and_stays()
    {
        var (dialog, session, _, results) = Open("GAME3");
        Assert.Same(dialog, dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('a'))));
        Assert.True(session.Autosave);
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('A')));
        Assert.False(session.Autosave);
        Assert.Empty(results);
    }

    [Fact]
    public void An_extended_key_is_read_as_zero_and_its_scan_code()
    {
        // Del (scan code 53h = "S") saves like S; Left (4Bh = "K") does nothing.
        var (dialog, _, files, results) = Open("GAME3");
        Assert.Same(dialog, dialog.Update(TimeSpan.Zero, Keys(BiosKey.Left)));
        dialog.Update(TimeSpan.Zero, Keys(0x5300));
        Assert.Equal([SaveDialogResult.Saved], results);
        Assert.Equal(["write:GAME3"], files.Log);
    }

    [Fact]
    public void The_mouse_chooses_after_the_buttons_are_released()
    {
        var (dialog, session, files, results) = Open("GAME3");
        Assert.Same(dialog, dialog.Update(TimeSpan.Zero, Click(220, 105)));
        Assert.False(session.Autosave);
        dialog.Update(TimeSpan.Zero, ScreenInput.None);
        Assert.True(session.Autosave);

        dialog.Update(TimeSpan.Zero, Click(95, 105));
        Assert.Empty(results);
        dialog.Update(TimeSpan.Zero, ScreenInput.None);
        Assert.Equal([SaveDialogResult.Quit], results);
        Assert.Equal(["write:GAME3"], files.Log);
    }

    [Theory]
    [InlineData(160, 105, 1)]
    [InlineData(160, 120, 2)]
    [InlineData(160, 135, 3)]
    [InlineData(220, 105, 4)]
    [InlineData(95, 105, 5)]
    [InlineData(135, 105, 0)]
    [InlineData(160, 100, 0)]
    [InlineData(260, 105, 0)]
    public void Buttons_have_exclusive_limits(int x, int y, int choice)
    {
        Assert.Equal(choice, SaveDialog.Hit(x, y));
    }

    [Fact]
    public void The_name_editor_takes_letters_and_digits_in_upper_case_and_at_most_eight()
    {
        var (dialog, session, files, _) = Open("GAME1");
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('N')));
        Assert.True(dialog.EditingName);
        // Backspace clears "1"; "x", "_" (not taken), "y", "1"; the cursor stays on the eighth character, "5" is last.
        dialog.Update(TimeSpan.Zero, Keys([0x0E08, .. "x_y12345".Select(BiosKey.Char), BiosKey.Enter]));
        Assert.False(dialog.EditingName);
        Assert.Equal("GAMEXY15", session.Name);

        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('s')));
        Assert.Equal(["write:GAMEXY15"], files.Log);
    }

    [Fact]
    public void Del_and_Home_leave_blanks_and_Esc_finishes_like_Enter()
    {
        var (dialog, session, _, _) = Open("GAME1");
        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('n'), BiosKey.Left, BiosKey.Left, 0x5300, BiosKey.Escape));
        Assert.Equal("GAM 1", session.Name);

        dialog.Update(TimeSpan.Zero, Keys(BiosKey.Char('n'), 0x4700, BiosKey.Char('b'), BiosKey.Enter));
        Assert.Equal("B", session.Name);
    }
}
