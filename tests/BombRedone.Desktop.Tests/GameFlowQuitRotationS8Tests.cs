using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Finding of DOSBox session 8, block C (issue #357, video s8_104): in a round the palette rotation goes on while the quit
/// query of Ctrl+Q is open; the round itself stands still. [ORIGINAL] U431:0C98 does not call UC79:001E.
/// </summary>
public sealed class GameFlowQuitRotationS8Tests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-quit-rotation-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private static uint[] Palette(ScreenHost host)
    {
        var surface = new Surface();
        host.Draw(surface);
        return surface.Palette.ToArray();
    }

    [GameDataFact]
    public void In_a_round_the_rotation_goes_on_while_the_quit_query_is_open()
    {
        File.Copy(SavedGames.Path("s5-1-grundfall.TWS"), Path.Combine(_folder, "GAME.TWS"));
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        var round = run.UntilRound();
        var host = new ScreenHost(run.Flow.KeyHelp);
        while (round.PlayingBack)
            host.Update(FlowRun.Frame, ScreenInput.None);
        host.Update(FlowRun.Frame, ScreenInput.None);
        var toMove = round.Round.ToMove;

        run.Held[Scancode.Ctrl] = run.Held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(FlowRun.Frame, new ScreenInput(true));
        Array.Clear(run.Held);
        Assert.NotNull(run.Flow.KeyHelp.Quit);
        var before = Palette(host);
        for (var i = 0; i < 100; i++)
            host.Update(FlowRun.Frame, ScreenInput.None);

        Assert.NotNull(run.Flow.KeyHelp.Quit);
        Assert.Equal(toMove, round.Round.ToMove);
        Assert.NotEqual(before, Palette(host));
        var surface = new Surface();
        host.Draw(surface);
        Assert.Equal(run.Flow.KeyHelp.Quit!.Screen.Pixels, surface.Pixels);
    }
}
