using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Save;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// The any-time keys F3, F4, Ctrl+S, Ctrl+P and Ctrl+R in a round of the desktop sequence (docs/analyse/tastenhilfe.md §2;
/// review P1-1 of the final check round 6): the hook UC02:0349 changes the palette speed, the sound, shows the status
/// window and draws new background colours.
/// </summary>
public sealed class GameFlowAnyTimeKeysTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-anytime-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>Loads s5-1-grundfall, starts its round, plays back the set-up and returns it with a host around the keys.</summary>
    private (FlowRun Run, ScreenHost Host, PlayfieldRoundScreen Round) StartRound()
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
        return (run, host, round);
    }

    private static void Press(ScreenHost host, params ushort[] keys) =>
        host.Update(FlowRun.Frame, new ScreenInput(KeyPressed: true) { Keys = keys });

    private static void CtrlPlus(FlowRun run, ScreenHost host, int scan)
    {
        run.Held[Scancode.Ctrl] = run.Held[scan] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        run.Held[Scancode.Ctrl] = run.Held[scan] = false;
        host.Update(FlowRun.Frame, ScreenInput.None);
    }

    /// <summary>[ORIGINAL] UC02:038D–03C0: F3 raises DS:E8C2 by one, F4 lowers it; DS:E8DD (the rotation's ticks) follows.</summary>
    [GameDataFact]
    public void F3_and_F4_change_the_ticks_of_the_running_rotation()
    {
        var (_, host, round) = StartRound();
        var rotation = round.Playfield.Rotation!;
        var speed = rotation.Speed;

        Press(host, KeyHelpKeyScreen.F3);
        Press(host, KeyHelpKeyScreen.F3);
        Assert.Equal(speed + 2, rotation.Speed);
        Press(host, KeyHelpKeyScreen.F4);
        Assert.Equal(speed + 1, rotation.Speed);
    }

    /// <summary>
    /// [ORIGINAL] UC02:03DF–03F7: Ctrl+S turns "Effect" DS:E8B3 off with NoSound and on again; the round and the saved game
    /// (boss key) take the variable as it is.
    /// </summary>
    [GameDataFact]
    public void Ctrl_S_toggles_the_sound_for_the_round_and_the_saved_game()
    {
        var (run, host, round) = StartRound();
        var before = round.SoundEffects;
        var sound = run.Sound.Commands.Count;

        CtrlPlus(run, host, KeyHelpKeyScreen.ScanS);
        Assert.Equal(!before, round.SoundEffects);
        // The hook runs before the round goes on in the same update: NoSound is the first command after the key.
        if (before)
            Assert.Equal(SoundCommand.NoSound, run.Sound.Commands[sound]);

        // With the sound off the shot and the turns play no tone any more (Core reads DS:E8B3 anew, RoundPlay.Sound).
        var off = run.Sound.Commands.Count;
        run.Held[Scancode.Space] = true;
        host.Update(FlowRun.Frame, ScreenInput.None);
        Array.Clear(run.Held);
        for (var i = 0; i < 2000 && !round.PlayingBack; i++)
            host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.True(round.PlayingBack);
        Assert.Equal(!before,
            run.Sound.Commands.Skip(off).Any(c => c.Kind == SoundCommandKind.Sound));

        run.BossKeyAndEsc();
        var saved = SaveImage.Load(Formats.SavedGame.Read(File.ReadAllBytes(Path.Combine(_folder, "BOSS.TWS"))),
            new TurboPascalRandom(1));
        Assert.Equal(!before, saved.Globals.SoundEffects);
    }

    /// <summary>[ORIGINAL] UC02:041F–042B: Ctrl+P shows the status window U431:0F1B with game DS:47E2 of DS:E8A6.</summary>
    [GameDataFact]
    public void Ctrl_P_shows_the_status_window_and_the_round_waits()
    {
        var (run, host, round) = StartRound();
        var toMove = round.Round.ToMove;

        CtrlPlus(run, host, KeyHelpKeyScreen.ScanP);
        var status = run.Flow.KeyHelp.Status;
        Assert.NotNull(status);
        Assert.Same(round, run.Inner);
        for (var i = 0; i < 20; i++)
            host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.Equal(toMove, round.Round.ToMove);
        Press(host, BiosKey.Escape);
        host.Update(FlowRun.Frame, ScreenInput.None);
        Assert.Null(run.Flow.KeyHelp.Status);
    }

    /// <summary>
    /// [ORIGINAL] UC02:0432–043E → U431:000C: nine Random(64) from RandSeed, the gradients go into DAC 30..59 and into the
    /// buffer DS:DFA6 the rotation reads.
    /// </summary>
    [GameDataFact]
    public void Ctrl_R_draws_new_background_colours_with_nine_random_numbers()
    {
        var (run, host, round) = StartRound();
        var random = run.Flow.Random!;
        var expected = new TurboPascalRandom(random.Seed);
        var palette = new VgaPalette();
        Backgrounds.GradientPalette(palette, expected);

        run.Held[Scancode.Ctrl] = run.Held[KeyHelpKeyScreen.ScanR] = true;
        host.Update(TimeSpan.Zero, ScreenInput.None);

        Assert.Equal(expected.Seed, random.Seed);
        var first = 3 * Backgrounds.FirstColor;
        Assert.Equal(palette.Rgb.Slice(first, 90).ToArray(), round.Playfield.Field.Palette.Rgb.Slice(first, 90).ToArray());
        Assert.Equal(palette.Rgb.Slice(first, 90).ToArray(), round.Playfield.Dac.Slice(first, 90).ToArray());
        if (round.Playfield.Rotation!.Get().Buffer is { } buffer)
        {
            Assert.Equal(palette.Rgb.Slice(first, 90).ToArray(), buffer[..90]);
            Assert.Equal(palette.Rgb.Slice(first, 90).ToArray(), buffer[90..180]);
        }
    }
}
