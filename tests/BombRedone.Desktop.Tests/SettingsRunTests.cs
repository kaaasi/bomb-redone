using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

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

    /// <summary>The keys for the choice in the settings: Enter, the new key, everything up.</summary>
    private void ChooseKey(ProgramRun run, List<Keys> keyboard, TurnKey action, params Keys[] pressed)
    {
        var screen = Assert.IsType<SettingsScreen>(run.Shown.Current);
        Assert.Equal("Keys in a Turn", screen.Title);
        while (screen.Selection > (int)action)
            run.Update(ReplayRig.Frame, Typed(BiosKey.Up));
        while (screen.Selection < (int)action)
            run.Update(ReplayRig.Frame, Typed(BiosKey.Down));
        keyboard.Add(Keys.Enter);
        run.Update(ReplayRig.Frame, Typed(BiosKey.Enter));
        run.Update(ReplayRig.Frame, ScreenInput.None);
        keyboard.AddRange(pressed);
        run.Update(ReplayRig.Frame, ScreenInput.None);
        keyboard.Clear();
        run.Update(ReplayRig.Frame, ScreenInput.None);
    }

    [GameDataFact]
    public void Keys_are_chosen_refused_and_stored()
    {
        List<Keys> keyboard = [];
        using var run = _rig.Start(_output, keyboard: () => keyboard);
        for (var i = 0; i < 1000 && run.Flow!.BossKey.Inner is not MenuScreen; i++)
            run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true));
        run.Update(ReplayRig.Frame, Typed(BiosKey.Char('s')));
        var screen = Assert.IsType<SettingsScreen>(run.Shown.Current);
        while (screen.Rows[screen.Selection].Label != "Keys")
            run.Update(ReplayRig.Frame, Typed(BiosKey.Down));
        run.Update(ReplayRig.Frame, Typed(BiosKey.Enter));

        ChooseKey(run, keyboard, TurnKey.Fire, Keys.F);
        Assert.Equal("F/Enter", screen.Rows[(int)TurnKey.Fire].Value);
        ChooseKey(run, keyboard, TurnKey.TurretLeft, Keys.F);
        Assert.Equal("Used already: Fire", screen.BottomLine);
        ChooseKey(run, keyboard, TurnKey.TurretLeft, Keys.Y);
        Assert.Equal("This key cannot be used.", screen.BottomLine);
        ChooseKey(run, keyboard, TurnKey.TurretLeft, Keys.Escape);
        Assert.Contains("Esc: back", screen.BottomLine);
        // Shift is no key of its own: the choice goes on until Tab comes.
        ChooseKey(run, keyboard, TurnKey.NextWeapon, Keys.LeftShift, Keys.B);
        ChooseKey(run, keyboard, TurnKey.TurretLeft, Keys.Tab);
        Assert.Equal(["Tab", "B", "Shift-B"], new[] { TurnKey.TurretLeft, TurnKey.NextWeapon, TurnKey.PreviousWeapon }
            .Select(k => screen.Rows[(int)k].Value));

        run.Update(ReplayRig.Frame, Typed(BiosKey.Escape));
        run.Update(ReplayRig.Frame, Typed(BiosKey.Escape));
        Assert.Same(run.Flow!.KeyHelp, run.Shown.Current);
        Assert.Equal([(TurnKey.TurretLeft, Keys.Tab), (TurnKey.NextWeapon, Keys.B), (TurnKey.Fire, Keys.F)],
            RemakeSettings.Parse(File.ReadAllText(_rig.SettingsFile)).Keys.Changed);
    }

    private static readonly KeyBindings AllChanged = KeyBindings.Of(
    [
        (TurnKey.TurretLeft, Keys.A), (TurnKey.TurretRight, Keys.D), (TurnKey.PowerUp, Keys.W), (TurnKey.PowerDown, Keys.S),
        (TurnKey.FastPowerUp, Keys.R), (TurnKey.FastPowerDown, Keys.Left), (TurnKey.NextWeapon, Keys.Q),
        (TurnKey.PreviousWeapon, Keys.Tab), (TurnKey.Fire, Keys.NumPad5), (TurnKey.Direction, Keys.Space),
        (TurnKey.GuidanceH, Keys.OemComma), (TurnKey.GuidanceV, Keys.PageUp),
    ]);

    /// <summary>The keys of <paramref name="player"/> as somebody with <paramref name="bindings"/> presses them.</summary>
    private static Func<IReadOnlyCollection<Keys>> Keyboard(RandomPlayer player, KeyBindings bindings)
    {
        var keys = new Dictionary<int, Keys>
        {
            [Scancode.LeftShift] = Keys.LeftShift,
            [Scancode.Left] = Keys.Left, [Scancode.Right] = Keys.Right, [Scancode.Up] = Keys.Up, [Scancode.Down] = Keys.Down,
            [Scancode.PageUp] = Keys.PageUp, [Scancode.PageDown] = Keys.PageDown, [Scancode.Tab] = Keys.Tab,
            [Scancode.I] = Keys.I, [Scancode.Space] = Keys.Space,
        };
        foreach (var (_, key) in bindings.Changed)
        {
            if (bindings.CodesOf(key) is [var code])
                keys[code] = key;
        }

        return () =>
        {
            var held = player.Held();
            return [.. keys.Where(k => held[k.Key]).Select(k => k.Value)];
        };
    }

    private static readonly int[] Checkpoints = [.. Enumerable.Range(1, 40).Select(i => i * CheckpointTaker.Interval - 3)];

    /// <summary>
    /// The same battle played with the original keys and with changed ones is the same battle; only the key overview differs.
    /// The recording of the second, with the overview open at checkpoints, replays without the settings.
    /// </summary>
    [GameDataFact]
    public void A_battle_with_changed_keys_is_the_same_and_replays_with_the_overview_open()
    {
        RandomPlayer Player() => new(5) { HelpAt = Checkpoints };
        var first = Player();
        List<UpdateTrace> original, changed;
        using (var run = _rig.Start(_output, record: false, keyboard: Keyboard(first, KeyBindings.Original)))
            original = _rig.Play(run, first, _output, 12_000);
        _rig.PutSettings(new RemakeSettings { Keys = AllChanged });
        var second = Player();
        var output = new UnsteadyOutput(1);
        var helped = new HashSet<int>();
        using (var run = _rig.Start(output, keyboard: Keyboard(second, AllChanged)))
        {
            changed = [];
            for (var i = 0; i < original.Count; i++)
            {
                changed.AddRange(_rig.Play(run, second, output, 1, i + 1));
                if (run.Flow!.KeyHelp.Help is not null)
                    helped.Add(i);
            }

            run.WindowClosed();
        }

        Assert.Equal(original.Select(t => (t.Seed, t.Sound)), changed.Select(t => (t.Seed, t.Sound)));
        Assert.True(original.Select(t => t.Seed).Distinct().Count() > 10);
        var different = Enumerable.Range(0, original.Count).Where(i => original[i].Screen != changed[i].Screen).ToHashSet();
        Assert.NotEmpty(different);
        Assert.Subset(helped, different);
        Assert.Contains(helped, i => (i + 1) % CheckpointTaker.Interval == 0);

        Directory.Delete(_rig.Settings, recursive: true);
        var replayOutput = new UnsteadyOutput(2);
        using var replay = _rig.Start(replayOutput, replay: _rig.OnlyRecording);
        Assert.Equal(changed, _rig.Replay(replay, replayOutput));
        Assert.Contains("window was closed", ReplayRig.Message(replay));
        Assert.False(Directory.Exists(_rig.Settings));
    }

    /// <summary>Other keys in the recording than the game showed give another picture: the checkpoints find it.</summary>
    [GameDataFact]
    public void The_keys_of_the_overview_come_from_the_recording()
    {
        _rig.PutSettings(new RemakeSettings { Keys = AllChanged });
        var player = new RandomPlayer(5) { HelpAt = Checkpoints };
        using (var run = _rig.Start(_output, keyboard: Keyboard(player, AllChanged)))
        {
            _rig.Play(run, player, _output, 6_000);
            run.WindowClosed();
        }

        var copy = Path.Combine(_rig.Game, "copy.bombrec");
        RecordingCopy.Write(_rig.OnlyRecording, copy, (kind, payload) => kind == RecordKind.Bindings ? [0] : payload);
        using var replay = _rig.Start(new UnsteadyOutput(2), replay: copy);
        _rig.Replay(replay, new UnsteadyOutput(2));
        Assert.Contains("another picture", ReplayRig.Message(replay));

        RecordingCopy.Write(_rig.OnlyRecording, copy, (kind, payload) => kind == RecordKind.Bindings ? [1, 200, 5] : payload);
        using var damaged = _rig.Start(new UnsteadyOutput(2), replay: copy);
        _rig.Replay(damaged, new UnsteadyOutput(2));
        Assert.Contains("damaged", ReplayRig.Message(damaged));
    }
}
