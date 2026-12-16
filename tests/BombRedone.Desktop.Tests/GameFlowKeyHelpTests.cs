using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// F1 in the desktop sequence (docs/analyse/tastenhilfe.md §1): the rounds switch the any-time keys on and off, the boss key
/// switches them on; the overview lists the control of the player on turn and freezes the round.
/// </summary>
public sealed class GameFlowKeyHelpTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-keyhelp-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static void Press(ScreenHost host, params ushort[] keys) =>
        host.Update(FlowRun.Frame, new ScreenInput(KeyPressed: true) { Keys = keys });

    private static void Click(ScreenHost host)
    {
        host.Update(FlowRun.Frame, new ScreenInput(Mouse: MouseButtons.Left));
        host.Update(FlowRun.Frame, ScreenInput.None);
    }

    [Fact]
    public void Outside_a_round_F1_works_only_after_the_boss_key()
    {
        var run = new FlowRun(_folder, withData: false);
        run.Until<PlaceholderScreen>();
        var host = new ScreenHost(run.Flow.KeyHelp);

        Press(host, KeyHelpKeyScreen.F1);
        Assert.Null(run.Flow.KeyHelp.Help);

        // [ORIGINAL] UC02:0367: the return from the boss screen runs U431:0006 (DS:4766 = 1).
        Press(host, BossKeyScreen.F10);
        Press(host, BiosKey.Space);
        Press(host, KeyHelpKeyScreen.F1);
        Assert.NotNull(run.Flow.KeyHelp.Help);
        Assert.Equal(PlayerControl.None, run.Flow.KeyHelp.Help!.Control);
        Click(host);
        Assert.Null(run.Flow.KeyHelp.Help);
        Assert.True(host.IsRunning);
    }

    [GameDataFact]
    public void In_a_round_F1_shows_the_control_of_the_player_on_turn_and_the_round_waits()
    {
        File.Copy(SavedGames.Path("s5-1-grundfall.TWS"), Path.Combine(_folder, "GAME.TWS"));
        var run = new FlowRun(_folder, withData: true);
        Assert.False(run.Flow.KeyHelp.Enabled);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        var round = run.UntilRound();
        Assert.True(run.Flow.KeyHelp.Enabled);
        var host = new ScreenHost(run.Flow.KeyHelp);
        while (round.PlayingBack)
            host.Update(FlowRun.Frame, ScreenInput.None);
        host.Update(FlowRun.Frame, ScreenInput.None);
        var toMove = round.Round.ToMove;
        var sound = run.Sound.Commands.Count;

        // C4 (final check round 6): [ORIGINAL] the boss screen UC02:00BC calls Crt.NoSound (UC02:013D) when it opens.
        Press(host, BossKeyScreen.F10);
        Assert.NotNull(run.Flow.BossKey.Boss);
        Assert.Equal(sound + 1, run.Sound.Commands.Count);
        Assert.Equal(Core.Sound.SoundCommand.NoSound, run.Sound.Commands[^1]);
        Press(host, BiosKey.Space);
        sound = run.Sound.Commands.Count;

        Press(host, KeyHelpKeyScreen.F1);
        var help = run.Flow.KeyHelp.Help;
        Assert.NotNull(help);
        Assert.Same(round, run.Flow.KeyHelp.BossKey.Inner);
        Assert.NotEqual(PlayerControl.None, help!.Control);
        Assert.Equal(Core.Sound.SoundCommand.NoSound, run.Sound.Commands[^1]);
        Assert.Equal(sound + 1, run.Sound.Commands.Count);
        for (var i = 0; i < 20; i++)
            host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.Same(help, run.Flow.KeyHelp.Help);
        Assert.Equal(toMove, round.Round.ToMove);
        Click(host);
        Assert.Null(run.Flow.KeyHelp.Help);
        Assert.Same(round, run.Inner);
    }

    /// <summary>Loads s5-1-grundfall, starts its round and returns it with a host around the any-time keys.</summary>
    private (FlowRun Run, ScreenHost Host, PlayfieldRoundScreen Round) StartRound()
    {
        File.Copy(SavedGames.Path("s5-1-grundfall.TWS"), Path.Combine(_folder, "GAME.TWS"));
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        var round = run.UntilRound();
        return (run, new ScreenHost(run.Flow.KeyHelp), round);
    }

    private static void PlayBack(ScreenHost host, PlayfieldRoundScreen round)
    {
        while (round.PlayingBack)
            host.Update(FlowRun.Frame, ScreenInput.None);
        host.Update(FlowRun.Frame, ScreenInput.None);
    }

    /// <summary>Space held for one update and let go: the player on turn (keyboard) fires; returns when the shot plays back.</summary>
    private static void Fire(FlowRun run, ScreenHost host, PlayfieldRoundScreen round)
    {
        run.Held[Scancode.Space] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Array.Clear(run.Held);
        for (var i = 0; i < 2000 && !round.PlayingBack; i++)
            host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.True(round.PlayingBack);
    }

    /// <summary>Ctrl+M held for one update and let go: the Mass Kill query is open (PlayfieldRoundScreen).</summary>
    private static void OpenMassKill(FlowRun run, ScreenHost host)
    {
        run.Held[Scancode.Ctrl] = run.Held[Scancode.M] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Array.Clear(run.Held);
        host.Update(FlowRun.Frame, ScreenInput.None);
    }

    /// <summary>
    /// Review T-1: [ORIGINAL] UC02:0349 sets DS:4766 = 0 before it runs the Mass Kill query (U431:0000 before U431:0A6F, probe
    /// tastenhilfe.py hook), so F1 and Ctrl+Q do nothing while the query is open; it sets DS:4766 = 1 when the query closes.
    /// </summary>
    [GameDataTheory]
    [InlineData(true)]
    [InlineData(false)]
    public void Any_time_keys_are_off_while_the_mass_kill_query_is_open(bool f1)
    {
        var (run, host, round) = StartRound();
        PlayBack(host, round);
        OpenMassKill(run, host);

        if (f1)
        {
            Press(host, KeyHelpKeyScreen.F1);
        }
        else
        {
            run.Held[Scancode.Ctrl] = run.Held[KeyHelpKeyScreen.ScanQ] = true;
            host.Update(FlowRun.Frame, new ScreenInput(true));
        }

        Assert.Null(run.Flow.KeyHelp.Help);
        Assert.Null(run.Flow.KeyHelp.Quit);
        Assert.True(host.IsRunning);

        // Y still answers the Mass Kill query and closes it; then the any-time keys are on again.
        Array.Clear(run.Held);
        run.Held[Scancode.Y] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Array.Clear(run.Held);
        host.Update(FlowRun.Frame, ScreenInput.None);
        Press(host, KeyHelpKeyScreen.F1);
        Assert.NotNull(run.Flow.KeyHelp.Help);
    }

    /// <summary>After N closes the Mass Kill query the any-time keys work again (UC02:0349 sets DS:4766 = 1).</summary>
    [GameDataFact]
    public void F1_works_again_after_the_mass_kill_query_closes()
    {
        var (run, host, round) = StartRound();
        PlayBack(host, round);
        OpenMassKill(run, host);
        run.Held[Scancode.N] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Array.Clear(run.Held);
        host.Update(FlowRun.Frame, ScreenInput.None);

        Press(host, KeyHelpKeyScreen.F1);
        Assert.NotNull(run.Flow.KeyHelp.Help);
    }

    /// <summary>
    /// Review T-2 (M7): [ORIGINAL] O4:4E6B clears DS:4766 at the round end, so F1 does nothing on the status screen after it.
    /// </summary>
    [GameDataFact]
    public void After_the_round_end_F1_does_nothing_on_the_status_screen()
    {
        var (run, host, round) = StartRound();
        PlayBack(host, round);
        OpenMassKill(run, host);
        run.Held[Scancode.Y] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Array.Clear(run.Held);
        host.Update(FlowRun.Frame, ScreenInput.None);
        Fire(run, host, round);     // Mass Kill takes effect after the next shot (RoundPlay.MassKill)
        for (var i = 0; i < 2000 && run.Inner is not ScoreScreen; i++)
            host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.IsType<ScoreScreen>(run.Inner);

        Assert.False(run.Flow.KeyHelp.Enabled);
        Press(host, KeyHelpKeyScreen.F1);
        Assert.Null(run.Flow.KeyHelp.Help);
    }

    /// <summary>
    /// Review T-2 (M14): while the shot or deaths are played back DS:47EE is still the shooter, so the overview keeps the
    /// control it had; before any turn of the program run that is "None" (DS:47EE = 0, DS:E5A6 = 0 after the start), not the
    /// control of the player Core has already moved on to.
    /// </summary>
    [GameDataFact]
    public void During_the_play_back_F1_keeps_the_control_of_the_shooter()
    {
        // The any-time keys get their first update during the play back of the first shot (DS:47EE never set before).
        var (run, _, round) = StartRound();
        var flow = run.Flow.KeyHelp;
        var host = new ScreenHost(flow.BossKey);
        PlayBack(host, round);
        Fire(run, host, round);
        host = new ScreenHost(flow);

        Press(host, KeyHelpKeyScreen.F1);
        Assert.NotNull(flow.Help);
        Assert.True(round.PlayingBack);
        Assert.Equal(PlayerControl.None, flow.Help!.Control);
    }

    [Fact]
    public void Ctrl_Q_and_Y_end_the_program_with_Game_Aborted_and_exit_code_1()
    {
        // Without original files: the boss key switches the any-time keys on (UC02:0367), so Ctrl+Q works on the placeholder.
        var held = new bool[Scancode.Count];
        var errors = new StringWriter();
        var sound = new SoundRecorder();
        var flow = new GameFlow(() => throw new DirectoryNotFoundException("No original files."), () => FlowRun.Clock,
            () => sound, () => held, _ => _folder, 'C', errors);
        var host = new ScreenHost(flow.KeyHelp);
        host.Update(FlowRun.Frame, ScreenInput.None);
        Press(host, BossKeyScreen.F10);
        Press(host, BiosKey.Space);

        held[Scancode.Ctrl] = held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(FlowRun.Frame, new ScreenInput(true));
        Assert.NotNull(flow.KeyHelp.Quit);
        Array.Clear(held);
        held[Scancode.N] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.Null(flow.KeyHelp.Quit);
        Assert.True(host.IsRunning);
        Array.Clear(held);
        host.Update(FlowRun.Frame, ScreenInput.None);

        held[Scancode.RightCtrl] = held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(FlowRun.Frame, new ScreenInput(true));
        held[Scancode.Y] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);

        Assert.False(host.IsRunning);
        Assert.Equal(1, flow.ExitCode);
        Assert.Equal(["  Game Aborted......"], flow.Results.Select(r => r.Text));
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }
}
