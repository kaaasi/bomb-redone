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
    public void A_playback_drops_waiting_silence_and_starts_with_its_first_picture()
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

    /// <summary>
    /// Review ton-uhr P2-1: a computer fires right after its last tone. That tone belongs to the turn just played and is
    /// heard to its end, even if no picture was shown between the tone and the shot.
    /// </summary>
    [Fact]
    public void The_last_tone_of_a_turn_is_played_before_the_playback()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(40));
        queue.Add(SoundCommand.NoSound);
        var tone = queue.Count;
        queue.Pump(device, null);
        queue.Advance(Ms(16.7));
        device.RunDry();

        queue.StartPlayback();
        queue.Add(SoundCommand.Delay(500));
        for (var t = 0; t < 400; t += 16)
        {
            queue.Pump(device, Ms(t));
            device.RunDry();
        }

        Assert.Equal(tone, device.Samples.Count(s => s != 0));
    }

    /// <summary>
    /// The rest of a turn and the playback after it: the shot waits while <see cref="SampleQueue.SoundLeft"/> says so, the
    /// tone of the turn is whole and the first tone of the playback keeps its distance to the first picture.
    /// </summary>
    [Fact]
    public void The_playback_after_the_rest_of_a_turn_starts_on_time()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(40));
        var tone = queue.Count;
        queue.Add(SoundCommand.NoSound);
        queue.Add(SoundCommand.Delay(200));       // silence behind the tone: nobody waits for it
        Assert.InRange(queue.SoundLeft.TotalMilliseconds, 39.9, 40.1);
        queue.Advance(Ms(30));
        Assert.InRange(queue.SoundLeft.TotalMilliseconds, 9.9, 10.1);
        queue.Advance(Ms(25));
        Assert.Equal(TimeSpan.Zero, queue.SoundLeft);

        queue.StartPlayback();                    // 15 ms after the end of the tone
        queue.Add(SoundCommand.Delay(100));
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(50));
        for (var t = 0; t < 200; t += 5)
        {
            queue.Pump(device, Ms(t));
            device.PendingBuffers = Math.Max(0, device.PendingBuffers - 1);     // plays 5 ms
        }

        var first = device.Samples.FindIndex(s => s != 0);
        Assert.InRange(first, 0, Chunk);          // due 55 ms ago, the latency
        Assert.All(device.Samples.Skip(first).Take(tone), s => Assert.NotEqual(0, s));
        var second = device.Samples.FindIndex(first + tone, s => s != 0);
        Assert.InRange(second, Latency + 100 * PerMs - Chunk, Latency + 101 * PerMs + Chunk);
    }

    /// <summary>The rest of a turn follows the buffers in the device without a gap, even if the device is a little early.</summary>
    [Fact]
    public void The_rest_of_a_turn_is_not_torn_apart()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(60));
        queue.Add(SoundCommand.NoSound);
        var tone = queue.Count;
        queue.Advance(Ms(30));
        queue.Pump(device, null);
        Assert.InRange(queue.Count, 1, tone - 1);
        queue.Advance(Ms(35));
        device.PendingBuffers = 3;                // about 45 ms played, 10 more than the screens got

        queue.StartPlayback();
        queue.Add(SoundCommand.Delay(500));
        queue.Pump(device, TimeSpan.Zero);

        var first = device.Samples.FindIndex(s => s != 0);
        Assert.Equal(tone, device.Samples.Count(s => s != 0));
        Assert.All(device.Samples.Skip(first).Take(tone), s => Assert.NotEqual(0, s));
    }

    [Fact]
    public void A_dropped_rest_is_not_waited_for()
    {
        var queue = new SampleQueue();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(40));
        queue.Drop();

        Assert.Equal(0, queue.Count);
        Assert.Equal(TimeSpan.Zero, queue.SoundLeft);
    }

    /// <summary>A tone after a pause in which nothing waited is due when it is given out, not at the end of the last one.</summary>
    [Fact]
    public void A_tone_after_a_pause_with_an_empty_queue_starts_now()
    {
        var queue = new SampleQueue();
        var device = new Device();
        queue.Advance(Ms(1000));
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(40));
        var tone = queue.Count;

        Assert.InRange(queue.SoundLeft.TotalMilliseconds, 39.9, 40.1);
        for (var i = 0; i < 20; i++)
        {
            queue.Pump(device, null);
            device.RunDry();
            queue.Advance(Ms(5));
        }

        Assert.Equal(tone, device.Samples.Count(s => s != 0));
    }

    /// <summary>A pause while samples still wait (no picture in between) becomes silence between the tones.</summary>
    [Fact]
    public void A_pause_while_samples_wait_is_filled_with_silence()
    {
        var queue = new SampleQueue();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(10));
        queue.Advance(Ms(50));
        queue.Add(SoundCommand.Delay(10));

        Assert.InRange(queue.Count, 60 * SampleQueue.SampleRate / 1000 - 2, 60 * SampleQueue.SampleRate / 1000 + 2);
        Assert.InRange(queue.SoundLeft.TotalMilliseconds, 9.9, 10.1);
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

    /// <summary>
    /// Review #441 P3-2: the pictures of a shot with several deaths took up to 27.8 s (six players); from 20 s on they were
    /// silent. Every second has a tone here, the last ones too, each with its picture.
    /// </summary>
    [Fact]
    public void A_long_playback_sounds_to_its_end()
    {
        const int total = 27_800;
        var queue = new SampleQueue();
        var device = new Device();
        queue.StartPlayback();
        for (var ms = 0; ms < total; ms += 100)
        {
            queue.Add(ms % 1000 == 700 ? SoundCommand.Sound(1000) : SoundCommand.NoSound);
            queue.Add(SoundCommand.Delay(100));
        }

        Assert.Equal(total * SampleQueue.SampleRate / 1000, queue.Count);
        for (double now = 0; now < total; now += 5)
        {
            device.PendingBuffers = Math.Max(0, device.PendingBuffers - 1);
            queue.Pump(device, Ms(now));
        }

        Assert.Equal(0, queue.Count);
        for (var ms = 700; ms < total; ms += 1000)
        {
            var at = Latency + ms * SampleQueue.SampleRate / 1000;
            Assert.Equal(0, device.Samples[at - 50 * PerMs]);
            Assert.NotEqual(0, device.Samples[at + 50 * PerMs]);
        }
    }

    /// <summary>The samples of a playback stay below 11 MB, however long its pictures take; tone changes still apply.</summary>
    [Fact]
    public void The_queue_of_a_playback_has_an_end()
    {
        var queue = new SampleQueue();
        queue.StartPlayback();
        for (var i = 0; i < 200; i++)
        {
            queue.Add(SoundCommand.Sound(500));
            queue.Add(SoundCommand.Delay(1000));
            queue.Add(SoundCommand.NoSound, Ms(1000));
        }

        Assert.InRange(queue.Count, SampleQueue.MaxPlaybackMs * PerMs, (SampleQueue.MaxPlaybackMs + 1000) * (PerMs + 1));
        Assert.True(queue.Count * sizeof(short) < 11_000_000);
    }

    /// <summary>
    /// Review #445 P3-3: runs of tones that share a time (<see cref="SampleQueue.Add(IReadOnlyList{SoundCommand}, TimeSpan?, TimeSpan, double)"/>)
    /// stop at the same limit, with and without a gate.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Runs_of_tones_end_at_the_limit_of_a_playback_too(bool gate)
    {
        var queue = new SampleQueue();
        queue.StartPlayback();
        for (var i = 0; i < 2; i++)
            queue.Add(SoundCommand.Delay((SampleQueue.MaxPlaybackMs - 500) / 2));     // a word: 65 s at most
        List<SoundCommand> run = [SoundCommand.Sound(500), SoundCommand.Sound(700)];
        TimeSpan? on = gate ? Ms(0.007) : null;
        queue.Add(run, on, Ms(1000));             // not full yet: whole
        var full = queue.Count;
        Assert.InRange(full / (SampleQueue.SampleRate / 1000.0), SampleQueue.MaxPlaybackMs + 499, SampleQueue.MaxPlaybackMs + 501);

        for (var i = 0; i < 20; i++)
            queue.Add(run, on, Ms(1000));
        Assert.Equal(full, queue.Count);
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
        queue.Drop();                             // empties the queue, the tone state stays
        queue.StartPlayback();
        queue.Add(SoundCommand.Delay(10));
        var device = new Device();
        queue.Pump(device, TimeSpan.Zero);
        Assert.Equal(0, queue.Count);
        Assert.All(device.Samples, s => Assert.Equal(0, s));
    }
}
