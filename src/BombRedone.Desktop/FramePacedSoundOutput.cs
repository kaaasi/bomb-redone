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
/// </remarks>
internal sealed class FramePacedSoundOutput(ISoundOutput inner, ShotTiming timing) : IFrameSoundOutput
{
    private readonly List<SoundCommand> _held = [];
    private bool _playback;
    private ShotFrame? _picture;     // the picture shown now, null before the first
    private int? _delays;            // delays given out since it started, ms; null: none
    private int _tones;              // siren: tones given out since the picture started
    private TimeSpan _toneTime;      // siren: time they took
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
        CatchUp(timing.Hold(_picture, _delays));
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

        Flush();
        _picture = kind;
    }

    public void EndPlayback()
    {
        if (!_playback)
            return;
        CatchUp(timing.Hold(_picture, _delays));
        Flush();
        _playback = false;
    }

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

    /// <summary>The tone changes held back sound from now on.</summary>
    private void Flush()
    {
        foreach (var command in _held)
            inner.Play(command);
        _held.Clear();
    }
}
