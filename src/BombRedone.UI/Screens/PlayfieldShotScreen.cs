using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Shot;

namespace BombRedone.UI.Screens;

/// <summary>
/// Timing of the pictures of a shot. A picture stands as long as it is visible in the original: the Crt.Delay the program
/// gives after it, plus the time the program computes and draws for it (#422, docs/analyse/ton.md section 12.7).
/// </summary>
/// <param name="Tick">One tick of the flight. [APPROX] The original has no delay there; it ran as fast as the machine.</param>
/// <param name="Explosion">Delay(ES) after each palette step of the explosion (option ES, DS:E8C6, milliseconds).</param>
/// <param name="Fall">Delay(FS) after each row of a falling tank (option FS, DS:E8C8, milliseconds).</param>
public sealed record ShotTiming(TimeSpan Tick, TimeSpan Explosion, TimeSpan Fall)
{
    /// <summary>Timing from the options ES and FS of BOMB.CFG, 15 ms per tick.</summary>
    public static ShotTiming FromOptions(int explosionSpeed, int fallSpeed) =>
        new(TimeSpan.FromMilliseconds(15), TimeSpan.FromMilliseconds(explosionSpeed), TimeSpan.FromMilliseconds(fallSpeed));

    /// <summary>
    /// How long a picture of <paramref name="frame"/> stands where no delay of Core is known (<see cref="PlayfieldShotScreen"/>):
    /// ES after a palette step, FS after a row of a falling tank, one tick where the original has neither a delay nor a
    /// measured drawing time, plus the drawing time.
    /// </summary>
    public TimeSpan Hold(ShotFrame frame) => Hold(frame, null);

    /// <summary>
    /// How long a picture stands when Core gives out <paramref name="delayMs"/> of Crt.Delay after it and before the next one.
    /// The one assignment for the screens and for the sound that follows their pictures (#404, P3-2: FramePacedSoundOutput in
    /// the desktop). [ORIGINAL] Crt.Delay (11F8:029C) holds the program for exactly the time given, shorter or longer than the
    /// usual hold (#420, #422): LS div k per step of the laser charge (O4:3789, 37F9, 3887), LS per step of the beam (O4:40C9),
    /// ES div 5 in the explosions of the MIRV (O4:13DB), 0 or ES in the last death picture (O5:29A0), 100 ms of the firing tone
    /// (O4:01F9–02D1, MIRV O4:1B11–1BE9), 201 ms of the laser (O4:38A1–3979), the tones of a lost shot (O4:1194–11CA). Tones
    /// are skipped without "Effect" (DS:E8B3), their delays go with them.
    /// </summary>
    /// <param name="frame">The picture; null: the last one of the turn, before the first of the shot.</param>
    /// <param name="delayMs">Sum of the delays; null: the original has none there (0 is a Delay(0)).</param>
    public TimeSpan Hold(ShotFrame? frame, int? delayMs)
    {
        if (frame is not { } picture)
            return TimeSpan.FromMilliseconds(delayMs ?? 0);
        var stand = delayMs is { } ms ? TimeSpan.FromMilliseconds(ms) : Undelayed(picture);
        return stand + DrawingTime(picture);
    }

    private TimeSpan Undelayed(ShotFrame frame) => frame.Kind switch
    {
        ShotFrameKind.Palette or ShotFrameKind.Ring => Explosion,
        ShotFrameKind.Fall => Fall,
        ShotFrameKind.Explosion or ShotFrameKind.Crater when frame.Size > 0 => TimeSpan.Zero,
        ShotFrameKind.Fade or ShotFrameKind.Cleanup => TimeSpan.Zero,
        _ => Tick,
    };

    /// <summary>
    /// [APPROX] Time the original computes and draws for a picture beside its delays. It depends on the machine; here that of
    /// the reference (DOSBox, cycles=fixed 3000): instructions of the original code counted in the probe, 3000 per
    /// millisecond, fitted by the size of the drawing and confirmed by the DOSBox recordings (docs/analyse/ton.md section
    /// 12.7). With the sound off a palette step takes less (0.03 + 0.006 R); that is not told apart. The flight has its own
    /// time (<see cref="Tick"/>).
    /// </summary>
    private static TimeSpan DrawingTime(ShotFrame frame)
    {
        double size = frame.Size;
        return TimeSpan.FromMilliseconds(frame.Kind switch
        {
            // Three ellipses per radius 0..R, drawn (O6:0265–035C) or copied (O6:0522–058C).
            ShotFrameKind.Explosion or ShotFrameKind.Crater => 0.3 * size + 0.045 * size * size,
            // The ramp of R + 1 colours with a tone each, then SetPal (O6:035E–051B).
            ShotFrameKind.Palette when frame.Size > 0 => 0.07 + 0.03 * size,
            // Two ellipses and a new tank colour (O5:0525–062A, 0640–0799).
            ShotFrameKind.Ring => 0.17 + 0.09 * size,
            ShotFrameKind.Fade => 0.53,
            // One step of the beam (O4:3B83–43EC); each spark needs Real48 products and a tone.
            ShotFrameKind.Beam => 0.28 + 0.22 * size,
            // One search over 64000 pixels (U431:0594).
            ShotFrameKind.Cleanup => 107 * size,
            _ => 0,
        });
    }
}

/// <summary>
/// Plays a shot on the playfield (spur schuss, Teil 5; every weapon since spur waffen): Core runs the shot, the landslide and
/// the falling tanks at once (<see cref="WeaponShot"/>, <see cref="AfterShot"/>) and reports every picture worth showing; this screen keeps those
/// pictures (frame and field, DAC) and shows them one after another. The trail, the explosion with its palette runs, the
/// crater, the landslide and the falling tanks are therefore exactly the pixels of Core. Drawing never changes the field.
/// </summary>
public sealed class PlayfieldShotScreen : IScreen
{
    private readonly PlayfieldScreen _playfield;
    private readonly List<(byte[] Pixels, byte[] Dac, TimeSpan Hold)> _frames = [];
    private readonly Func<IScreen?> _done;
    private int _index;
    private TimeSpan _shown;

    private PlayfieldShotScreen(PlayfieldScreen playfield, Func<IScreen?> done)
    {
        _playfield = playfield;
        _done = done;
    }

    /// <summary>Result of the flight (O4:01B7 only; null for laser and MIRV).</summary>
    public ShotResult? Result { get; private set; }

    /// <summary>Number of pictures kept.</summary>
    public int FrameCount => _frames.Count;

    /// <summary>
    /// Fires the weapon of <paramref name="shooter"/> on the field of <paramref name="playfield"/>, then the landslide
    /// (<paramref name="crumble"/>) and the falling tanks; <paramref name="done"/> gives the screen after the last picture.
    /// <paramref name="pattern"/> and <paramref name="detonation"/> are the choice of the MIRV dialog (weapon 7).
    /// </summary>
    public static PlayfieldShotScreen Fire(PlayfieldScreen playfield, PlayfieldTank shooter, ShotSettings settings, int crumble,
        bool fallDown, TurboPascalRandom random, ShotTiming timing, Func<IScreen?> done,
        MirvPattern pattern = MirvPattern.Random, MirvDetonation detonation = MirvDetonation.Impact)
    {
        ArgumentNullException.ThrowIfNull(playfield);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(timing);
        ArgumentNullException.ThrowIfNull(done);
        var screen = new PlayfieldShotScreen(playfield, done);
        void Capture(ShotFrame frame)
        {
            playfield.RefreshField();
            screen._frames.Add(([.. playfield.Screen.Pixels], [.. playfield.Dac], timing.Hold(frame)));
        }

        screen.Result = WeaponShot.Fire(playfield.Field, shooter, settings with { Frame = Capture }, random, pattern, detonation);
        AfterShot.Run(playfield.Field, crumble, fallDown, random, Capture);
        Capture(ShotFrame.Flight);
        return screen;
    }

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        _shown += elapsed;
        while (_index < _frames.Count && _shown >= _frames[_index].Hold)
        {
            _shown -= _frames[_index].Hold;
            _index++;
        }

        return _index >= _frames.Count ? _done() : this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (_frames.Count == 0)
        {
            _playfield.Draw(surface);
            return;
        }

        var (pixels, dac, _) = _frames[Math.Min(_index, _frames.Count - 1)];
        if (surface.Width != Surface.OriginalWidth || surface.Pixels.Length != pixels.Length)
            throw new ArgumentException("The playfield draws into a 320 x 200 surface only.", nameof(surface));
        pixels.CopyTo(surface.Pixels, 0);
        MenuGraphics.ApplyDac(dac, surface);
    }
}
