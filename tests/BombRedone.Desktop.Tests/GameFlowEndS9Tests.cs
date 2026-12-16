using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// The end of a battle (DOSBox session 9, docs/analyse/bildvergleich-s9.md §6): after "Exit" in the final rating the
/// original ends the program and prints the end result in text mode (s9_105). [ORIGINAL] The main program calls the main
/// menu O2[2] once, then the game sequence O3[0], frees its buffers, closes the graphics, prints O3[1] and halts
/// (BOMB.EXE 0x01B7B–0x01BCC = 0000:04DB–052C); there is no way back to the main menu. Saved games of the reference
/// repository are copied into a temporary folder only, never into this repository (AGENTS.md 2.1).
/// </summary>
public sealed class GameFlowEndS9Tests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-end-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// s9-2-nach-spiel-2 (game 2 of 3) loaded, Continue, the shop left, game 3 ended by Mass Kill, "E" (Exit) in the final
    /// rating: the program ends with the end result of three games, no main menu.
    /// </summary>
    [GameDataFact]
    public void Exit_in_the_final_rating_ends_the_program_with_the_end_result()
    {
        File.Copy(SavedGames.Path("s9-2-nach-spiel-2.TWS"), Path.Combine(_folder, "GAME.TWS"));
        var run = new FlowRun(_folder, withData: true);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        var round = run.UntilRound();
        for (var i = 0; i < 2000 && !round.Round.Over; i++)
        {
            if (!round.PlayingBack)
                MassKill(run, round);
            else
                run.Wait();
        }

        var rating = run.Until<ScoreScreen>();
        Assert.Equal(3, rating.GamesTotal);
        run.Press(BiosKey.Char('e'));
        for (var i = 0; i < 10 && run.Host.IsRunning; i++)
            run.Wait();

        Assert.False(run.Host.IsRunning, $"The program goes on with {run.Inner.GetType().Name}.");
        Assert.Equal("3 Games Played", run.Flow.Results[0].Text);
        Assert.Equal("", run.Errors.ToString());
    }

    /// <summary>Ctrl+M and Y on the turn, then Space (Mass Kill takes effect after the next shot).</summary>
    private static void MassKill(FlowRun run, PlayfieldRoundScreen round)
    {
        run.Held[Core.Turn.Scancode.Ctrl] = run.Held[Core.Turn.Scancode.M] = true;
        run.Wait();
        Array.Clear(run.Held);
        run.Held[Core.Turn.Scancode.Y] = true;
        run.Wait();
        Array.Clear(run.Held);
        run.Held[Core.Turn.Scancode.Space] = true;
        run.Wait();
        Array.Clear(run.Held);
        for (var i = 0; i < 1000 && round.PlayingBack; i++)
            run.Wait();
    }
}
