using BombRedone.Core.Sound;

namespace BombRedone.Desktop.Tests;

/// <summary>The sample queue of the desktop sound output (P3-5 of the final check round 6), without an audio device.</summary>
public sealed class SampleQueueTests
{
    /// <summary>Samples of a chunk as the queue cuts them (44 per ms).</summary>
    private const int Chunk = SampleQueue.SampleRate / 1000 * SampleQueue.ChunkMs;

    [Fact]
    public void Delays_render_in_order_and_leave_in_chunks()
    {
        var queue = new SampleQueue();
        queue.Add(SoundCommand.Sound(1000));
        queue.Add(SoundCommand.Delay(120));
        queue.Add(SoundCommand.NoSound);
        Assert.Equal(120 * SampleQueue.SampleRate / 1000, queue.Count);

        var sizes = new List<int>();
        while (queue.TakeChunk() is { } chunk)
            sizes.Add(chunk.Length);
        Assert.Equal([Chunk, Chunk, 5292 - 2 * Chunk], sizes);
        Assert.Null(queue.TakeChunk());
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
        while (queue.TakeChunk() is not null)
        {
        }

        queue.Add(SoundCommand.Delay(10));
        var silence = queue.TakeChunk()!;
        Assert.All(silence, s => Assert.Equal(0, s));
    }
}
