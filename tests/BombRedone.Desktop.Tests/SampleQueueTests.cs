using BombRedone.Core.Sound;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// The sample queue of the desktop sound output (P3-5 of the final check round 6, time line since #411), without an audio
/// device.
/// </summary>
public sealed class SampleQueueTests
{
    private const int PerMs = SampleQueue.SampleRate / 1000;
    private const int Chunk = PerMs * SampleQueue.ChunkMs;
    private const int Latency = SampleQueue.SampleRate * SampleQueue.PictureLatencyMs / 1000;

    /// <summary>A device whose buffers are played when the test says so.</summary>
    private sealed class Device : ISampleDevice
    {
        public int PendingBuffers { get; set; }

        public List<short> Samples { get; } = [];

        public List<int> Buffers { get; } = [];

        public void Submit(short[] samples)
        {
            PendingBuffers++;
            Samples.AddRange(samples);
            Buffers.Add(samples.Length);
        }

        /// <summary>Plays everything it has.</summary>
        public void RunDry() => PendingBuffers = 0;
    }

    private static TimeSpan Ms(double ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void Sound_leaves_in_order_by_the_latency_of_the_pictures_late()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(12));
        queue.Add(SoundCommand.NoSound);
        const int tone = 12 * SampleQueue.SampleRate / 1000;
        Assert.Equal(tone, queue.Count);

        queue.Pump(device, null);                 // outside a playback the device holds no more than the latency
        Assert.All(device.Samples, s => Assert.Equal(0, s));
        Assert.InRange(device.Samples.Count, Latency - Chunk, Latency + Chunk);
        Assert.Equal(tone, queue.Count);

        device.RunDry();
        queue.Advance(Ms(SampleQueue.PictureLatencyMs));
        queue.Pump(device, null);
        Assert.Equal(0, queue.Count);
        Assert.Equal([Chunk, Chunk, tone - 2 * Chunk], device.Buffers.TakeLast(3));
        Assert.Equal(tone, device.Samples.Count(s => s != 0));
    }

    [Fact]
    public void A_playback_drops_what_still_waits_and_starts_with_its_first_picture()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.Add(SoundCommand.Delay(500));       // left over from before
        queue.StartPlayback();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(200));
        queue.Pump(device, TimeSpan.Zero);

        Assert.InRange(device.Samples.FindIndex(s => s != 0), Latency - 1, Latency + 1);
        Assert.InRange(device.Samples.Count, PerMs * SampleQueue.PlaybackLeadMs, SampleQueue.PlaybackLeadMs * PerMs + 2 * Chunk);
    }

    [Fact]
    public void Samples_of_skipped_pictures_are_dropped_after_a_hang()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.StartPlayback();
        queue.Add(SoundCommand.Delay(300));
        queue.Add(SoundCommand.Sound(1000));      // due with the picture at 300 ms
        queue.Add(SoundCommand.Delay(100));
        queue.Pump(device, TimeSpan.Zero);

        device.RunDry();
        device.Samples.Clear();
        queue.Pump(device, Ms(290));              // the loop hung, the device has nothing left
        Assert.InRange(device.Samples.FindIndex(s => s != 0), Latency + 9 * PerMs, Latency + 11 * PerMs);
    }

    [Fact]
    public void Samples_wait_while_the_pictures_stand()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.StartPlayback();
        queue.Add(SoundCommand.Delay(50));
        queue.Add(SoundCommand.Sound(1000));      // due with the picture at 50 ms
        queue.Add(SoundCommand.Delay(100));
        queue.Pump(device, TimeSpan.Zero);
        Assert.All(device.Samples, s => Assert.Equal(0, s));

        device.RunDry();                          // boss screen: neither Advance nor Pump, the device plays what it has
        device.Samples.Clear();
        queue.Pump(device, Ms(5));                // back at the next picture: 45 ms to go
        Assert.All(device.Samples, s => Assert.Equal(0, s));
        device.RunDry();
        device.Samples.Clear();
        queue.Pump(device, Ms(50));
        Assert.InRange(device.Samples.FindIndex(s => s != 0), Latency - PerMs, Latency + PerMs);
    }

    [Fact]
    public void Beyond_20_seconds_delays_are_dropped_but_tone_changes_still_apply()
    {
        var queue = new SampleQueue();
        queue.Add(SoundCommand.Sound(500));
        queue.Add(SoundCommand.Delay(SampleQueue.MaxQueuedMs));
        var full = queue.Count;
        queue.Add(SoundCommand.Delay(100));
        Assert.Equal(full, queue.Count);

        queue.Add(SoundCommand.NoSound);
        queue.StartPlayback();                    // empties the queue, the tone state stays
        queue.Add(SoundCommand.Delay(10));
        var device = new Device();
        queue.Pump(device, TimeSpan.Zero);
        Assert.Equal(0, queue.Count);
        Assert.All(device.Samples, s => Assert.Equal(0, s));
    }
}
