using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Tests.Support;

namespace BombRedone.Desktop.Tests;

/// <summary>The volume (E3) acts on the sound device alone; the game runs the same at each volume.</summary>
public sealed class VolumeTests
{
    /// <summary>Plays two buffers per picture and keeps a checksum of the samples.</summary>
    private sealed class Device : ISampleDevice
    {
        public int PendingBuffers { get; private set; }

        public ulong Checksum { get; private set; } = 14695981039346656037;

        public bool Heard { get; private set; }

        public float Volume { get; private set; } = 1;

        public void Submit(short[] samples)
        {
            PendingBuffers++;
            foreach (var sample in samples)
            {
                Heard |= sample != 0;
                Checksum = unchecked((Checksum ^ (ushort)sample) * 1099511628211);
            }
        }

        public void Refresh() => PendingBuffers = Math.Max(0, PendingBuffers - 2);

        public void SetVolume(float volume) => Volume = volume;
    }

    [Theory]
    [InlineData(0, 0f)]
    [InlineData(35, 0.35f)]
    [InlineData(100, 1f)]
    public void The_volume_goes_to_the_device_and_a_mute_tone_still_holds_the_shot(int percent, float volume)
    {
        var device = new Device();
        using var speaker = new SpeakerOutput(device) { Volume = percent };
        speaker.Play(SoundCommand.Sound(440));
        speaker.Play(SoundCommand.Delay(100));

        Assert.Equal(volume, device.Volume);
        Assert.InRange(speaker.TurnEnded(PlayerControl.Computer).TotalMilliseconds, 90, 100);
    }

    [GameDataFact]
    public void A_battle_of_computers_is_the_same_at_each_volume()
    {
        var (loud, loudDevice) = Play(null);
        var (mute, muteDevice) = Play(0);

        Assert.Equal((1f, 0f), (loudDevice.Volume, muteDevice.Volume));
        Assert.True(loudDevice.Heard);
        Assert.Equal(loudDevice.Checksum, muteDevice.Checksum);
        Assert.Equal(loud, mute);
        Assert.True(loud.Select(t => t.Seed).Distinct().Count() > 20);
    }

    /// <summary>With the settings of a run before; null: without a file.</summary>
    private static (List<UpdateTrace> Trace, Device Device) Play(int? volume)
    {
        using var rig = new ReplayRig(withData: true);
        if (volume is { } percent)
            rig.PutSettings(new RemakeSettings { Volume = percent });
        var player = new RandomPlayer(3) { Computers = [2, 3, 4, 5] };
        var device = new Device();
        using var speaker = new SpeakerOutput(device);
        using var run = rig.Start(speaker, player.Held);
        return (rig.Play(run, player, new UnsteadyOutput(0), 6_000), device);
    }
}
