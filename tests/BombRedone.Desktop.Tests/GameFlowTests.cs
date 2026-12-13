using BombRedone.Core.Save;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// The desktop sequence of #302 end to end with simulated input and a temporary game folder: saving (dialog "SAVE GAME",
/// boss key F10 + Esc), ending the program, loading in a new program run and continuing. Saved games of the reference
/// repository are copied into the temporary folder only, never into this repository (AGENTS.md 2.1).
/// </summary>
public sealed class GameFlowTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-flow-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string FileIn(string name) => Path.Combine(_folder, name);

    /// <summary>Copies the saved game <paramref name="stand"/> of the reference repository as NAME.TWS.</summary>
    private void Put(string stand, string name) =>
        File.Copy(SavedGames.Path(stand + ".TWS"), FileIn(name + ".TWS"));

    // ---- without original files (as in CI) ----

    [Fact]
    public void Without_original_files_the_title_is_skipped_and_the_placeholder_stays()
    {
        var run = new FlowRun(_folder, withData: false);

        run.Until<PlaceholderScreen>();

        Assert.Contains("No original files.", run.Errors.ToString());
        Assert.Empty(run.Sound.Commands);
    }

    [Fact]
    public void Esc_on_the_boss_screen_before_any_battle_ends_the_program_without_a_file()
    {
        var run = new FlowRun(_folder, withData: false);
        run.Until<PlaceholderScreen>();

        run.BossKeyAndEsc();

        Assert.False(run.Host.IsRunning);
        Assert.Contains("Boss key: no battle has been played yet, nothing saved.", run.Errors.ToString());
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }

    [Fact]
    public void Space_on_the_boss_screen_returns_to_the_interrupted_screen()
    {
        var run = new FlowRun(_folder, withData: false);
        var placeholder = run.Until<PlaceholderScreen>();

        run.Press(BossKeyScreen.F10);
        Assert.NotNull(run.Flow.BossKey.Boss);
        run.Press(BiosKey.Space);

        Assert.True(run.Host.IsRunning);
        Assert.Null(run.Flow.BossKey.Boss);
        Assert.Same(placeholder, run.Inner);
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }

    // ---- with original files ----

    [GameDataFact]
    public void Load_Game_offers_the_TWS_files_of_the_folder_sorted()
    {
        Put("s5-1-grundfall", "game2");
        Put("s5-1-grundfall", "BOSS");
        File.WriteAllBytes(FileIn("BOMB.CFG"), [0]);
        var run = new FlowRun(_folder, withData: true);

        var dialog = run.OpenLoadDialog();

        Assert.Equal(["BOSS", "GAME2"], dialog.Names);
    }

    /// <summary>
    /// Speichern, Beenden, Laden, Fortsetzen: load a game, save it under a new name in the dialog "SAVE GAME", go on,
    /// F10 + Esc (BOSS.TWS, program ends); a new program run loads both files, shows the same status screen for the new
    /// name and continues.
    /// </summary>
    [GameDataFact]
    public void Saving_ending_loading_and_continuing_go_through_the_game_folder()
    {
        Put("s5-1-grundfall", "GAME");
        var first = new FlowRun(_folder, withData: true);
        var status = first.Load("GAME");
        var loadedPixels = status.Screen.Pixels.ToArray();

        first.Press(BiosKey.Char('s'));
        first.Until<SaveDialog>();
        first.Press(BiosKey.Char('n'));
        first.Press(0x4700);
        first.Type("NEU");
        first.Press(BiosKey.Enter);
        first.Press(BiosKey.Char('s'));
        Assert.True(File.Exists(FileIn("NEU.TWS")));
        Assert.Equal(File.ReadAllBytes(FileIn("NEU.TWS")).Length, File.ReadAllBytes(FileIn("GAME.TWS")).Length);
        first.Wait();
        Assert.IsNotType<SaveDialog>(first.Inner);
        Assert.IsNotType<ScoreScreen>(first.Inner);

        first.BossKeyAndEsc();
        Assert.False(first.Host.IsRunning);
        Assert.True(File.Exists(FileIn("BOSS.TWS")));
        Assert.Equal("", first.Errors.ToString());

        var second = new FlowRun(_folder, withData: true);
        Assert.Equal(["BOSS", "GAME", "NEU"], second.OpenLoadDialog().Names);
        var third = new FlowRun(_folder, withData: true);
        var reloaded = third.Load("NEU");
        Assert.Equal(loadedPixels, reloaded.Screen.Pixels.ToArray());

        third.Press(BiosKey.Char('x'));
        third.Wait();
        Assert.True(third.Host.IsRunning);
        Assert.IsNotType<ScoreScreen>(third.Inner);
        Assert.Equal("", third.Errors.ToString());

        var fourth = new FlowRun(_folder, withData: true);
        fourth.Load("BOSS");
        fourth.Press(BiosKey.Char('x'));
        fourth.Wait();
        Assert.True(fourth.Host.IsRunning);
        Assert.Equal("", fourth.Errors.ToString());
    }

    /// <summary>"Q" in the dialog "SAVE GAME" saves under the name and ends the program (docs/analyse/speichern.md SP7).</summary>
    [GameDataFact]
    public void Q_in_the_save_dialog_saves_and_ends_the_program()
    {
        Put("s5-1-grundfall", "GAME");
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        File.Delete(FileIn("GAME.TWS"));

        run.Press(BiosKey.Char('s'));
        run.Until<SaveDialog>();
        run.Press(BiosKey.Char('q'));

        Assert.False(run.Host.IsRunning);
        Assert.Equal(["GAME.TWS"], Directory.GetFiles(_folder).Select(Path.GetFileName));
        Assert.Equal("", run.Errors.ToString());
    }

    /// <summary>
    /// F10 within a round, then Esc: BOSS.TWS holds the game of the round (the round is finished first), the program ends;
    /// loading BOSS shows the status screen of that game.
    /// </summary>
    [GameDataFact]
    public void The_boss_key_within_a_round_saves_BOSS_and_ends_the_program()
    {
        Put("s5-1-grundfall", "GAME");
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        run.UntilRound();

        run.BossKeyAndEsc();

        Assert.False(run.Host.IsRunning);
        Assert.Equal("", run.Errors.ToString());
        var saved = SaveImage.Load(Formats.SavedGame.Read(File.ReadAllBytes(FileIn("BOSS.TWS"))),
            new Core.Numerics.TurboPascalRandom(1));
        var loaded = SaveImage.Load(Formats.SavedGame.Read(File.ReadAllBytes(FileIn("GAME.TWS"))),
            new Core.Numerics.TurboPascalRandom(1));
        // The round after the status screen of game n is game n + 1, the current game DS:47E2 that BOSS holds.
        Assert.Equal(loaded.Globals.Game + 1, saved.Globals.Game);

        var next = new FlowRun(_folder, withData: true);
        next.Load("BOSS");
        Assert.Equal("", next.Errors.ToString());
    }

    /// <summary>
    /// SP-R3: the file is gone between the load dialog and reading it. [APPROX] decision R4-B4: the message goes to the
    /// console and the main menu comes back.
    /// </summary>
    [GameDataFact]
    public void A_file_gone_before_loading_is_reported_and_the_menu_comes_back()
    {
        Put("s5-1-grundfall", "GAME");
        var run = new FlowRun(_folder, withData: true);
        run.OpenLoadDialog();
        File.Delete(FileIn("GAME.TWS"));

        run.Press(BiosKey.Enter);

        Assert.True(run.Host.IsRunning);
        run.Until<MenuScreen>();
        Assert.StartsWith("Save File is not valid! ", run.Errors.ToString());
    }

    /// <summary>T3d: a file with a wrong header ends the program; [APPROX] the message goes to the console.</summary>
    [GameDataFact]
    public void A_file_with_a_wrong_header_is_reported_and_ends_the_program()
    {
        File.WriteAllBytes(FileIn("GAME.TWS"), new byte[64]);
        var run = new FlowRun(_folder, withData: true);
        run.OpenLoadDialog();

        run.Press(BiosKey.Enter);

        Assert.False(run.Host.IsRunning);
        Assert.StartsWith("Save File is not valid! ", run.Errors.ToString());
    }
}
