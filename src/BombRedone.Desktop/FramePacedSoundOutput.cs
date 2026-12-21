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
/// behaviour. The sound is never cut here: where it runs longer than the pictures (the
/// firing tone before the first flight picture, 100 ms at most; a death picture whose delays exceed ES), the following
/// frames give no delay until the pictures have caught up; flight tones of that stretch (Flying on) therefore sound
/// shorter. The holds are those of the screens (<see cref="ShotTiming.Hold"/>), whole milliseconds. The time line built
/// here starts with the first picture; <see cref="IPlaybackSoundOutput"/> plays it by the pictures actually shown (#411).
/// </remarks>
internal sealed class FramePacedSoundOutput(ISoundOutput inner, ShotTiming timing) : IFrameSoundOutput
{
    private readonly List<SoundCommand> _held = [];
    private bool _playback;
    private int _pictureMs;          // start of the picture shown now, from the turn's end
    private int _soundMs;            // delays given out since the turn's end
    private int _holdMs;             // hold of the picture shown now (0 before the first)

    public void Play(SoundCommand command)
    {
        if (!_playback)
        {
            inner.Play(command);
            return;
        }

        if (command.Kind != SoundCommandKind.Delay)
        {
            _held.Add(command);      // sounds from the next delay or the next picture on
            return;
        }

        Flush();
        _soundMs += command.Value;
        inner.Play(command);
    }

    public void BeginPlayback()
    {
        _playback = true;
        _pictureMs = _soundMs = _holdMs = 0;
        (inner as IPlaybackSoundOutput)?.StartPlayback();
    }

    public void Frame(ShotFrame kind)
    {
        if (!_playback)
            return;
        CatchUp();
        Flush();
        _holdMs = (int)timing.Hold(kind).TotalMilliseconds;
    }

    public void EndPlayback()
    {
        if (!_playback)
            return;
        CatchUp();
        Flush();
        _playback = false;
    }

    /// <summary>The next picture starts: the sound waits for it.</summary>
    private void CatchUp()
    {
        _pictureMs += _holdMs;
        _holdMs = 0;
        while (_pictureMs > _soundMs)
        {
            var gap = Math.Min(_pictureMs - _soundMs, ushort.MaxValue);
            inner.Play(SoundCommand.Delay(gap));
            _soundMs += gap;
        }
    }

    /// <summary>The tone changes held back sound from now on.</summary>
    private void Flush()
    {
        foreach (var command in _held)
            inner.Play(command);
        _held.Clear();
    }
}
