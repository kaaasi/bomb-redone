namespace BombRedone.Desktop.Tests;

/// <summary>
/// Issue #411 (spur ton-uhr): the explosion tone keeps its distance to the explosion picture, whatever came before the shot
/// and however long it flies. On the pipe before (ac26e20) the same shots gave 34, 45, 68, 75, 103, 114, 123, 133 ms on a
/// loop without a hitch, 76..175 ms with 50 ms to compute a shot and 93..223 ms with a hang of 80 ms in each turn
/// (docs/analyse/ton.md section 12.5).
/// </summary>
public sealed class PlaybackClockTests
{
    /// <summary>Shots of the two players in turn, short and long flights; nobody dies.</summary>
    private static readonly (int Angle, int Power)[] Shots =
        [(80, 60), (100, 60), (80, 90), (100, 90), (80, 70), (100, 70), (80, 60), (100, 60)];

    /// <summary>Length of the firing tone of the ballistic weapons, ms.</summary>
    private const int LaunchMs = 100;

    /// <summary>A picture of the window, ms.</summary>
    private const double Refresh = 1000.0 / 60;

    private static List<PlaybackBench.Shot> Play(PlaybackBench bench, double turnStallMs = 0, double flightStallMs = 0) =>
        [.. Shots.Select(s => bench.Fire(s.Angle, s.Power, turnStallMs, flightStallMs))];

    /// <param name="computeMs">Time Core takes for a shot; the pictures must not skip it.</param>
    /// <param name="turnStallMs">A hang in each turn: the device plays on and stands still.</param>
    /// <param name="flightStallMs">A hang in each flight, bridged by the device (40) or not (150).</param>
    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(50, 0, 0)]
    [InlineData(200, 0, 0)]
    [InlineData(0, 80, 0)]
    [InlineData(0, 400, 0)]
    [InlineData(0, 0, 40)]
    [InlineData(0, 0, 150)]
    [InlineData(50, 80, 150)]
    public void Explosion_tone_keeps_its_distance_to_the_picture(double computeMs, double turnStallMs, double flightStallMs)
    {
        var shots = Play(new PlaybackBench(computeMs), turnStallMs, flightStallMs);

        Assert.True(shots.Max(s => s.Flight) - shots.Min(s => s.Flight) > 150, "short and long flights");
        // The latency less at most one refresh (a picture waits for the window) and the hold it was already due, plus
        // the device's buffer.
        const int latest = SampleQueue.PictureLatencyMs + SampleQueue.ChunkMs;
        Assert.All(shots, s => Assert.InRange(s.RingOffset, latest - 40, latest));
        Assert.All(shots, s => Assert.InRange(s.StartOffset, latest - 40, latest));
        // #420: the picture stands for the 100 ms of the firing tone (O4:01F9-02D1) before the shell appears.
        Assert.All(shots, s => Assert.InRange(s.LaunchOffset, latest - 40 - LaunchMs - Refresh, latest - LaunchMs + Refresh));
    }

    /// <summary>Picture and device on clocks that differ by 2 %: the difference does not add up over the shots.</summary>
    [Theory]
    [InlineData(1.02)]
    [InlineData(0.98)]
    public void A_device_on_another_clock_does_not_drift_away(double speed)
    {
        var shots = Play(new PlaybackBench(deviceSpeed: speed));

        var error = 0.02 * shots.Max(s => s.Flight);
        const int latest = SampleQueue.PictureLatencyMs + SampleQueue.ChunkMs;
        Assert.All(shots, s => Assert.InRange(s.RingOffset, latest - 40 - error, latest + error));
    }

    /// <summary>
    /// #404, #411: the latency against session 12 (same machine and recording path, ton_zeit.py messen --rot 40, ton.md
    /// section 12.4). The remake 514c965 had no latency and the ring tone one tick (15 ms) early; its pipe in this bench gives
    /// 15 ms on average for the ring tone on its picture, so 0 ms for that state. Measured less bench is the share of the
    /// window and the device, which with the bench of now must land where the original is.
    /// </summary>
    // The test only pins the constant to the measured values it was chosen from; it proves no fidelity. The acceptance is
    // the Windows check with a new recording (ton.md section 12.5).
    [Fact]
    public void Latency_puts_the_explosion_tone_where_the_original_of_session_12_has_it()
    {
        int[] original = [3, -6, 20];             // s12_01..03
        int[] remake = [-40, -36, -36];           // s12_04..06, 514c965
        const int benchThen = 0;

        var now = Play(new PlaybackBench()).Average(s => s.RingOffset);
        var expected = remake.Average() - benchThen + now;

        Assert.InRange(expected, -10, 30);        // the user's target
        Assert.InRange(expected - original.Average(), -10, 10);
    }

    /// <summary>
    /// #420: the firing tone against the first flight picture as in the original, over the same recording path (game bar,
    /// ton_zeit.py flug, ton.md section 12.6). Measured less bench on 97c966b is again the share of the window and the device.
    /// </summary>
    [Fact]
    public void Firing_tone_comes_before_the_shell_as_in_the_original()
    {
        int[] original = [-52, -62, -52];                     // s12_01..03
        int[] remake = [72, 35, 41, 61, 54, 56];              // s14_01..06, 97c966b
        const double benchThen = 44;              // the same shots in this bench then

        var now = Play(new PlaybackBench()).Average(s => s.LaunchOffset);
        var expected = remake.Average() - benchThen + now;

        Assert.InRange(expected - original.Average(), -Refresh, Refresh);
    }
}
