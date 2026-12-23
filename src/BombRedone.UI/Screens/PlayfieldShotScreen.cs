using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Shot;

namespace BombRedone.UI.Screens;

/// <summary>
/// Timing of the pictures of a shot. A picture stands as long as it is visible in the original: the Crt.Delay the program
/// gives after it, plus the time the program computes and draws for it (#422, docs/analyse/ton.md section 12.7), plus the
/// time it computes before it draws anything of the next one (<see cref="Before"/>, #426).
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
    /// ES after a palette step, FS after a row of a falling tank, one tick for the flight and for pictures without a size,
    /// plus the drawing time. The steps of a motion (landslide, Dirt ball, the empty sky between two waves) stand only as long
    /// as the original needs for the next picture (<see cref="Before"/>).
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

    /// <summary>
    /// How much longer the picture before <paramref name="next"/> stands: the original computes or clears while the old picture
    /// is still on screen (#426, P3-1). [APPROX] Instructions counted in the probe as in <see cref="DrawingTime"/>; the black
    /// rings and the black beam also measured in the recordings (43–57 ms, 100 ms). docs/analyse/ton.md section 12.8.
    /// </summary>
    public static TimeSpan Before(ShotFrame next)
    {
        double size = next.Size;
        return TimeSpan.FromMilliseconds(next.Kind switch
        {
            ShotFrameKind.Wipe => SearchMs * size,
            // 31 ring pairs copied from the background (O5:08D1–0940).
            ShotFrameKind.RingsOut => 40,
            // Positions of the five steps of each particle (O5:0DA0) and of each grain (O6:1197–1380), Real48.
            ShotFrameKind.Wave => 1.53 * size,
            ShotFrameKind.Grains => 0.3 * size,
            // The path of the first bolt (O6:14C5), 159 rows.
            ShotFrameKind.Bolt when next.Size > 0 => 43,
            // The motions without a delay (#428): a picture appears when the original has drawn it. Landslide: instructions counted
            // by Core. Dirt ball: Graph.Circle of radius r takes 0.59 + 0.198 r in the probe.
            ShotFrameKind.LandslideStep or ShotFrameKind.Landslide => size / InstructionsPerMs,
            ShotFrameKind.Dirt => 0.198 * size,
            _ => 0,
        });
    }

    /// <summary>The machine of the reference: DOSBox with cycles=fixed 3000.</summary>
    private const double InstructionsPerMs = 3000;

    /// <summary>One search over the 64000 pixels of the screen (U431:0594), ms.</summary>
    private const double SearchMs = 107;

    private TimeSpan Undelayed(ShotFrame frame) => frame.Kind switch
    {
        ShotFrameKind.Palette or ShotFrameKind.Ring => Explosion,
        ShotFrameKind.Fall => Fall,
        ShotFrameKind.Explosion or ShotFrameKind.Crater when frame.Size > 0 => TimeSpan.Zero,
        ShotFrameKind.Flight or ShotFrameKind.Explosion or ShotFrameKind.Crater => Tick,
        _ => TimeSpan.Zero,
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
            // One colour (laser charge 0.024, tank colour 0.037, Sonic Blaster 0.061). With Delay(0) the 403 steps of a death
            // picture (O5:29A0) flash for two pictures of the recording s5_106; 16.9 ms are at least one at 60 Hz.
            ShotFrameKind.Palette => 0.042,
            // Two ellipses and a new tank colour (O5:0525–062A, 0640–0799).
            ShotFrameKind.Ring => 0.17 + 0.09 * size,
            ShotFrameKind.Fade => 0.53,
            // One step of the beam (O4:3B83–43EC); each spark needs Real48 products and a tone.
            ShotFrameKind.Beam => 0.28 + 0.22 * size,
            ShotFrameKind.Cleanup => SearchMs * size,
            ShotFrameKind.RingsOut => 2 * SearchMs,
            // The body of the tank, nine pixels below it, the damage (O7:0020).
            ShotFrameKind.Fall => 0.32,
            // Neighbours read, one drawn by Random, the pixel copied (O6:0A50–0E3F).
            ShotFrameKind.Cri => 0.07 * size,
            // 58,002 tones without a delay: 522 ms in all four recordings of session 16 (s16_01-03, s16_05), whatever the CRI
            // and the damage (#418, ton.md section 12.10).
            ShotFrameKind.Siren => 522.0 / 58002 * size,
            // Real48 sums, GetPixel and PutPixel of the driver, a tone.
            ShotFrameKind.Splinters => 0.475 * size,
            ShotFrameKind.Wave or ShotFrameKind.Particles => 0.07 * size,
            // Position (Real48), mirroring, pixel, tone.
            ShotFrameKind.Fountain => 0.32 * size,
            ShotFrameKind.Grains => 0.048 * size,
            // 159 rows drawn with the path of the next bolt computed beside, then taken back with a tone each.
            ShotFrameKind.Bolt => 62,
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
            if (screen._frames.Count > 0)
                screen._frames[^1] = screen._frames[^1] with { Hold = screen._frames[^1].Hold + ShotTiming.Before(frame) };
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
