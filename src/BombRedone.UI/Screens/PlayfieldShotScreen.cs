using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Shot;

namespace BombRedone.UI.Screens;

/// <summary>Timing of the pictures of a shot.</summary>
/// <param name="Tick">One tick of the flight. [APPROX] The original has no delay there; it ran as fast as the machine.</param>
/// <param name="Explosion">Delay(ES) after each palette step of the explosion (option ES, DS:E8C6, milliseconds).</param>
/// <param name="Fall">Delay(FS) after each row of a falling tank (option FS, DS:E8C8, milliseconds).</param>
public sealed record ShotTiming(TimeSpan Tick, TimeSpan Explosion, TimeSpan Fall)
{
    /// <summary>Timing from the options ES and FS of BOMB.CFG, 15 ms per tick.</summary>
    public static ShotTiming FromOptions(int explosionSpeed, int fallSpeed) =>
        new(TimeSpan.FromMilliseconds(15), TimeSpan.FromMilliseconds(explosionSpeed), TimeSpan.FromMilliseconds(fallSpeed));

    /// <summary>
    /// How long a picture of <paramref name="frame"/> stands: ES after a palette step, FS after a row of a falling tank, one
    /// tick else. The one assignment for the screens and for the sound that follows their pictures (#404, P3-2:
    /// FramePacedSoundOutput in the desktop).
    /// </summary>
    public TimeSpan Hold(ShotFrame frame) => frame switch
    {
        ShotFrame.Palette => Explosion,
        ShotFrame.Fall => Fall,
        _ => Tick,
    };

    /// <summary>
    /// How long a picture really stands when Core gives out <paramref name="delayMs"/> of Crt.Delay after it and before the
    /// next one (#420). [ORIGINAL] Crt.Delay (11F8:029C) holds the program, so the next picture cannot come before it is
    /// over: the 100 ms of the firing tone (O4:01F9–02D1, MIRV O4:1B11–1BE9), 201 ms of the laser (O4:38A1–3979), the tones
    /// of a lost shot (O4:1194–11CA). Those blocks are skipped without "Effect" (DS:E8B3), the delays go with them.
    /// </summary>
    /// <param name="frame">The picture; null: the last one of the turn, before the first of the shot.</param>
    public TimeSpan Hold(ShotFrame? frame, int delayMs)
    {
        var hold = frame is { } kind ? Hold(kind) : TimeSpan.Zero;
        var delay = TimeSpan.FromMilliseconds(delayMs);
        return delay > hold ? delay : hold;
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
