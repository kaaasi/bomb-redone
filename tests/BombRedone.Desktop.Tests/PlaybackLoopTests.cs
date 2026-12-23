using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Review ton-uhr P3-2: the connection of the program run (<see cref="GameFlow"/>) with the sound output through
/// <see cref="PlaybackLoop"/>, as the window uses it. The timing itself: <see cref="PlaybackClockTests"/>.
/// </summary>
public sealed class PlaybackLoopTests : IDisposable
{
    private static readonly TimeSpan Step = TimeSpan.FromMilliseconds(1000.0 / 60);

    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-loop-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>Notes what the device gets; plays everything at once.</summary>
    private sealed class Device : ISampleDevice
    {
        public int PendingBuffers => 0;

        public int Buffers { get; private set; }

        public void Submit(short[] samples) => Buffers++;
    }

    /// <summary>Lets every shot wait for <see cref="Waits"/> updates.</summary>
    private sealed class WaitingOutput : IPlaybackSoundOutput
    {
        public const int Waits = 5;

        private int _asked;

        public List<PlayerControl> Controls { get; } = [];

        /// <summary>Updates the shot had waited when each playback began.</summary>
        public List<int> Started { get; } = [];

        public void Play(SoundCommand command)
        {
        }

        public void Play(SoundCommand command, TimeSpan time)
        {
        }

        public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0)
        {
        }

        public void StartPlayback()
        {
            Started.Add(_asked);
            _asked = 0;
        }

        public TimeSpan TurnEnded(PlayerControl control)
        {
            Controls.Add(control);
            return _asked++ < Waits ? Step : TimeSpan.Zero;
        }
    }

    private (FlowRun Run, PlayfieldRoundScreen Round) StartRound(string save, ISoundOutput output)
    {
        File.Copy(SavedGames.Path(save), Path.Combine(_folder, "GAME.TWS"));
        var run = new FlowRun(_folder, withData: true, output: output);
        run.Load("GAME");
        run.Press(BiosKey.Char('x'));
        return (run, run.UntilRound());
    }

    [GameDataFact]
    public void The_loop_follows_the_pictures_of_the_round_in_play()
    {
        var device = new Device();
        var speaker = new SpeakerOutput(device);
        var (run, round) = StartRound("s5-3-computer.TWS", speaker);
        var resets = 0;
        var loop = new PlaybackLoop(run.Host, run.Flow, () => speaker, () => resets++);
        var surface = new UI.Surface();
        int playbacks = 0, positions = 0;
        for (var i = 0; i < 20_000 && playbacks < 3 && run.Inner == round; i++)
        {
            var before = round.PlayingBack;
            loop.Update(Step, ScreenInput.None);
            loop.Picture();
            run.Host.Draw(surface);
            if (!before && round.PlayingBack)
                playbacks++;
            Assert.Equal(playbacks, resets);
            Assert.Equal(round.PlaybackPosition, run.Flow.PlaybackPosition);
            if (run.Flow.PlaybackPosition is not null)
                positions++;
        }

        Assert.Equal(3, playbacks);
        Assert.True(positions > 10);
        Assert.True(device.Buffers > 0);
        Assert.Equal("", run.Errors.ToString());
    }

    [GameDataFact]
    public void Nothing_is_handed_over_while_the_game_stands_still()
    {
        var device = new Device();
        var speaker = new SpeakerOutput(device);
        var (run, round) = StartRound("s5-3-computer.TWS", speaker);
        var loop = new PlaybackLoop(run.Host, run.Flow, () => speaker, () => { });
        for (var i = 0; i < 20_000 && (device.Buffers == 0 || !round.PlayingBack); i++)
        {
            loop.Update(Step, ScreenInput.None);
            loop.Picture();
        }

        run.Press(BossKeyScreen.F10);
        Assert.True(run.Flow.Frozen);
        var (buffers, position) = (device.Buffers, run.Flow.PlaybackPosition);
        for (var i = 0; i < 20; i++)
        {
            loop.Update(Step, ScreenInput.None);
            loop.Picture();
        }

        Assert.NotNull(position);
        Assert.Equal(position, run.Flow.PlaybackPosition);
        Assert.Equal(buffers, device.Buffers);
    }

    /// <summary>The round asks the output of the program run how long the shot waits, with the control of the player.</summary>
    [GameDataFact]
    public void The_shots_of_the_round_wait_for_the_output()
    {
        var output = new WaitingOutput();
        var (run, round) = StartRound("s5-3-computer.TWS", output);
        for (var i = 0; i < 20_000 && output.Started.Count < 2 && run.Inner == round; i++)
            run.Host.Update(Step, ScreenInput.None);

        Assert.Equal(2, output.Started.Count);
        Assert.All(output.Started, waited => Assert.Equal(WaitingOutput.Waits + 1, waited));
        Assert.Contains(PlayerControl.Computer, output.Controls);
    }

    /// <summary>Without a program run (failed start check) and before the main menu there is no output; the screens go on.</summary>
    [Fact]
    public void Without_a_flow_or_an_output_the_loop_only_updates_the_screens()
    {
        var host = new ScreenHost(new PlaceholderScreen());
        foreach (var loop in new[]
                 {
                     new PlaybackLoop(host, null, () => null, () => Assert.Fail("no playback")),
                     new PlaybackLoop(host, () => null, () => null, () => false, () => Assert.Fail("no playback")),
                 })
        {
            loop.Update(Step, ScreenInput.None);
            loop.Picture();
        }

        Assert.True(host.IsRunning);
    }
}
