using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>Whole program runs with nothing but a gamepad (E4), recorded and replayed without one.</summary>
public sealed class GamepadGameTests : IDisposable
{
    private readonly ReplayRig _rig = new(withData: true);

    public void Dispose() => _rig.Dispose();

    /// <summary>
    /// Presses the buttons a player would on the screen shown, one after the other with a pause between them; the turns are
    /// random. The readings go through <see cref="GamepadInput"/> like those of a device.
    /// </summary>
    private sealed class PadPlayer(int seed, bool loads)
    {
        private readonly Random _random = new(seed);
        private readonly GamepadInput _input = new();
        private readonly Queue<PadButtons> _script = new();
        private readonly HashSet<Type> _scripted = [];
        private PadButtons _down;
        private int _left;

        public PadInput? Read()
        {
            // The D-pad of one gamepad, the stick and triggers of another.
            const PadButtons analog = PadButtons.LeftTrigger | PadButtons.RightTrigger;
            var up = (_down & PadButtons.Up) != 0 && _random.Next(2) == 0;
            return _input.Read(
            [
                new PadReading(_down & ~analog & ~(up ? PadButtons.Up : 0)), null,
                new PadReading(PadButtons.None, Y: up ? 1 : 0, LeftTrigger: (_down & PadButtons.LeftTrigger) != 0 ? 1 : 0,
                    RightTrigger: (_down & PadButtons.RightTrigger) != 0 ? 1 : 0),
            ], active: true);
        }

        /// <summary>Sets what is down in the next update.</summary>
        public void Next(GameFlow flow)
        {
            if (--_left > 0)
                return;
            if (_down != PadButtons.None)
            {
                (_down, _left) = (PadButtons.None, 2);
                return;
            }

            _left = 2;
            var screen = flow.BossKey.Inner;
            if (screen is PlayfieldRoundScreen && flow.KeyHelp.Help is null && flow.KeyHelp.Status is null)
            {
                // B fires in this test.
                PadButtons[] turn = [PadButtons.Up, PadButtons.Down, PadButtons.Left, PadButtons.Right, PadButtons.LeftTrigger,
                    PadButtons.RightTrigger, PadButtons.LeftShoulder, PadButtons.RightShoulder, PadButtons.X, PadButtons.Y, PadButtons.A,
                    PadButtons.B, PadButtons.B, PadButtons.B];
                _down = _random.Next(150) switch
                {
                    0 => PadButtons.Back,
                    1 => PadButtons.Start,
                    _ => turn[_random.Next(turn.Length)],
                };
                _left = _random.Next(2, 20);
                return;
            }

            if (_script.Count == 0 && _scripted.Add(screen.GetType()))
            {
                foreach (var button in Script(screen))
                    _script.Enqueue(button);
            }

            _down = _script.Count > 0 ? _script.Dequeue() : screen is ShopScreen ? PadButtons.B : PadButtons.A;
        }

        private PadButtons[] Script(IScreen screen) => screen switch
        {
            // Three players, two games.
            MenuScreen when !loads => [PadButtons.Down, PadButtons.Down, PadButtons.Right, PadButtons.Down,
                .. Enumerable.Repeat(PadButtons.Left, 9), PadButtons.Right, PadButtons.Down, PadButtons.A],
            MenuScreen => [PadButtons.LeftShoulder],
            // GAMEPAD with the name "Player B", GAMEPAD, Lobber.
            PlayerSelectScreen => [PadButtons.LeftShoulder, PadButtons.A, PadButtons.X, PadButtons.Up, PadButtons.Up, PadButtons.A,
                PadButtons.Right, PadButtons.LeftShoulder, PadButtons.Right, PadButtons.RightShoulder, PadButtons.RightShoulder,
                PadButtons.Down, PadButtons.Down, PadButtons.A, PadButtons.Start],
            // The statistics of the first line; behind them one more game and the dialog "SAVE GAME".
            ScoreScreen when !loads => [PadButtons.Down],
            SaveDialog => [PadButtons.X, PadButtons.X, PadButtons.Up, PadButtons.A, PadButtons.A],
            ShopScreen => [PadButtons.Down, PadButtons.X, PadButtons.X, PadButtons.Y, PadButtons.A, PadButtons.B],
            StatisticScreen when !loads => [PadButtons.A, PadButtons.RightShoulder, PadButtons.Up, PadButtons.Up, PadButtons.A,
                PadButtons.LeftShoulder],
            _ => [],
        };
    }

    private static readonly RemakeSettings On = RemakeSettings.Default with
    {
        Gamepad = true, PadButtons = PadBindings.Original.With(PadAction.Fire, PadButtons.B),
    };

    private List<UpdateTrace> Play(PadPlayer player, int updates, Func<ProgramRun, bool> until, List<string> visited)
    {
        var output = new UnsteadyOutput(1);
        var trace = new List<UpdateTrace>();
        using var run = _rig.Start(output, gamepad: player.Read);
        for (var i = 0; i < updates && run.IsRunning && !until(run); i++)
        {
            player.Next(run.Flow!);
            run.Update(ReplayRig.Frame, ScreenInput.None);
            run.Picture();
            trace.Add(_rig.Trace(run, output));
            var flow = run.Flow!;
            var name = flow.KeyHelp.Help is { } help ? "Help " + help.Control : flow.KeyHelp.Status is not null ? "Status"
                : flow.BossKey.Inner.GetType().Name;
            if (visited.Count == 0 || visited[^1] != name)
                visited.Add(name);
        }

        run.WindowClosed();
        Assert.Equal("", _rig.Errors.ToString());
        return trace;
    }

    private void Replay(string recording, List<UpdateTrace> trace)
    {
        var output = new UnsteadyOutput(2);
        using var replay = _rig.Start(output, replay: recording, gamepad: () => throw new InvalidOperationException("No gamepad here."));
        Assert.Equal(trace.Where(t => t.Running), _rig.Replay(replay, output));
        Assert.Contains("The replay is over", ReplayRig.Message(replay));
    }

    /// <summary>
    /// From the title to the shop and the second game with the gamepad alone, saved; then loaded and played to the end. The
    /// replays have neither a gamepad nor the settings.
    /// </summary>
    [GameDataFact]
    public void A_battle_is_played_from_the_title_to_the_end_with_the_gamepad_alone()
    {
        _rig.PutSettings(On);
        var visited = new List<string>();
        var first = Play(new PadPlayer(6, loads: false), 200_000, run => visited.Contains(nameof(SaveDialog))
            && visited.Contains(nameof(ShopScreen)) && run.Flow!.BossKey.Inner is PlayfieldRoundScreen, visited);
        foreach (var name in new[] { nameof(PlayerSelectScreen), nameof(StatisticScreen), nameof(StatisticAddDialog), nameof(SaveDialog),
            nameof(ShopScreen), "Help Gamepad", "Status" })
            Assert.Contains(name, visited);

        var file = Assert.Single(Directory.GetFiles(_rig.Game, "*.TWS"));
        Assert.Equal("GAMEA.TWS", Path.GetFileName(file));
        var game = SavedGame.Read(File.ReadAllBytes(file));
        Assert.Equal([3, 4, 4], game.Players.Select(p => (int)p.Control).Order());
        Assert.Equal(["Lobber", "Player 2", "Player B"], game.Players.Select(p => p.Record.Name).Order(StringComparer.Ordinal));
        var recording = _rig.OnlyRecording;

        visited.Clear();
        var second = Play(new PadPlayer(5, loads: true), 400_000, _ => false, visited);
        Assert.False(second[^1].Running);
        Assert.Contains(nameof(LoadDialog), visited);
        Assert.Contains(nameof(PlayfieldRoundScreen), visited);

        File.Delete(_rig.SettingsFile);
        Replay(recording, first);
        Replay(Assert.Single(Directory.GetFiles(_rig.Recordings), f => f != recording), second);
    }

    /// <summary>Switched off the gamepad is not asked for, and the game is the same as without one.</summary>
    [GameDataFact]
    public void Switched_off_nothing_asks_for_a_gamepad()
    {
        List<UpdateTrace> Run(Func<PadInput?>? gamepad)
        {
            var player = new RandomPlayer(7) { Computers = [2] };
            var output = new UnsteadyOutput(1);
            using var run = _rig.Start(output, player.Held, record: false, gamepad: gamepad);
            return _rig.Play(run, player, output, 6_000);
        }

        Assert.Equal(Run(null), Run(() => throw new InvalidOperationException("Asked.")));
    }

    // ---------------------------------------------------------------- settings

    private PadButtons _down;

    private ProgramRun StartMenu(HashSet<Keys>? keyboard = null)
    {
        var run = _rig.Start(new UnsteadyOutput(1), keyboard: () => keyboard ?? [], gamepad: () => new PadInput(_down));
        for (var i = 0; i < 1000 && run.Flow!.BossKey.Inner is not MenuScreen; i++)
            run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true));
        return run;
    }

    private void Press(ProgramRun run, params PadButtons[] buttons)
    {
        foreach (var button in buttons)
        {
            _down = button;
            run.Update(ReplayRig.Frame, ScreenInput.None);
            _down = PadButtons.None;
            run.Update(ReplayRig.Frame, ScreenInput.None);
        }
    }

    [GameDataFact]
    public void The_buttons_are_set_with_the_gamepad_and_stored()
    {
        _rig.PutSettings(RemakeSettings.Default with { Gamepad = true });
        using var run = StartMenu();
        Press(run, PadButtons.RightShoulder);
        var screen = Assert.IsType<SettingsScreen>(run.Shown.Current);
        Press(run, [.. Enumerable.Repeat(PadButtons.Down, 5), PadButtons.A]);
        Assert.Equal("Gamepad in a Turn", screen.Title);

        // The first row, Turret Left. A opened the choice and is not the new button; B is one here, not Esc.
        _down = PadButtons.A;
        run.Update(ReplayRig.Frame, ScreenInput.None);
        run.Update(ReplayRig.Frame, ScreenInput.None);
        Assert.Contains("Press the button", screen.BottomLine);
        Press(run, PadButtons.None, PadButtons.B);
        Assert.Equal(("Gamepad in a Turn", "B", "Exchanged: Guidance V"), (screen.Title, screen.Rows[0].Value, screen.BottomLine));

        // Closed with B held: the main menu gets it only after it was up.
        Press(run, PadButtons.B);
        _down = PadButtons.B;
        run.Update(ReplayRig.Frame, ScreenInput.None);
        Assert.IsNotType<SettingsScreen>(run.Shown.Current);
        var stored = RemakeSettings.Parse(File.ReadAllText(_rig.SettingsFile));
        Assert.Equal([(PadAction.TurretLeft, PadButtons.B), (PadAction.GuidanceV, PadButtons.Left)], stored.PadButtons.Changed);
    }

    /// <summary>"Done" is chosen with A; the menu must not take the same press for its own selection.</summary>
    [GameDataFact]
    public void The_button_that_closes_the_settings_does_nothing_in_the_menu()
    {
        _rig.PutSettings(RemakeSettings.Default with { Gamepad = true });
        using var run = StartMenu();
        Press(run, [PadButtons.RightShoulder, .. Enumerable.Repeat(PadButtons.Down, 12)]);
        _down = PadButtons.A;
        for (var i = 0; i < 40; i++)
            run.Update(ReplayRig.Frame, ScreenInput.None);
        Assert.Null(run.Shown.Current as SettingsScreen);
        Assert.IsType<MenuScreen>(run.Flow!.BossKey.Inner);
        Press(run, PadButtons.None, PadButtons.A);
        Assert.IsType<SoundOptionsScreen>(run.Flow.BossKey.Inner);
    }

    [GameDataFact]
    public void Switched_on_in_the_settings_the_gamepad_works_at_once()
    {
        HashSet<Keys> keyboard = [];
        using var run = StartMenu(keyboard);
        Press(run, PadButtons.RightShoulder);
        Assert.IsNotType<SettingsScreen>(run.Shown.Current);
        run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Char('s')] });
        run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true) { Keys = [.. Enumerable.Repeat(BiosKey.Down, 4), BiosKey.Enter] });
        Press(run, PadButtons.Down, PadButtons.A);
        var screen = Assert.IsType<SettingsScreen>(run.Shown.Current);
        Assert.Equal("Gamepad in a Turn", screen.Title);

        // Esc of the keyboard gives the choice up.
        Press(run, PadButtons.A);
        keyboard.Add(Keys.Escape);
        run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Escape] });
        Assert.Equal(("Gamepad in a Turn", "Left"), (screen.Title, screen.Rows[0].Value));
        Assert.DoesNotContain("Press the button", screen.BottomLine);
        // B gives up the choice of a key.
        Press(run, PadButtons.B, PadButtons.Up, PadButtons.Up, PadButtons.A, PadButtons.A);
        Assert.Contains("Press the new key", screen.BottomLine);
        Press(run, PadButtons.B);
        Assert.Equal("Keys in a Turn", screen.Title);
        Assert.DoesNotContain("Press the new key", screen.BottomLine);
    }
}
