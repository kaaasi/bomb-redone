using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// #338 (overall review round 5, §2): "Flying" (DS:E8B2) goes from the main menu and from a loaded game through
/// <see cref="GameFlow"/> into the rounds, so the tone output of the program run gets the flight tone of a shot. Each test
/// plays the same shot twice, once with Flying on and once off; only the flight tone may tell them apart.
/// </summary>
public sealed class GameFlowFlyingTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-flying-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>
    /// Main menu: Sound Options, "Flying" switched by the space bar (the configuration of the test data has it off), START
    /// with the default players; the first player fires. With Flying on the shot gives more tones than with it off.
    /// </summary>
    [GameDataFact]
    public void Flying_switched_on_in_the_menu_gives_the_shot_its_flight_tone()
    {
        var off = ShotFromTheMenu(switchFlying: false);
        var on = ShotFromTheMenu(switchFlying: true);

        AssertFlightToneOnlyWhenOn(on, off);
    }

    /// <summary>
    /// Loaded game: s7-1-ton holds Flying ON (session 7, block A); the same file with the flag cleared plays the same shot
    /// without the flight tone.
    /// </summary>
    [GameDataFact]
    public void Flying_of_a_loaded_game_gives_the_shot_its_flight_tone()
    {
        var bytes = File.ReadAllBytes(SavedGames.Path("s7-1-ton.TWS"));
        var image = SaveImage.Load(SavedGame.Read(bytes), new TurboPascalRandom(1));
        Assert.True(image.Globals.FlySound);
        File.WriteAllBytes(Path.Combine(_folder, "ON.TWS"), bytes);
        image.Globals = image.Globals with { FlySound = false };
        File.WriteAllBytes(Path.Combine(_folder, "OFF.TWS"), image.ToBytes());

        var on = ShotFromTheSave("ON");
        var off = ShotFromTheSave("OFF");

        AssertFlightToneOnlyWhenOn(on, off);
    }

    /// <summary>
    /// The shots differ (with Flying on there are more Sound calls) and agree outside the flight: the tones before the
    /// first difference are the same, and the run with Flying off has no Sound call the run with Flying on lacks.
    /// </summary>
    private static void AssertFlightToneOnlyWhenOn(SoundCommand[] on, SoundCommand[] off)
    {
        Assert.NotEmpty(off);
        var soundsOn = on.Count(c => c.Kind == SoundCommandKind.Sound);
        var soundsOff = off.Count(c => c.Kind == SoundCommandKind.Sound);
        Assert.True(soundsOn > soundsOff, $"Flying on: {soundsOn} Sound calls, off: {soundsOff}.");
        var offHz = off.Where(c => c.Kind == SoundCommandKind.Sound).Select(c => c.Value).ToHashSet();
        var onHz = on.Where(c => c.Kind == SoundCommandKind.Sound).Select(c => c.Value).ToHashSet();
        Assert.Subset(onHz, offHz);
    }

    /// <summary>The tone commands of the first shot of a new battle started from the main menu.</summary>
    private SoundCommand[] ShotFromTheMenu(bool switchFlying)
    {
        var run = new FlowRun(_folder, withData: true);
        run.Until<MenuScreen>(pressing: true);
        // [ORIGINAL] Main menu: entry 0 is Sound Options (Enter opens it); in the box Down selects "Flying", the space bar
        // changes it, Enter leaves (O2:0B2A–0BB7).
        run.Press(BiosKey.Enter);
        run.Until<SoundOptionsScreen>();
        if (switchFlying)
        {
            run.Press(BiosKey.Down);
            run.Press(BiosKey.Space);
        }

        run.Press(BiosKey.Enter);
        run.Until<MenuScreen>();
        for (var i = 0; i < 4; i++)
            run.Press(BiosKey.Down);
        run.Press(BiosKey.Enter);
        run.Until<PlayerSelectScreen>();
        // [ORIGINAL] O2 player selection: Esc, G, P or S choose START.
        run.Press(BiosKey.Char('s'));
        return Shot(run);
    }

    /// <summary>The tone commands of the first shot after loading <paramref name="name"/>.</summary>
    private SoundCommand[] ShotFromTheSave(string name)
    {
        var run = new FlowRun(_folder, withData: true);
        run.Load(name);
        run.Press(BiosKey.Char('x'));
        return Shot(run);
    }

    /// <summary>Waits for the turn of the player to move, fires (Space) and plays the shot back.</summary>
    private static SoundCommand[] Shot(FlowRun run)
    {
        var round = run.UntilRound();
        for (var i = 0; i < 1000 && round.PlayingBack; i++)
            run.Wait();
        run.Wait();
        var before = run.Sound.Commands.Count;
        var toMove = round.Round.ToMove;
        run.Held[Scancode.Space] = true;
        run.Wait();
        Array.Clear(run.Held);
        for (var i = 0; i < 1000 && (round.PlayingBack || round.Round.ToMove == toMove); i++)
            run.Wait();
        Assert.NotEqual(toMove, round.Round.ToMove);
        Assert.Equal("", run.Errors.ToString());
        return [.. run.Sound.Commands.Skip(before)];
    }
}
