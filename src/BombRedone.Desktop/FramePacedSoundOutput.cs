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
/// [ORIGINAL] The original sounds while it draws (Crt.Sound between the drawing calls; the explosion tone sets in within
/// one picture of the first ring, session 11). Here, during a playback, the time of the pictures (the holds of the frames
/// before) and the time of the sound (the delays given out) are counted from the turn's end; at each frame a delay fills
/// the sound up to the picture. [APPROX] The sound is never cut: where it runs longer than the pictures (the firing tone
/// before the first flight picture, 100 ms at most; a death picture whose delays exceed ES), the following frames give no
/// delay until the pictures have caught up; flight tones of that stretch (Flying on) therefore sound shorter. The
/// pictures of a hold are those of <see cref="PlayfieldRoundScreen"/> (15 ms a flight tick, ES, FS), whole milliseconds.
/// </remarks>
internal sealed class FramePacedSoundOutput(ISoundOutput inner, ShotTiming timing) : IFrameSoundOutput
{
    private bool _playback;
    private int _pictureMs;          // start of the picture shown now, from the turn's end
    private int _soundMs;            // delays given out since the turn's end
    private int _holdMs;             // hold of the picture shown now (0 before the first)

    public void Play(SoundCommand command)
    {
        if (_playback && command.Kind == SoundCommandKind.Delay)
            _soundMs += command.Value;
        inner.Play(command);
    }

    public void BeginPlayback()
    {
        _playback = true;
        _pictureMs = _soundMs = _holdMs = 0;
    }

    public void Frame(ShotFrame kind)
    {
        if (!_playback)
            return;
        CatchUp();
        _holdMs = (int)Hold(kind).TotalMilliseconds;
    }

    public void EndPlayback()
    {
        if (!_playback)
            return;
        CatchUp();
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

    private TimeSpan Hold(ShotFrame kind) => kind switch
    {
        ShotFrame.Palette => timing.Explosion,
        ShotFrame.Fall => timing.Fall,
        _ => timing.Tick,
    };
}
