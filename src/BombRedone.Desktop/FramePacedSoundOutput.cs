using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>
/// Puts the sound commands of a round on the time line of its pictures (spur ton-zeit, #400): Core computes a shot with
/// its explosion and the deaths at once, <see cref="PlayfieldRoundScreen"/> shows the reported pictures one after another
/// for the hold of <see cref="ShotTiming"/>. Without help the commands played from the moment Core computed them and only
/// their delays took time: a flight has none, so the explosion sounded at the shot's start, about a second before its
/// picture (v0.9, measured in docs/analyse/ton.md section 12).
/// </summary>
/// <remarks>
/// [ORIGINAL] The original sounds while it draws: Crt.Sound before the rings are drawn (O6:0305); in emulator time the
/// explosion tone sets in 9..19 ms before the ring picture (ton.md sections 12.2 and 12.4). Here, during a playback, the
/// time of the pictures (the holds of the frames before) and the time of the sound (the delays given out) are counted from
/// the turn's end; at each frame a delay fills the sound up to the picture. [APPROX] Tone changes after the last delay
/// belong to the next picture (#404): Core reports a picture after drawing it, so the ring tones come before the ring
/// picture and are held back until it starts (15 ms later than the original's order). This is part of the compensation of
/// the output path together with <see cref="SampleQueue.PictureLatencyMs"/> (measured, ton.md section 12.4), not original
/// behaviour. The sound is never cut here, nor does it run ahead: the holds are those of the screens
/// (<see cref="ShotTiming.Hold(ShotFrame?, int?)"/>, <see cref="ShotTiming.Before"/>; parts of a
/// millisecond are carried over to the next picture), and a picture stands as long as the delays given out with it or longer, the last picture of the turn for the firing tone (#420; until then the shell flew while the
/// tone still sounded). The time line built here starts with the first picture; <see cref="IPlaybackSoundOutput"/> plays it
/// by the pictures actually shown (#411). [APPROX] The tones of the siren (<see cref="ShotFrameKind.Siren"/>, #418) have no
/// delay either, but the loop of tones is all the original does then: they share the hold of the picture evenly.
/// The same holds for the tones the original gives out for each grain, particle or splinter while it draws a picture (#437):
/// they are spread over the time that picture stands (<see cref="Spread"/>), those of a bolt of the lightning over the last
/// part of it (<see cref="PictureOver"/>, #440).
/// </remarks>
internal sealed class FramePacedSoundOutput(ISoundOutput inner, ShotTiming timing) : IFrameSoundOutput
{
    private readonly List<SoundCommand> _held = [];
    private bool _playback;
    private ShotFrame? _picture;     // the picture shown now, null before the first
    private int? _delays;            // delays given out since it started, ms; null: none
    private int _tones;              // siren: tones given out since the picture started
    private TimeSpan _toneTime;      // siren, spread tones: time they took
    private TimeSpan _behind;        // time of the pictures the sound has not caught up yet, less than 1 ms

    public void Play(SoundCommand command)
    {
        if (!_playback)
        {
            inner.Play(command);
            return;
        }

        if (command.Kind == SoundCommandKind.Sound && inner is IPlaybackSoundOutput output
            && _picture is { Kind: ShotFrameKind.Siren } siren && _tones < siren.Size)
        {
            // Not collected first: tens of thousands of tones. Counted from the start so that no rounding adds up.
            var end = timing.Hold(siren) * (++_tones / (double)siren.Size);
            output.Play(command, end - _toneTime);
            _toneTime = end;
            return;
        }

        if (command.Kind != SoundCommandKind.Delay)
        {
            _held.Add(command);      // sounds from the next delay or the next picture on
            return;
        }

        Flush();
        _delays = (_delays ?? 0) + command.Value;
        inner.Play(command);
    }

    /// <summary>Only the turns pause this way; the pictures of a playback have their own times (<see cref="ShotTiming"/>).</summary>
    public void Pause(TimeSpan time)
    {
        if (!_playback)
            inner.Pause(time);
    }

    public void BeginPlayback()
    {
        _playback = true;
        _picture = null;
        _delays = null;
        _tones = 0;
        _toneTime = TimeSpan.Zero;
        _behind = TimeSpan.Zero;
        (inner as IPlaybackSoundOutput)?.StartPlayback();
    }

    public void Frame(ShotFrame kind)
    {
        if (!_playback)
            return;
        PictureOver();
        var before = ShotTiming.Before(kind);
        if (before > TimeSpan.Zero)
        {
            // The picture before stands on while the original computes (#426); a tone it ended before that ends now.
            while (_held is [{ Kind: SoundCommandKind.NoSound }, ..])
            {
                inner.Play(_held[0]);
                _held.RemoveAt(0);
            }

            CatchUp(before);
        }

        if (!Spread(kind))
            Flush();
        _picture = kind;
    }

    public void EndPlayback()
    {
        if (!_playback)
            return;
        PictureOver();
        Flush();
        _playback = false;
    }

    /// <summary>The picture shown now has stood its hold; the tones of a bolt sound at the end of it.</summary>
    private void PictureOver()
    {
        var stand = timing.Hold(_picture, _delays);
        var tones = _held.TakeWhile(c => c.Kind == SoundCommandKind.Sound).ToList();
        if (_picture is { Kind: ShotFrameKind.Bolt } && tones.Count > 0 && inner is IPlaybackSoundOutput output)
        {
            // The original draws the bolt, then takes it back row by row with a tone each (O6:181F) and starts the next one.
            var whole = TimeSpan.FromMilliseconds((int)(_behind + stand).TotalMilliseconds);
            var time = BoltRow * tones.Count;
            output.Play(SoundCommand.NoSound, whole - time);
            output.Play(tones, null, time);
            _held.RemoveRange(0, tones.Count);
            _toneTime = whole;
        }

        CatchUp(stand);
    }

    /// <summary>
    /// [APPROX] One row of a bolt taken back with its tone: 156 instructions in the probe, 3000 per millisecond. 159 rows take
    /// 8.3 ms, 8.1 to 8.5 ms in the recording s5_100 (docs/analyse/ton.md section 12.13).
    /// </summary>
    private static readonly TimeSpan BoltRow = TimeSpan.FromMicroseconds(52);

    /// <summary>The picture has stood for <paramref name="stand"/>: the sound waits for the rest its delays and tones did not take.</summary>
    private void CatchUp(TimeSpan stand)
    {
        _behind += stand - TimeSpan.FromMilliseconds(_delays ?? 0) - _toneTime;
        var gap = (int)_behind.TotalMilliseconds;
        if (gap > 0)
        {
            inner.Play(SoundCommand.Delay(gap));
            _behind -= TimeSpan.FromMilliseconds(gap);
        }

        _delays = null;
        _tones = 0;
        _toneTime = TimeSpan.Zero;
    }

    /// <summary>
    /// [APPROX] Time from Crt.Sound to the Crt.NoSound right behind it (O5:0A1F and 0A24, 0CAC and 0CB1): 11 instructions in the
    /// probe and five accesses to the ports of DOSBox, 21 cycles of 3000 per millisecond. The clicks of the recordings have
    /// exactly that size (docs/analyse/ton.md section 12.12).
    /// </summary>
    private static readonly TimeSpan Click = TimeSpan.FromMicroseconds(7);

    /// <summary>
    /// From this radius on the rings of an explosion get a tone each (O6:0305). They are drawn for 50 ms (radius 30) or 180 ms
    /// (60), one tone stood for all of them before (#440). Smaller ones take 14 ms at most and are left as they were.
    /// </summary>
    private const int LargeExplosion = 30;

    /// <summary>[APPROX] Ring i takes 0.3 + 0.09 i ms, the terms of the time all rings take (<see cref="ShotTiming"/>).</summary>
    private const double RingGrowth = 0.09 / 0.3;

    /// <summary>
    /// The tones held back that belong to the single grains, particles, splinters, branches, rings or shells of
    /// <paramref name="picture"/>: the original gives them out one by one while it draws, each as long as its grain takes. Here
    /// they share the time the picture stands evenly (rings by their size), in whole milliseconds like every other gap
    /// (<see cref="CatchUp"/>), so that nothing after them moves.
    /// </summary>
    /// <returns>False if the picture has none (also with the sound off); nothing is given out then.</returns>
    private bool Spread(ShotFrame picture)
    {
        if (inner is not IPlaybackSoundOutput output)
            return false;
        // The last tones are those of the picture; before them may stand tones without a time of their own.
        var count = picture.Kind switch
        {
            ShotFrameKind.Wave or ShotFrameKind.Particles or ShotFrameKind.Fountain or ShotFrameKind.Grains
                or ShotFrameKind.Splinters or ShotFrameKind.Flight => picture.Size,
            ShotFrameKind.Explosion when picture.Size >= LargeExplosion => picture.Size + 1,
            // A branch without earth around it dies and has no tone.
            ShotFrameKind.Cri => Math.Min(picture.Size / 2, _held.Count - 1 - _held.FindLastIndex(c => c.Kind != SoundCommandKind.Sound)),
            _ => 0,
        };
        if (count <= 0)
            return false;
        var first = _held.Count;
        for (var missing = count; missing > 0; missing--)
        {
            first = first > 0 ? _held.FindLastIndex(first - 1, c => c.Kind == SoundCommandKind.Sound) : -1;
            if (first < 0)
                return false;
        }

        foreach (var command in _held.Take(first))
            inner.Play(command);
        _toneTime = TimeSpan.FromMilliseconds((int)(_behind + timing.Hold(picture, null)).TotalMilliseconds);
        output.Play([.. _held.Skip(first).Where(c => c.Kind == SoundCommandKind.Sound)],
            picture.Kind is ShotFrameKind.Wave or ShotFrameKind.Particles ? Click : null, _toneTime,
            picture.Kind == ShotFrameKind.Explosion ? RingGrowth : 0);
        if (_held[^1].Kind == SoundCommandKind.NoSound)
            inner.Play(_held[^1]);
        _held.Clear();
        return true;
    }

    /// <summary>The tone changes held back sound from now on.</summary>
    private void Flush()
    {
        foreach (var command in _held)
            inner.Play(command);
        _held.Clear();
    }
}
