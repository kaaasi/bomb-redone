using BombRedone.Audio;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Review ton-uhr P2-1: a computer fires right after its last tone. The shot waits until that tone is over, picture and
/// sound together. Before the fix the same rounds (133 turns with tone, 27.1 s) lost 3.3 s of it and 13 turns were silent
/// (docs/analyse/ton.md section 12.5).
/// </summary>
public sealed class TurnSoundTests
{
    private static List<PlaybackBench.Turn> Round(int kind, int playbackTones, double computeMs = 0) =>
        new PlaybackBench(computeMs, computer: kind, playbackTones: playbackTones).ComputerRound();

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    [InlineData(7)]
    public void Tones_of_a_computer_turn_are_played_before_the_shot(int kind)
    {
        var turns = Round(kind, playbackTones: 0);

        Assert.Contains(turns, t => t.Given > 0);
        // Setting the first tone of a turn on the time line may take off a part of a buffer, as for every turn.
        const int buffer = SampleQueue.SampleRate / 1000 * SampleQueue.ChunkMs;
        Assert.All(turns, t => Assert.InRange(t.Played, t.Given - buffer, t.Given));
        // The time the turn driver saves up (100 ms) at most.
        Assert.All(turns, t => Assert.InRange(t.WaitedMs, 0, 100));
        Assert.Contains(turns, t => t.WaitedMs > 0);
    }

    /// <summary>The wait does not move the sound of the shot against its pictures (#411).</summary>
    [Theory]
    [InlineData(1, 0)]
    [InlineData(2, 0)]
    [InlineData(3, 50)]
    [InlineData(6, 50)]
    public void The_shot_after_a_computer_turn_sounds_with_its_pictures(int kind, double computeMs)
    {
        var launches = Round(kind, playbackTones: 1, computeMs).Where(t => t.StartOffset is not null).ToList();

        Assert.True(launches.Count > 5, $"{launches.Count} shots with a tone");
        const int latest = SampleQueue.PictureLatencyMs + SampleQueue.ChunkMs;
        Assert.All(launches, t => Assert.InRange(t.StartOffset!.Value, latest - 40, latest));
        // #420: the shell appears after the firing tone of 100 ms; one picture of the window more or less.
        var flights = launches.Where(t => t.LaunchOffset is not null).ToList();
        Assert.NotEmpty(flights);
        Assert.All(flights, t => Assert.InRange(t.LaunchOffset!.Value, latest - 40 - 100 - 17, latest - 100 + 17));
    }

    /// <summary>A keyboard player's shot never waits, even right after a tone of the turn.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void A_keyboard_player_fires_at_once(int pause)
    {
        var bench = new PlaybackBench(playbackTones: 0);
        var turns = Enumerable.Range(0, 6).Select(i => bench.SteerAndFire(i, pause)).ToList();

        Assert.All(turns, t => Assert.True(t.Given > 0));
        Assert.All(turns, t => Assert.Equal(0, t.WaitedMs));
    }

    /// <summary>
    /// #444: the computing time of the original lies between the tones as the device plays them, 23.2 ms per step of the angle
    /// and 20.6 of the power (recording s7_01: 23.4 and 20.6 to 21.1); the tones themselves are whole and unchanged.
    /// </summary>
    [Theory]
    [InlineData(Scancode.Left, 1750, 23.23)]
    [InlineData(Scancode.Right, 2000, 23.23)]
    [InlineData(Scancode.Up, 2500, 20.58)]
    [InlineData(Scancode.Down, 1500, 20.58)]
    public void The_tones_of_a_turn_come_as_fast_as_in_the_original(int key, int hz, double original)
    {
        var tones = new PlaybackBench(playbackTones: 0).Steer(key, 45, 300);

        Assert.InRange(tones.Count, 40, 50);
        // The device sets the first tone on the time line; from the second on they follow the turn.
        var step = (tones[^1].Start - tones[1].Start) / (tones.Count - 2);
        Assert.InRange(step, original * 0.98, original * 1.02);
        var tone = new SpeakerSynth(SampleQueue.SampleRate).Render([SoundCommand.Sound(hz), SoundCommand.Delay(10)]);
        Assert.All(tones.Skip(1), t => Assert.Equal(tone, t.Samples));
        // No tone is torn off the others by the frames of the window.
        for (var i = 2; i < tones.Count; i++)
            Assert.InRange(tones[i].Start - tones[i - 1].Start, original - 1, original + 1);
    }
}
