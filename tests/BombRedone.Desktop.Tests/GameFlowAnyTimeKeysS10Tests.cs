using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// The any-time keys in the desktop sequence beyond <see cref="GameFlowAnyTimeKeysTests"/> (spur abgleich-s10, review P3-1,
/// P3-2 and P3-4 of the re-check of the final check round 6; docs/analyse/bildvergleich-s10.md §5): Ctrl+S on again and into
/// the next round, the bounds of F3 and F4, the turn settings the round gets from BattleOptions. Saved games and the
/// configuration of the reference repository are copied into temporary folders only (AGENTS.md 2.1).
/// </summary>
public sealed class GameFlowAnyTimeKeysS10Tests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-anytime-s10-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>The host around the key overview, as the window has it (the any-time keys go through KeyHelpKeyScreen).</summary>
    private ScreenHost _host = null!;

    private void Wait() => _host.Update(FlowRun.Frame, ScreenInput.None);

    private void Press(params ushort[] keys) => _host.Update(FlowRun.Frame, new ScreenInput(KeyPressed: true) { Keys = keys });

    /// <summary>Loads <paramref name="save"/>, continues and returns its round after the set-up has played back.</summary>
    private (FlowRun Run, PlayfieldRoundScreen Round) StartRound(string save, Func<GameData>? gameData = null)
    {
        File.Copy(SavedGames.Path(save), Path.Combine(_folder, "GAME.TWS"));
        var run = new FlowRun(_folder, withData: true, gameData);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        var round = run.UntilRound();
        _host = new ScreenHost(run.Flow.KeyHelp);
        while (round.PlayingBack)
            Wait();
        Wait();
        return (run, round);
    }

    private void CtrlPlus(FlowRun run, int scan)
    {
        run.Held[Scancode.Ctrl] = run.Held[scan] = true;
        Wait();
        run.Held[Scancode.Ctrl] = run.Held[scan] = false;
        Wait();
    }

    /// <summary>Space on the turn; returns the tones of the shot.</summary>
    private List<SoundCommand> Fire(FlowRun run, PlayfieldRoundScreen round)
    {
        var before = run.Sound.Commands.Count;
        run.Held[Scancode.Space] = true;
        Wait();
        Array.Clear(run.Held);
        for (var i = 0; i < 2000 && !round.PlayingBack; i++)
            Wait();
        Assert.True(round.PlayingBack);
        return [.. run.Sound.Commands.Skip(before)];
    }

    /// <summary>
    /// P3-1: [ORIGINAL] UC02:03DF–03F7 – the second Ctrl+S sets "Effect" DS:E8B3 to 1 again (DOSBox session 10: shot 2
    /// after the second Ctrl+S has its tones, s10_15); the shot after it plays tones.
    /// </summary>
    [GameDataFact]
    public void Ctrl_S_twice_turns_the_sound_on_again()
    {
        var (run, round) = StartRound("s5-1-grundfall.TWS");
        Assert.True(round.SoundEffects);

        CtrlPlus(run, KeyHelpKeyScreen.ScanS);
        Assert.False(round.SoundEffects);
        CtrlPlus(run, KeyHelpKeyScreen.ScanS);
        Assert.True(round.SoundEffects);

        Assert.Contains(Fire(run, round), c => c.Kind == SoundCommandKind.Sound);
    }

    /// <summary>Ctrl+M and Y on the turn, then Space, until the round is over (Mass Kill takes effect after the shot).</summary>
    private void EndByMassKill(FlowRun run, PlayfieldRoundScreen round)
    {
        for (var i = 0; i < 2000 && !round.Round.Over; i++)
        {
            if (round.PlayingBack)
            {
                Wait();
                continue;
            }

            run.Held[Scancode.Ctrl] = run.Held[Scancode.M] = true;
            Wait();
            Array.Clear(run.Held);
            run.Held[Scancode.Y] = true;
            Wait();
            Array.Clear(run.Held);
            run.Held[Scancode.Space] = true;
            Wait();
            Array.Clear(run.Held);
        }

        Assert.True(round.Round.Over);
    }

    /// <summary>
    /// P3-1: Ctrl+S changes the variable DS:E8B3 itself, so the next round of the battle starts with it (the original never
    /// reads the options again between the games, O3[0]); turned off in game 2 of s9, game 3 starts without sound.
    /// </summary>
    [GameDataFact]
    public void Ctrl_S_holds_for_the_next_round()
    {
        var (run, round) = StartRound("s9-1-nach-spiel-1.TWS");
        Assert.True(round.SoundEffects);
        CtrlPlus(run, KeyHelpKeyScreen.ScanS);
        Assert.False(round.SoundEffects);

        EndByMassKill(run, round);
        for (var i = 0; i < 5000 && run.Inner is not ScoreScreen; i++)
            Wait();
        Assert.IsType<ScoreScreen>(run.Inner);
        Press(BiosKey.Char('x'));
        var next = run.UntilRound();
        Assert.NotSame(round, next);
        Assert.False(next.SoundEffects);
        while (next.PlayingBack)
            Wait();
        Assert.DoesNotContain(Fire(run, next), c => c.Kind == SoundCommandKind.Sound);
    }

    /// <summary>
    /// P3-2: [ORIGINAL] UC02:0394–03A2 raises DS:E8C2 only below 100 (unsigned), UC02:03AF–03BD lowers it only above 0;
    /// DOSBox session 10 shows F4 stopping at 0 (s10_11: one step per tick after 3 × F3 and 6 × F4 from 0, not 255 ticks).
    /// </summary>
    [GameDataFact]
    public void F3_stops_at_100_and_F4_at_0()
    {
        var (run, round) = StartRound("s5-1-grundfall.TWS");
        var rotation = round.Playfield.Rotation!;

        for (var i = 0; i < 105; i++)
            Press(KeyHelpKeyScreen.F3);
        Assert.Equal(100, rotation.Speed);
        Press(KeyHelpKeyScreen.F4);
        Assert.Equal(99, rotation.Speed);
        for (var i = 0; i < 105; i++)
            Press(KeyHelpKeyScreen.F4);
        Assert.Equal(0, rotation.Speed);
        Press(KeyHelpKeyScreen.F3);
        Assert.Equal(1, rotation.Speed);
    }

    /// <summary>
    /// Links every file of <paramref name="source"/> into <paramref name="target"/> except BOMB.CFG (any case): the tests write
    /// their own configuration there, which must not reach through the link into the original folder (AGENTS.md 2.1).
    /// </summary>
    internal static void LinkGameData(string source, string target)
    {
        foreach (var file in Directory.GetFiles(source).Where(f =>
                     !string.Equals(Path.GetFileName(f), "BOMB.CFG", StringComparison.OrdinalIgnoreCase)))
            File.CreateSymbolicLink(Path.Combine(target, Path.GetFileName(file)), file);
    }

    /// <summary>
    /// Issue 384 (review P3-1): writing BOMB.CFG into the linked folder must never reach through to the original folder, whatever
    /// the case of the name there.
    /// </summary>
    [Theory]
    [InlineData("BOMB.CFG")]
    [InlineData("bomb.cfg")]
    [InlineData("Bomb.Cfg")]
    public void Writing_BOMB_CFG_into_the_linked_folder_leaves_the_source_unchanged(string sourceName)
    {
        var source = Directory.CreateDirectory(Path.Combine(_folder, "source")).FullName;
        var data = Directory.CreateDirectory(Path.Combine(_folder, "linked")).FullName;
        File.WriteAllBytes(Path.Combine(source, "BOMB.EXE"), [1, 2, 3]);
        byte[] original = [5, 6, 7, 8];
        File.WriteAllBytes(Path.Combine(source, sourceName), original);
        var before = System.Security.Cryptography.SHA256.HashData(original);

        LinkGameData(source, data);
        File.WriteAllBytes(Path.Combine(data, "BOMB.CFG"), [9, 9, 9]);

        Assert.Equal(before, System.Security.Cryptography.SHA256.HashData(File.ReadAllBytes(Path.Combine(source, sourceName))));
        Assert.True(File.Exists(Path.Combine(data, "BOMB.EXE")));
    }

    /// <summary>
    /// P3-4: the turn of a round gets its delay TS (BOMB.CFG offset 31) through BattleOptions.Turn: with TS 23 in BOMB.CFG
    /// the input routine waits Crt.Delay(23) after every poll (O7:0EF7), not the default 8.
    /// </summary>
    [GameDataFact]
    public void The_turn_waits_the_TS_of_BOMB_CFG_after_every_poll()
    {
        var data = Directory.CreateDirectory(Path.Combine(_folder, "gamedata")).FullName;
        LinkGameData(TestGameData.Load().RootDirectory, data);
        var cfg = File.ReadAllBytes(SavedGames.Path("standard.CFG"));
        Assert.Equal(8, GameConfig.Read(cfg).TurretSpeed);
        cfg[31] = 23;
        File.WriteAllBytes(Path.Combine(data, "BOMB.CFG"), cfg);

        var (run, round) = StartRound("s5-1-grundfall.TWS", () => new GameData(data));
        Assert.False(round.PlayingBack);
        var before = run.Sound.Commands.Count;
        for (var i = 0; i < 5; i++)
            Wait();
        var delays = run.Sound.Commands.Skip(before).Where(c => c.Kind == SoundCommandKind.Delay).Select(c => c.Value).ToList();
        Assert.NotEmpty(delays);
        Assert.All(delays, d => Assert.Equal(23, d));
    }
}
