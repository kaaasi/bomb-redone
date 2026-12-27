using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>The settings within a program run (E3): opened from the main menu, outside the recording.</summary>
public sealed class SettingsRunTests : IDisposable
{
    private readonly ReplayRig _rig = new(withData: true);
    private readonly UnsteadyOutput _output = new(1);
    private readonly bool[] _held = new bool[Scancode.Count];

    public void Dispose() => _rig.Dispose();

    private static ScreenInput Typed(params ushort[] keys) => new(KeyPressed: true) { Keys = keys };

    /// <summary>A run that shows the main menu.</summary>
    private ProgramRun StartMenu(bool record = true)
    {
        var run = _rig.Start(_output, () => [.. _held], record: record);
        for (var i = 0; i < 1000 && run.Flow!.BossKey.Inner is not MenuScreen; i++)
            run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true));
        Assert.IsType<MenuScreen>(run.Flow!.BossKey.Inner);
        return run;
    }

    private static MenuScreen Menu(ProgramRun run) => Assert.IsType<MenuScreen>(run.Flow!.BossKey.Inner);

    [GameDataFact]
    public void S_shows_the_settings_and_Esc_goes_back_to_the_menu()
    {
        using var run = StartMenu();
        var game = run.Shown;
        run.Update(ReplayRig.Frame, Typed(BiosKey.Char('s')));
        Assert.IsType<SettingsScreen>(run.Shown.Current);
        Assert.True(run.IsRunning);
        var dac = Menu(run).Dac.ToArray();

        run.Update(ReplayRig.Frame, Typed(BiosKey.Left));
        run.Update(TimeSpan.FromSeconds(5), ScreenInput.None);
        Assert.Equal(dac, Menu(run).Dac.ToArray());
        Assert.False(File.Exists(_rig.SettingsFile));
        var resets = _rig.ElapsedResets;
        run.Update(ReplayRig.Frame, Typed(BiosKey.Escape));

        Assert.Same(game, run.Shown);
        Assert.Equal(resets + 1, _rig.ElapsedResets);
        Assert.Equal(90, RemakeSettings.Parse(File.ReadAllText(_rig.SettingsFile)).Volume);
    }

    /// <summary>The window closed within the settings: what was changed stays, and the recording has its end.</summary>
    [GameDataFact]
    public void Closing_the_window_keeps_the_changes()
    {
        using (var run = StartMenu())
        {
            run.Update(ReplayRig.Frame, Typed(BiosKey.Char('s')));
            run.Update(ReplayRig.Frame, Typed(BiosKey.Left));
            run.WindowClosed();
        }

        Assert.Equal(90, RemakeSettings.Parse(File.ReadAllText(_rig.SettingsFile)).Volume);
        using var replay = _rig.Start(new UnsteadyOutput(2), replay: _rig.OnlyRecording);
        _rig.Replay(replay, new UnsteadyOutput(2));
        Assert.Contains("window was closed", ReplayRig.Message(replay));
    }

    /// <summary>What is down when the settings close does nothing in the menu until it is let go.</summary>
    [GameDataFact]
    public void A_button_held_while_the_settings_close_does_not_reach_the_menu()
    {
        using var run = StartMenu();
        run.Update(ReplayRig.Frame, Typed(BiosKey.Char('s')));
        run.Update(ReplayRig.Frame, ScreenInput.None);
        var screen = Assert.IsType<SettingsScreen>(run.Shown.Current);
        // "Done" lies over the entry of the main menu at this place.
        var row = screen.Rows.ToList().FindIndex(r => r.Label == "Done");
        ScreenInput At(MouseButtons mouse, int y) => new(Mouse: mouse) { MouseX = 320, MouseY = y };
        run.Update(ReplayRig.Frame, At(MouseButtons.Left, SettingsScreen.FirstRowTop + row * SettingsScreen.RowPitch + 4));
        Assert.Same(run.Flow!.KeyHelp, run.Shown.Current);

        const int players = 135;
        for (var i = 0; i < 5; i++)
            run.Update(ReplayRig.Frame, At(MouseButtons.Left, players));
        run.Update(ReplayRig.Frame, At(MouseButtons.None, players));
        run.Update(ReplayRig.Frame, At(MouseButtons.None, players));
        Assert.Equal((0, 2), (Menu(run).Selection, Menu(run).Players));

        run.Update(ReplayRig.Frame, At(MouseButtons.Right, players));
        run.Update(ReplayRig.Frame, At(MouseButtons.None, players));
        Assert.Equal((2, 3), (Menu(run).Selection, Menu(run).Players));
    }

    [Fact]
    public void Held_keys_and_their_repetition_count_again_once_they_are_up()
    {
        var held = new bool[Scancode.Count];
        held[KeyHelpKeyScreen.ScanS] = held[Scancode.Up] = true;
        var back = new HeldBack();
        Assert.Same(held, back.Held(held));
        back.Start(held, ScreenInput.None);
        var typed = Typed(BiosKey.Char('s'), BiosKey.Down);

        Assert.DoesNotContain(true, back.Held(held));
        Assert.Equal([BiosKey.Down], back.Input(typed, () => held).Keys);
        held[Scancode.Up] = false;
        back.Input(typed, () => held);
        held[Scancode.Up] = true;
        Assert.True(back.Held(held)[Scancode.Up]);
        Assert.False(back.Held(held)[KeyHelpKeyScreen.ScanS]);
        held[KeyHelpKeyScreen.ScanS] = false;
        Assert.Equal(2, back.Input(typed, () => held).Keys.Count);
        held[KeyHelpKeyScreen.ScanS] = true;
        Assert.Same(held, back.Held(held));
    }

    /// <summary>
    /// A battle after a visit to the settings replays without them, without a file and without the time they were open; nothing
    /// is stored.
    /// </summary>
    [GameDataFact]
    public void A_run_with_a_visit_to_the_settings_replays_alike()
    {
        var player = new RandomPlayer(3) { Computers = [2, 3] };
        List<UpdateTrace> recorded;
        using (var run = StartMenu())
        {
            run.Update(ReplayRig.Frame, Typed(BiosKey.Char('s')));
            for (var i = 0; i < 400; i++)
                run.Update(ReplayRig.Frame, Typed(i % 2 == 0 ? BiosKey.Left : BiosKey.Down));
            run.Update(ReplayRig.Frame, Typed(BiosKey.Escape));
            Assert.Same(run.Flow!.KeyHelp, run.Shown.Current);
            recorded = _rig.Play(run, player, _output, 4_000);
            run.WindowClosed();
        }

        Assert.Contains(nameof(PlayfieldRoundScreen), _rig.Visited);
        Assert.True(File.Exists(_rig.SettingsFile));
        Directory.Delete(_rig.Settings, recursive: true);
        var before = _rig.Snapshot();
        var output = new UnsteadyOutput(2);
        using var replay = _rig.Start(output, replay: _rig.OnlyRecording);
        var replayed = _rig.Replay(replay, output);

        Assert.StartsWith("Bomb Redone 0.9.0 - Replay The replay is over:", ReplayRig.Message(replay));
        Assert.Equal(recorded, replayed.TakeLast(recorded.Count));
        Assert.Equal(before, _rig.Snapshot());
    }

    /// <summary>During a battle S does nothing: there is no way to the settings.</summary>
    [GameDataFact]
    public void No_settings_outside_the_main_menu()
    {
        using var run = StartMenu();
        run.Update(ReplayRig.Frame, Typed(BiosKey.Down, BiosKey.Down, BiosKey.Down, BiosKey.Down, BiosKey.Enter));
        Assert.IsType<PlayerSelectScreen>(run.Flow!.BossKey.Inner);
        run.Update(ReplayRig.Frame, Typed(BiosKey.Char('s')));
        for (var i = 0; i < 300; i++)
            run.Update(ReplayRig.Frame, i % 10 == 0 ? Typed(BiosKey.Char('s')) : ScreenInput.None);
        Assert.IsType<PlayfieldRoundScreen>(run.Flow.BossKey.Inner);
        Assert.Same(run.Flow.KeyHelp, run.Shown.Current);
    }
}
