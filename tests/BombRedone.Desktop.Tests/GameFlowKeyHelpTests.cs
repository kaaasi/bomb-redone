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
