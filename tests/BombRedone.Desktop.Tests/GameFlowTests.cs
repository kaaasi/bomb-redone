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

    /// <summary>C4: while the boss screen shows the game stands still, the window holds the sound output back.</summary>
    [Fact]
    public void The_game_is_frozen_while_the_boss_screen_shows()
    {
        var run = new FlowRun(_folder, withData: false);
        run.Until<PlaceholderScreen>();
        Assert.False(run.Flow.Frozen);

        run.Press(BossKeyScreen.F10);
        Assert.True(run.Flow.Frozen);
        run.Press(BiosKey.Space);
        Assert.False(run.Flow.Frozen);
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
    /// #331 (review p3-runde-5 part 2, P3-1): F10 + Esc within a round finishes the round before saving, so BOSS.TWS holds
    /// the remains of the round in play (wind, wall, tank positions), not those of the loaded file. The round of the
    /// reference run, ended by Mass Kill and saved in the dialog "SAVE GAME", is the same round (same clock, same input).
    /// </summary>
    [GameDataFact]
    public void The_boss_key_within_a_round_saves_the_remains_of_the_round_in_play()
    {
        Put("s5-1-grundfall", "GAME");
        var reference = new FlowRun(_folder, withData: true);
        reference.Load("GAME");
        reference.Press(BiosKey.Char('x'));
        reference.UntilRound();
        MassKill(reference);
        reference.Until<ScoreScreen>();
        SaveAs(reference, "REF");

        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        run.UntilRound();
        run.BossKeyAndEsc();
        Assert.False(run.Host.IsRunning);

        var loaded = Image("GAME");
        var expected = Image("REF");
        var saved = Image("BOSS");
        var round = expected.Globals;
        // The new round must differ from the loaded one, else the comparison proves nothing.
        Assert.NotEqual((loaded.Globals.WindValue, loaded.Globals.RoundWind), (round.WindValue, round.RoundWind));
        Assert.Equal((round.WindValue, round.RoundWind, round.RoundWall, round.RoundWallStopsOrBounces, round.RoundWallWarps),
            (saved.Globals.WindValue, saved.Globals.RoundWind, saved.Globals.RoundWall, saved.Globals.RoundWallStopsOrBounces,
                saved.Globals.RoundWallWarps));
        for (var i = 0; i < saved.Records.Count; i++)
        {
            var number = saved.Records.InOrder[i].Account.Number;
            var want = expected.RoundFields(expected.Records.InOrder.Single(p => p.Account.Number == number));
            var got = saved.RoundFields(saved.Records.InOrder[i]);
            Assert.Equal((want.TankX, want.TankY), (got.TankX, got.TankY));
        }
    }

    /// <summary>
    /// #331 (review p3-runde-5 part 2, P3-1): F10 within a round and the space bar back leave the round as it was; ended by
    /// Mass Kill it gives the same status screen, the same tones (plus the NoSound of the boss screen) and the same saved
    /// game as without the boss key.
    /// [ORIGINAL] The boss screen runs inside the keyboard interrupt (BOMB.EXE 0x0DA09) and returns to the interrupted code.
    /// </summary>
    [GameDataFact]
    public void After_the_boss_key_and_space_within_a_round_the_round_ends_as_without_it()
    {
        Put("s5-1-grundfall", "GAME");
        var (plainPixels, plainSound) = PlayRoundToTheEnd(boss: false, "PLAIN");
        var (bossPixels, bossSound) = PlayRoundToTheEnd(boss: true, "BOSSED");

        Assert.Equal(plainPixels, bossPixels);
        // The boss screen adds its NoSound (UC02:013D, C4 of the final check round 6); otherwise the same tones.
        var at = Enumerable.Range(0, bossSound.Length).First(i => i >= plainSound.Length || bossSound[i] != plainSound[i]);
        Assert.Equal(Core.Sound.SoundCommand.NoSound, bossSound[at]);
        Assert.Equal(plainSound, bossSound.Where((_, i) => i != at));
        Assert.Equal(File.ReadAllBytes(FileIn("PLAIN.TWS")), File.ReadAllBytes(FileIn("BOSSED.TWS")));
        Assert.False(File.Exists(FileIn("BOSS.TWS")));
    }

    /// <summary>
    /// #331: after the round end the boss key has no round to finish any more (GameFlow clears it at the round end); F10 +
    /// Esc on the status screen saves the records as the dialog "SAVE GAME" does, the round is not finished a second time
    /// (stocks back, counters).
    /// </summary>
    [GameDataFact]
    public void The_boss_key_after_the_round_end_saves_the_records_as_the_dialog()
    {
        Put("s5-1-grundfall", "GAME");
        PlayRoundToTheEnd(boss: false, "PLAIN");

        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        run.UntilRound();
        MassKill(run);
        run.Until<ScoreScreen>();
        run.BossKeyAndEsc();
        Assert.False(run.Host.IsRunning);

        var plain = Image("PLAIN");
        var saved = Image("BOSS");
        Assert.Equal(plain.Globals.Game, saved.Globals.Game);
        Assert.Equal(plain.Records.Count, saved.Records.Count);
        for (var i = 0; i < plain.Records.Count; i++)
            Assert.Equal(plain.RecordBytes(plain.Records.InOrder[i], i + 1), saved.RecordBytes(saved.Records.InOrder[i], i + 1));
    }

    /// <summary>
    /// Loads GAME, starts the round, lets the shot of the round start play back (with the boss key and the space bar in
    /// between if <paramref name="boss"/>), ends the round by Mass Kill and saves the status as <paramref name="name"/>.
    /// </summary>
    private (byte[] Pixels, Core.Sound.SoundCommand[] Sound) PlayRoundToTheEnd(bool boss, string name)
    {
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        var round = run.UntilRound();
        for (var i = 0; i < 3; i++)
            run.Wait();
        if (boss)
        {
            run.Press(BossKeyScreen.F10);
            Assert.NotNull(run.Flow.BossKey.Boss);
            for (var i = 0; i < 5; i++)
                run.Wait();
            run.Press(BiosKey.Space);
            Assert.Null(run.Flow.BossKey.Boss);
            Assert.Same(round, run.Inner);
        }

        MassKill(run);
        var status = run.Until<ScoreScreen>();
        var pixels = status.Screen.Pixels.ToArray();
        var sound = run.Sound.Commands.ToArray();
        SaveAs(run, name);
        Assert.Equal("", run.Errors.ToString());
        return (pixels, sound);
    }

    /// <summary>Waits for the turn of the player to move, then Ctrl+M and Y (Mass Kill, DS:4547 + DS:453F) and a shot.</summary>
    private static void MassKill(FlowRun run)
    {
        var round = Assert.IsType<PlayfieldRoundScreen>(run.Inner);
        for (var i = 0; i < 1000 && round.PlayingBack; i++)
            run.Wait();
        Assert.False(round.PlayingBack);
        run.Wait();
        run.Held[Core.Turn.Scancode.Ctrl] = run.Held[Core.Turn.Scancode.M] = true;
        run.Wait();
        Array.Clear(run.Held);
        run.Held[Core.Turn.Scancode.Y] = true;
        run.Wait();
        Array.Clear(run.Held);
        // Mass Kill takes effect after the next shot (RoundPlay.MassKill): Space fires.
        run.Held[Core.Turn.Scancode.Space] = true;
        run.Wait();
        Array.Clear(run.Held);
        Assert.True(round.Round.Over, "Mass Kill and the next shot did not end the round.");
    }

    /// <summary>"S" on the status screen, a new name in the dialog "SAVE GAME", saved.</summary>
    private void SaveAs(FlowRun run, string name)
    {
        run.Press(BiosKey.Char('s'));
        run.Until<SaveDialog>();
        run.Press(BiosKey.Char('n'));
        run.Press(0x4700);
        run.Type(name);
        run.Press(BiosKey.Enter);
        run.Press(BiosKey.Char('s'));
        Assert.True(File.Exists(FileIn(name + ".TWS")));
    }

    private SaveImage Image(string name) =>
        SaveImage.Load(Formats.SavedGame.Read(File.ReadAllBytes(FileIn(name + ".TWS"))), new Core.Numerics.TurboPascalRandom(1));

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
    /// <summary>
    /// C1 (final check round 6): the games set in the main menu are the games of the battle. [ORIGINAL] Left and Right on
    /// "Games" change DS:E8A6 itself (BOMB.OVR O2:25C3), the battle sequence compares with the same variable (O3:79A8).
    /// </summary>
    [GameDataFact]
    public void The_games_set_in_the_menu_are_the_games_of_the_battle()
    {
        var run = new FlowRun(_folder, withData: true);
        var menu = run.Until<MenuScreen>(pressing: true);
        for (var i = 0; i < 3; i++)
            run.Press(BiosKey.Down);
        for (var i = 0; i < 7; i++)
            run.Press(BiosKey.Left);
        Assert.Equal(3, menu.Games);

        run.Press(BiosKey.Down);
        run.Press(BiosKey.Enter);
        run.Until<PlayerSelectScreen>();
        run.Type("s");
        run.UntilRound();
        run.BossKeyAndEsc();

        Assert.Equal(3, Image("BOSS").Globals.GamesToPlay);
    }
    /// <summary>
    /// C2 (final check round 6): games added on the status screen ("A", ST9) go into the boss save. [ORIGINAL] ST9 adds
    /// to DS:E8A6 at once, SP13 saves the variables as they are (docs/analyse/speichern.md).
    /// </summary>
    [GameDataFact]
    public void Games_added_on_the_status_screen_go_into_the_boss_save()
    {
        Put("s5-1-grundfall", "GAME");
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Type("a2");
        run.Press(BiosKey.Enter);
        run.Until<ScoreScreen>();
        run.BossKeyAndEsc();

        Assert.Equal(Image("GAME").Globals.GamesToPlay + 2, Image("BOSS").Globals.GamesToPlay);
    }
    /// <summary>
    /// C3/P2-2 (final check round 6): a file with the right header that ends early (one byte of the team table missing)
    /// cannot be read; [APPROX] decision R4-B4: the message goes to the console and the main menu comes back.
    /// </summary>
    [GameDataFact]
    public void A_file_that_ends_early_is_reported_and_the_menu_comes_back()
    {
        Put("s5-1-grundfall", "GAME");
        File.WriteAllBytes(FileIn("GAME.TWS"), File.ReadAllBytes(FileIn("GAME.TWS"))[..^1]);
        var run = new FlowRun(_folder, withData: true);
        run.OpenLoadDialog();

        run.Press(BiosKey.Enter);

        Assert.True(run.Host.IsRunning);
        run.Until<MenuScreen>();
        Assert.StartsWith("Save File is not valid! ", run.Errors.ToString());
    }

    /// <summary>
    /// #478: after a file that cannot be read the main menu stays and works; the load dialog comes only when asked for again.
    /// With the mouse the button is still held on "OK" (y 117 to 125), below which the menu has its entry "Game Options".
    /// </summary>
    [GameDataTheory]
    [InlineData(0)]
    [InlineData(117)]
    [InlineData(124)]
    public void After_a_failed_load_the_menu_stays_open(int mouseY)
    {
        Put("s5-1-grundfall", "GAME");
        File.WriteAllBytes(FileIn("GAME.TWS"), File.ReadAllBytes(FileIn("GAME.TWS"))[..^1]);
        var run = new FlowRun(_folder, withData: true);
        var menu = run.Until<MenuScreen>(pressing: true);
        var before = menu.Screen.Pixels.ToArray();
        if (mouseY > 0)
        {
            Click(50, 150, 1);
            run.Until<LoadDialog>();
            Click(160, mouseY, 5);
        }
        else
        {
            run.Press(BiosKey.Char('l'));
            run.Until<LoadDialog>();
            run.Press(BiosKey.Enter);
        }

        run.Wait();
        Assert.Same(menu, run.Inner);
        Assert.Equal(before, menu.Screen.Pixels);
        for (var i = 0; i < 5; i++)
        {
            Assert.Same(menu, run.Inner);
            run.Wait();
        }

        var selection = menu.Selection;
        run.Press(BiosKey.Down);
        Assert.Same(menu, run.Inner);
        Assert.Equal(selection + 1, menu.Selection);
        Assert.Single(run.Errors.ToString().Split("Save File is not valid! ", StringSplitOptions.RemoveEmptyEntries));

        // The mouse works again, and so does Load Game.
        Click(50, 150, 1);
        run.Until<LoadDialog>();

        void Click(int x, int y, int frames)
        {
            for (var i = 0; i < frames; i++)
                run.Host.Update(FlowRun.Frame, new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 2 * x, MouseY = y });
            run.Wait();
        }
    }
}
