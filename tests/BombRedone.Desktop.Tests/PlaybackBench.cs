using BombRedone.Audio;
using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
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
/// has none). In between runs the real path: <see cref="PlaybackLoop"/>, the round screen, <see cref="SpeakerOutput"/>.
/// On synthetic data either a round of two keyboard players, where every shot gives the times at which its sounds are heard
/// and its pictures are shown (<see cref="Fire"/>), or a round of four computers (<see cref="ComputerRound"/>).
/// </summary>
internal sealed class PlaybackBench
{
    /// <summary>Sound and pictures of one shot, real time in ms.</summary>
    /// <param name="FirstPicture">First picture of the playback on screen.</param>
    /// <param name="FirstFlight">First picture with the shell in flight on screen (its mark on the frame of the field).</param>
    /// <param name="Launch">First sample of the firing tone heard.</param>
    /// <param name="Rings">First picture with the explosion rings on screen.</param>
    /// <param name="RingTone">First sample of the explosion tone heard.</param>
    /// <param name="WaitedMs">Time the shot waited for the last tone of the turn.</param>
    public sealed record Shot(double FirstPicture, double FirstFlight, double Launch, double Rings, double RingTone, double WaitedMs)
    {
        /// <summary>From the first flight picture to the firing tone; negative: the tone comes first (#420).</summary>
        public double LaunchOffset => Launch - FirstFlight;

        /// <summary>From the start of the playback to the firing tone.</summary>
        public double StartOffset => Launch - FirstPicture;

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

        /// <summary>Times (ms) of the samples that are not silent, since the test cleared them.</summary>
        public List<double> Tone { get; } = [];

        /// <summary>The samples to <see cref="Tone"/>.</summary>
        public List<short> Levels { get; } = [];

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
                Tone.Add(t);
                Levels.Add(samples[i]);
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
    private readonly SpeakerOutput _speaker;
    private readonly Output _output;
    private readonly FrameSpy _frames;
    private readonly PlaybackLoop _loop;
    private readonly ScreenHost _host;
    private readonly PlayfieldRoundScreen _screen;
    private readonly RoundGame _game;
    private readonly Surface _surface = new();
    private readonly double _computeMs;
    private double _real;       // the real clock, ms
    private double _behind;     // time the loop has not given to updates yet
    private double _waited;     // time the shot waited for the last tone of its turn
    private bool _reset;        // Game.ResetElapsedTime was called in this update

    /// <summary>
    /// Passes everything on and counts the tone of the turns. <paramref name="playbackTones"/>: so many tones of each
    /// playback sound, the others become silence of the same length; then the tone the device gets is that of the turns.
    /// </summary>
    private sealed class Output(IPlaybackSoundOutput inner, int playbackTones) : IPlaybackSoundOutput
    {
        private int _tones;

        private readonly SpeakerSynth _synth = new(SampleQueue.SampleRate);

        public bool InPlayback { get; set; }

        /// <summary>Samples of the turns that are not silent.</summary>
        public int TurnTone { get; set; }

        public TimeSpan TurnEnded(PlayerControl control) => inner.TurnEnded(control);

        public void Play(SoundCommand command)
        {
            if (!InPlayback)
            {
                var samples = new List<short>();
                _synth.Apply(command, samples);
                TurnTone += samples.Count(s => s != 0);
            }

            var muted = InPlayback && command.Kind == SoundCommandKind.Sound && ++_tones > playbackTones;
            inner.Play(muted ? SoundCommand.NoSound : command);
        }

        public void Pause(TimeSpan time) => inner.Pause(time);

        public void Play(SoundCommand command, TimeSpan time) =>
            inner.Play(++_tones > playbackTones ? SoundCommand.NoSound : command, time);

        public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0)
        {
            if (_tones < playbackTones)
                inner.Play(tones, gate, time, growth);
            else
                inner.Play(SoundCommand.NoSound, time);
            _tones += tones.Count;
        }

        public void StartPlayback()
        {
            InPlayback = true;
            _tones = 0;
            inner.StartPlayback();
        }
    }

    /// <param name="computeMs">Real time Core takes to compute a shot.</param>
    /// <param name="deviceSpeed">Clock of the sound device against the real one.</param>
    /// <param name="computer">Four computers of this kind (1..7) instead of two keyboard players.</param>
    /// <param name="playbackTones">Only the turns and so many tones of each playback sound.</param>
    /// <param name="weapon">Everybody has only this weapon, 1000 of it; null: the stocks of a new game.</param>
    public PlaybackBench(double computeMs = 0, double deviceSpeed = 1, int? computer = null, int playbackTones = int.MaxValue,
        int? weapon = null)
    {
        _computeMs = computeMs;
        _device = new Device(() => _real, deviceSpeed);
        var count = computer is null ? 2 : 4;
        var control = computer is null ? PlayerControl.Keyboard : PlayerControl.Computer;
        var random = new TurboPascalRandom(0x12345678u + (uint)((computer ?? 1) - 1));
        var records = new BattleRecords(Enumerable.Range(1, count).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), control, computer, i)
            {
                Computer = computer is { } kind ? Intelligence.Create((ComputerKind)kind, i, random) : null,
            }));
        RoundGame.InitializeRecords(records);
        _game = RoundGame.Prepare(records, new PlayfieldOptions(count, Wind: 0), random);
        var playfield = new PlayfieldScreen(Fonts, _game.Field, _game.Wind, _game.Players.Select(p => p.Name).ToArray());
        foreach (var tank in weapon is null ? [] : _game.Players.Select(p => p.Tank))
        {
            Array.Clear(tank.Stock);
            tank.Stock[weapon!.Value] = 1000;
            tank.Weapon = weapon.Value;
        }

        var view = new PlayfieldTurnView(playfield, Fonts, _game.Wind);
        var timing = ShotTiming.FromOptions(8, 5);
        _speaker = new SpeakerOutput(_device);
        _output = new Output(_speaker, playbackTones);
        var output = _frames = new FrameSpy(new FramePacedSoundOutput(_output, timing), timing);
        _screen = new PlayfieldRoundScreen(playfield, view, _game.Players, Enumerable.Repeat(control, count).ToList(),
            _game.Start, () => _held, new RoundSettings(10, _game.Wind.Value, 0, true, Sound: true, Output: output,
                Speeds: new SpeedOptions(8, 5, 8, 5)), random, timing, new TurnSettings(Sound: true, Delay: 8), _ => null)
        {
            TurnEnded = c =>
            {
                var left = _output.TurnEnded(c);
                if (left > TimeSpan.Zero)
                    _waited += StepMs;            // the screen asks once per update until nothing is left
                return left;
            },
        };
        _host = new ScreenHost(_screen);
        _loop = new PlaybackLoop(_host, () => _speaker, () => _screen.PlaybackPosition, () => false, () => _reset = true);
        _output.InPlayback = false;               // the pictures before the first turn have no sound
        Run(() => !_screen.PlayingBack);
    }

    /// <summary>
    /// One picture of the window as MonoGame makes it: the updates that are due, then sound and picture.
    /// <paramref name="stallMs"/>: the loop hangs that long before it.
    /// </summary>
    private void Refresh(double stallMs = 0)
    {
        _real += StepMs + stallMs;
        _behind += StepMs + stallMs;
        while (_behind >= StepMs - 1e-9)
        {
            _behind -= StepMs;
            var playingBack = _screen.PlayingBack;
            _reset = false;
            _loop.Update(TimeSpan.FromMilliseconds(StepMs), ScreenInput.None);
            if (!playingBack && _screen.PlayingBack)
            {
                _real += _computeMs;              // Core computed the shot within the update
                _behind += _computeMs;
            }

            if (_reset)
                _behind = 0;
        }

        _loop.Picture();
        _host.Draw(_surface);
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
        BeginTurn();
        var turnEnd = _real + 1000;
        Refresh(turnStallMs);
        Run(() => _real >= turnEnd);
        _game.Players[_screen.Round.ToMove - 1].Tank.Aim(angle, power);
        _held[Scancode.Space] = true;
        Run(() => _real > turnEnd + 60 || _screen.PlayingBack);
        Array.Clear(_held);
        Run(() => _screen.PlayingBack);

        var first = _real;
        var flight = FlightShown ? first : (double?)null;
        double? rings = null;
        for (var picture = 1; _screen.PlayingBack; picture++)
        {
            var before = _surface.Pixels.ToArray();
            Refresh(picture == 10 ? flightStallMs : 0);
            // A tick of the flight changes a few pixels, the first ring is a filled disc.
            if (rings is null && _surface.Pixels.ToArray().Zip(before).Count(p => p.First != p.Second) > 100)
                rings = _real;
            if (flight is null && FlightShown)
                flight = _real;
        }

        Assert.NotNull(flight);
        var onsets = _device.Onsets.Where(t => t >= first - 20).ToList();
        Assert.True(rings is not null && onsets.Count >= 2, $"rings at {rings}, sounds at {string.Join(' ', onsets)}");
        return new Shot(first, flight.Value, onsets[0], rings!.Value, onsets[1], _waited);
    }

    /// <summary>The siren of a CRI on a tank: its picture and the sound heard with it, real time in ms (#418).</summary>
    /// <param name="From">The picture is on screen (<see cref="PlayfieldRoundScreen.PlaybackPosition"/>).</param>
    /// <param name="To">The next one is on screen.</param>
    /// <param name="Still">The screen did not change in between.</param>
    /// <param name="Sounds">Sounds from the start of the picture on, parted by at least 25 ms of silence; the first may be the end of the firing tone.</param>
    /// <param name="Tone">Their samples that are not silent, with their times.</param>
    public sealed record Siren(double From, double To, bool Still, IReadOnlyList<(double From, double To)> Sounds,
        IReadOnlyList<(double Time, short Level)> Tone);

    /// <summary>The player to move fires with <paramref name="angle"/> and <paramref name="power"/>; null: no siren.</summary>
    public Siren? FireCri(int angle, int power)
    {
        BeginTurn();
        for (var i = 0; i < 60; i++)
            Refresh();
        _game.Players[_screen.Round.ToMove - 1].Tank.Aim(angle, power);
        _held[Scancode.Space] = true;
        for (var i = 0; i < 4; i++)
            Refresh();
        Array.Clear(_held);
        return ListenToSiren();
    }

    /// <summary>The sirens of the computers to the end of the round.</summary>
    public List<Siren> ComputerSirens()
    {
        var sirens = new List<Siren>();
        while (_host.IsRunning)
        {
            BeginTurn();
            if (ListenToSiren() is { } siren)
                sirens.Add(siren);
        }

        return sirens;
    }

    private Siren? ListenToSiren()
    {
        Run(() => _screen.PlayingBack || !_host.IsRunning);
        double? from = null, to = null;
        var still = true;
        var before = Array.Empty<byte>();
        Run(() =>
        {
            if (_frames.Siren is { } start && _screen.PlaybackPosition is { } now && to is null && now >= start)
            {
                if (now >= start + _frames.SirenHold)
                    to = _real;
                else if (from is not null)
                    still &= _surface.Pixels.SequenceEqual(before);
                from ??= _real;
                before = _surface.Pixels.ToArray();
            }

            return !_screen.PlayingBack || !_host.IsRunning;
        });
        if (from is null)
            return null;
        var tone = _device.Tone.Zip(_device.Levels).Where(t => t.First > from - 10 && t.First < from + 700).ToList();
        var sounds = new List<(double From, double To)>();
        foreach (var (time, _) in tone)
        {
            if (sounds.Count > 0 && time - sounds[^1].To <= 25)
                sounds[^1] = (sounds[^1].From, time);
            else
                sounds.Add((time, time));
        }

        return new Siren(from.Value, to ?? _real, still, sounds, tone);
    }

    /// <summary>Notes when the picture of the siren begins on the time line of the playback.</summary>
    private sealed class FrameSpy(IFrameSoundOutput inner, ShotTiming timing) : IFrameSoundOutput
    {
        private TimeSpan _time;
        private ShotFrame? _picture;
        private int? _delays;

        public TimeSpan? Siren { get; set; }

        public TimeSpan SirenHold { get; private set; }

        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Delay)
                _delays = (_delays ?? 0) + command.Value;
            inner.Play(command);
        }

        public void Pause(TimeSpan time) => inner.Pause(time);

        public void BeginPlayback()
        {
            (_time, _picture, _delays) = (TimeSpan.Zero, null, null);
            inner.BeginPlayback();
        }

        public void Frame(ShotFrame kind)
        {
            _time += timing.Hold(_picture, _delays) + ShotTiming.Before(kind);
            (_picture, _delays) = (kind, null);
            if (kind.Kind == ShotFrameKind.Siren)
                (Siren, SirenHold) = (_time, timing.Hold(kind));
            inner.Frame(kind);
        }

        public void EndPlayback() => inner.EndPlayback();
    }

    /// <summary>
    /// The keyboard player to move turns the barrel for a while and fires <paramref name="pause"/> pictures after letting go
    /// of the key.
    /// </summary>
    public Turn SteerAndFire(int extra, int pause)
    {
        BeginTurn();
        for (var i = 0; i < 60; i++)
            Refresh();
        _held[Scancode.Left] = true;
        for (var i = 0; i < 26 + extra; i++)
            Refresh();
        _held[Scancode.Left] = false;
        for (var i = 0; i < pause; i++)
            Refresh();
        _held[Scancode.Space] = true;
        for (var i = 0; i < 4; i++)
            Refresh();
        Array.Clear(_held);
        return EndTurn();
    }

    /// <summary>
    /// The keyboard player to move aims with <paramref name="key"/> for a second: the tones of the steps as the device plays
    /// them, their first samples (ms) and all their samples.
    /// </summary>
    public List<(double Start, List<short> Samples)> Steer(int key, int angle, int power)
    {
        BeginTurn();
        _game.Players[_screen.Round.ToMove - 1].Tank.Aim(angle, power);
        _held[key] = true;
        for (var i = 0; i < 60; i++)
            Refresh();
        _held[key] = false;
        for (var i = 0; i < 20; i++)
            Refresh();
        var tones = new List<(double Start, List<short> Samples)>();
        var last = double.NegativeInfinity;
        foreach (var (time, level) in _device.Tone.Zip(_device.Levels))
        {
            if (time - last > 1)
                tones.Add((time, []));
            tones[^1].Samples.Add(level);
            last = time;
        }

        return tones;
    }

    /// <summary>
    /// The picture on screen has the mark of a shell: a pixel in the row below the field (O4:11EE–128A), which is black else.
    /// The laser makes none.
    /// </summary>
    private bool FlightShown => _surface.Pixels.AsSpan(191 * _surface.Width + 12, 297).ContainsAnyExcept((byte)0);

    private void BeginTurn()
    {
        _output.InPlayback = false;
        _output.TurnTone = 0;
        _frames.Siren = null;
        _device.Tone.Clear();
        _device.Levels.Clear();
        _waited = 0;
    }

    /// <summary>Runs on to the end of the playback after the turn.</summary>
    private Turn EndTurn()
    {
        Run(() => _screen.PlayingBack || !_host.IsRunning);
        var first = _real;
        double? flight = null;
        Run(() =>
        {
            if (flight is null && _screen.PlayingBack && FlightShown)
                flight = _real;
            return !_screen.PlayingBack || !_host.IsRunning;
        });
        var given = _output.TurnTone;
        double? launch = _device.Tone.Count > given ? _device.Tone[given] : null;
        return new Turn(given, _device.Tone.Count, _waited, launch - first, launch - flight);
    }

    /// <summary>One turn and its shot.</summary>
    /// <param name="Given">Tone the turn gave out, samples.</param>
    /// <param name="Played">Tone the device got until the end of the playback, samples (without tones of the playback that of the turn).</param>
    /// <param name="WaitedMs">Time the shot waited for the last tone of the turn.</param>
    /// <param name="StartOffset">
    /// First sample heard after the tone of the turn less the first picture of the playback, ms; null if there is none.
    /// </param>
    /// <param name="LaunchOffset">The same less the first picture with the shell in flight; null without one (laser).</param>
    public sealed record Turn(int Given, int Played, double WaitedMs, double? StartOffset, double? LaunchOffset);

    /// <summary>Plays the round of the computers to its end.</summary>
    public List<Turn> ComputerRound()
    {
        var turns = new List<Turn>();
        while (_host.IsRunning)
        {
            BeginTurn();
            turns.Add(EndTurn());
        }

        return turns;
    }
}
