using BombRedone.Audio;
using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// The desktop loop without window and sound device (issue #411): a real clock drives a model of the MonoGame loop (fixed
/// steps, caught up after a stall) and a model of the sound device (plays queued buffers in real time, stands still while it
/// has none). A round of two keyboard players on synthetic data; every shot gives the times at which its sounds are heard
/// and its pictures are shown.
/// </summary>
internal sealed class PlaybackBench
{
    /// <summary>Sound and pictures of one shot, real time in ms.</summary>
    /// <param name="FirstPicture">First picture of the playback on screen.</param>
    /// <param name="Launch">First sample of the firing tone heard.</param>
    /// <param name="Rings">First picture with the explosion rings on screen.</param>
    /// <param name="RingTone">First sample of the explosion tone heard.</param>
    public sealed record Shot(double FirstPicture, double Launch, double Rings, double RingTone)
    {
        public double LaunchOffset => Launch - FirstPicture;

        public double RingOffset => RingTone - Rings;

        public double Flight => Rings - FirstPicture;
    }

    /// <summary>
    /// The device: buffers are played back to back, an empty device waits for the next one. <paramref name="speed"/>: its
    /// clock against the real one.
    /// </summary>
    private sealed class Device(Func<double> clock, double speed) : ISampleDevice
    {
        private readonly Queue<double> _ends = new();
        private double _free;
        private double _lastSound = double.NegativeInfinity;

        /// <summary>Times (ms) at which a sound sets in after at least 25 ms of silence.</summary>
        public List<double> Onsets { get; } = [];

        public int PendingBuffers
        {
            get
            {
                while (_ends.Count > 0 && _ends.Peek() <= clock())
                    _ends.Dequeue();
                return _ends.Count;
            }
        }

        public void Submit(short[] samples)
        {
            var start = Math.Max(clock(), _free);
            var sampleMs = 1000.0 / SampleQueue.SampleRate / speed;
            for (var i = 0; i < samples.Length; i++)
            {
                if (samples[i] == 0)
                    continue;
                var t = start + i * sampleMs;
                if (t - _lastSound > 25)
                    Onsets.Add(t);
                _lastSound = t;
            }

            _free = start + samples.Length * sampleMs;
            _ends.Enqueue(_free);
        }
    }

    private const double StepMs = 1000.0 / 60;

    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private readonly bool[] _held = new bool[Scancode.Count];
    private readonly Device _device;
    private readonly SampleQueue _queue = new();
    private readonly PlayfieldRoundScreen _screen;
    private readonly RoundGame _game;
    private readonly Surface _surface = new();
    private readonly double _computeMs;
    private double _real;       // the real clock, ms
    private double _behind;     // time the loop has not given to updates yet

    private sealed class Output(SampleQueue queue) : IPlaybackSoundOutput
    {
        public void Play(SoundCommand command) => queue.Add(command);

        public void StartPlayback() => queue.StartPlayback();
    }

    /// <param name="computeMs">Real time Core takes to compute a shot.</param>
    /// <param name="deviceSpeed">Clock of the sound device against the real one.</param>
    public PlaybackBench(double computeMs = 0, double deviceSpeed = 1)
    {
        _computeMs = computeMs;
        _device = new Device(() => _real, deviceSpeed);
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        var random = new TurboPascalRandom(0x12345678);
        _game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 0), random);
        var playfield = new PlayfieldScreen(Fonts, _game.Field, _game.Wind, _game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, _game.Wind);
        var timing = ShotTiming.FromOptions(8, 5);
        var output = new FramePacedSoundOutput(new Output(_queue), timing);
        _screen = new PlayfieldRoundScreen(playfield, view, _game.Players, [PlayerControl.Keyboard, PlayerControl.Keyboard],
            _game.Start, () => _held, new RoundSettings(10, _game.Wind.Value, 0, true, Sound: true, Output: output,
                Speeds: new SpeedOptions(8, 5, 8, 5)), random, timing, new TurnSettings(Sound: true, Delay: 8), _ => null);
        Run(() => !_screen.PlayingBack);
    }

    /// <summary>
    /// One picture of the window as <see cref="DesktopGame"/> makes it: the updates that are due, then sound and picture.
    /// <paramref name="stallMs"/>: the loop hangs that long before it.
    /// </summary>
    private void Refresh(double stallMs = 0)
    {
        _real += StepMs + stallMs;
        _behind += StepMs + stallMs;
        while (_behind >= StepMs - 1e-9)
        {
            _behind -= StepMs;
            var step = TimeSpan.FromMilliseconds(StepMs);
            _queue.Advance(step);
            var playingBack = _screen.PlaybackPosition is not null;
            _screen.Update(step, ScreenInput.None);
            if (!playingBack && _screen.PlaybackPosition is not null)
            {
                _real += _computeMs;
                _behind = 0;                      // Game.ResetElapsedTime
            }
        }

        _queue.Pump(_device, _screen.PlaybackPosition);
        _screen.Draw(_surface);
    }

    private void Run(Func<bool> until)
    {
        for (var i = 0; !until(); i++)
        {
            Assert.True(i < 5000, "The bench does not come to an end.");
            Refresh();
        }
    }

    /// <summary>
    /// The player to move waits a second, then fires with <paramref name="angle"/> and <paramref name="power"/>; the loop
    /// hangs once for <paramref name="turnStallMs"/> in the turn and for <paramref name="flightStallMs"/> in the flight.
    /// </summary>
    public Shot Fire(int angle, int power, double turnStallMs = 0, double flightStallMs = 0)
    {
        var turnEnd = _real + 1000;
        Refresh(turnStallMs);
        Run(() => _real >= turnEnd);
        _game.Players[_screen.Round.ToMove - 1].Tank.Aim(angle, power);
        _held[Scancode.Space] = true;
        Run(() => _real > turnEnd + 60 || _screen.PlayingBack);
        Array.Clear(_held);
        Run(() => _screen.PlayingBack);

        var first = _real;
        double? rings = null;
        for (var picture = 1; _screen.PlayingBack; picture++)
        {
            var before = _surface.Pixels.ToArray();
            Refresh(picture == 10 ? flightStallMs : 0);
            // A tick of the flight changes a few pixels, the first ring is a filled disc.
            if (rings is null && _surface.Pixels.ToArray().Zip(before).Count(p => p.First != p.Second) > 100)
                rings = _real;
        }

        var onsets = _device.Onsets.Where(t => t >= first - 20).ToList();
        Assert.True(rings is not null && onsets.Count >= 2, $"rings at {rings}, sounds at {string.Join(' ', onsets)}");
        return new Shot(first, onsets[0], rings!.Value, onsets[1]);
    }
}
