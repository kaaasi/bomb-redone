using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>
/// What <see cref="DesktopGame"/> does with time and sound in one update and one picture, without MonoGame so it can be
/// tested (#411, review ton-uhr P3-2): the sound output gets the time of the screens and hands its samples over by the time
/// of the picture shown.
/// </summary>
/// <param name="speaker">The tone output; null until the main menu created it.</param>
/// <param name="playback">Time of the picture shown now since the start of the playback, null outside one.</param>
/// <param name="frozen">The game stands still (boss screen, overview, query, status window).</param>
/// <param name="resetElapsedTime"><see cref="Microsoft.Xna.Framework.Game.ResetElapsedTime"/>.</param>
internal sealed class PlaybackLoop(ScreenHost screens, Func<SpeakerOutput?> speaker, Func<TimeSpan?> playback,
    Func<bool> frozen, Action resetElapsedTime)
{
    /// <summary>The loop of a program run; without <paramref name="flow"/> (failed start check) there is no sound.</summary>
    public PlaybackLoop(ScreenHost screens, GameFlow? flow, Func<SpeakerOutput?> speaker, Action resetElapsedTime)
        : this(screens, speaker, () => flow?.PlaybackPosition, () => flow is not { Frozen: false }, resetElapsedTime)
    {
    }

    public void Update(TimeSpan elapsed, ScreenInput input)
    {
        // The sound stands while the game does (as in Picture).
        if (!frozen())
            speaker()?.Advance(elapsed);
        var playingBack = playback() is not null;
        screens.Update(elapsed, input);
        // Core computes a shot within this update. That time is not time of the pictures: without the reset the loop would
        // catch it up with updates and skip the first pictures of the flight (#411).
        if (!playingBack && playback() is not null)
            resetElapsedTime();
    }

    /// <summary>Called for each picture: after a hang several updates run before one picture, the sound follows the picture.</summary>
    /// <remarks>
    /// [APPROX] Samples of a shot Core has already computed (SpeakerOutput, A111) wait while the game stands still (boss
    /// screen, overview, query, status window; the original stops with NoSound there): they would belong to the flight after
    /// the return. Only the buffers already handed to the device play on (<see cref="SampleQueue.PlaybackLeadMs"/>).
    /// </remarks>
    public void Picture()
    {
        if (!frozen())
            speaker()?.Pump(playback());
    }
}
