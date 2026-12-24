using BombRedone.UI;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>State of the game after an update, kept in a recording now and then to prove a replay right.</summary>
/// <param name="Seed">RandSeed; null before the main menu.</param>
/// <param name="Screen">Checksum of pixels and palette (<see cref="RecordingHash.Short"/>).</param>
internal readonly record struct Checkpoint(uint? Seed, ulong Screen)
{
    public void Write(PayloadWriter payload)
    {
        payload.Byte(Seed is null ? (byte)0 : (byte)1).Number(Seed ?? 0);
        payload.Number(Screen);
    }

    public static Checkpoint Read(PayloadReader payload)
    {
        var known = payload.Byte() != 0;
        var seed = payload.Number();
        var screen = payload.Number();
        payload.End();
        return new Checkpoint(known ? (uint)seed : null, screen);
    }
}

/// <summary>Takes checkpoints; draws into surfaces of its own (<see cref="IScreen.Draw"/> never changes the state).</summary>
internal sealed class CheckpointTaker
{
    /// <summary>Updates between two checkpoints: 5 s at 60 updates per second.</summary>
    public const int Interval = 300;

    private readonly Surface _surface = new();
    private readonly Surface _textSurface = new(BossScreen.Width, BossScreen.Height);
    private readonly byte[] _palette = new byte[Surface.PaletteSize * sizeof(uint)];

    public Checkpoint Take(GameFlow flow, ScreenHost screens)
    {
        var surface = flow.BossKey.Boss is null ? _surface : _textSurface;
        screens.Draw(surface);
        Buffer.BlockCopy(surface.Palette, 0, _palette, 0, _palette.Length);
        // Two checksums instead of a copy of the pixels; the factor makes their order count.
        return new Checkpoint(flow.Random?.Seed,
            unchecked(RecordingHash.Short(surface.Pixels) * 31 + RecordingHash.Short(_palette)));
    }
}
