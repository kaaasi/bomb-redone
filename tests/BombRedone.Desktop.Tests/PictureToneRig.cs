using BombRedone.Audio;
using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// One shot of a round of two keyboard players with its deaths, as the desktop plays it: Core, <see cref="FramePacedSoundOutput"/>
/// and <see cref="SpeakerSynth"/> without a device; the samples and the pictures on one time line (#437).
/// </summary>
internal static class PictureToneRig
{
    public const double Rate = SampleQueue.SampleRate / 1000.0;

    private static readonly ShotTiming Timing = ShotTiming.FromOptions(8, 5);

    /// <param name="From">When the picture comes on, ms since the start of the playback.</param>
    /// <param name="To">When it is over; the time the original computes before the next picture is not in it.</param>
    public sealed record Picture(ShotFrame Frame, double From, double To);

    /// <param name="Choice">The death picture that ran (Random(7)), -1: nobody died.</param>
    /// <param name="Tones">Crt.Sound commands Core gave out.</param>
    public sealed record Result(short[] Samples, IReadOnlyList<Picture> Pictures, int Choice, int Tones)
    {
        /// <summary>The pictures of one kind.</summary>
        public List<Picture> Of(params ShotFrameKind[] kinds) => [.. Pictures.Where(p => kinds.Contains(p.Frame.Kind))];

        /// <summary>The samples heard while <paramref name="picture"/> stands.</summary>
        public ReadOnlySpan<short> During(Picture picture) => Between(picture.From, picture.To);

        public ReadOnlySpan<short> Between(double from, double to)
        {
            var start = Math.Clamp((int)(from * Rate), 0, Samples.Length);
            return Samples.AsSpan(start, Math.Clamp((int)(to * Rate), start, Samples.Length) - start);
        }
    }

    private sealed class Output : IFrameSoundOutput
    {
        private readonly FramePacedSoundOutput _paced;
        private readonly Synth _synth = new();
        private double _now;
        private ShotFrame? _shown;
        private double _from;
        private int? _delays;

        public Output() => _paced = new FramePacedSoundOutput(_synth, Timing);

        public List<short> Samples => _synth.Samples;

        public List<Picture> Pictures { get; } = [];

        public int Tones { get; private set; }

        public void Restart()
        {
            _synth.Samples.Clear();
            Pictures.Clear();
            Tones = 0;
            _now = 0;
            _shown = null;
            _paced.BeginPlayback();
        }

        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Sound)
                Tones++;
            else if (command.Kind == SoundCommandKind.Delay)
                _delays = (_delays ?? 0) + command.Value;
            _paced.Play(command);
        }

        public void BeginPlayback()
        {
        }

        public void Frame(ShotFrame kind)
        {
            Close();
            _now += ShotTiming.Before(kind).TotalMilliseconds;
            (_shown, _from, _delays) = (kind, _now, null);
            _paced.Frame(kind);
        }

        public void EndPlayback()
        {
            Close();
            _shown = null;
            _paced.EndPlayback();
        }

        private void Close()
        {
            _now += Timing.Hold(_shown, _delays).TotalMilliseconds;
            _delays = null;
            if (_shown is { } shown)
                Pictures.Add(new Picture(shown, _from, _now));
        }
    }

    private sealed class Synth : IPlaybackSoundOutput
    {
        private readonly SpeakerSynth _synth = new(SampleQueue.SampleRate);

        public List<short> Samples { get; } = [];

        public void Play(SoundCommand command) => _synth.Apply(command, Samples);

        public void Play(SoundCommand command, TimeSpan time) => _synth.Apply(command, time, Samples);

        public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0) =>
            _synth.Apply(tones, gate, time, Samples, growth);

        public void StartPlayback()
        {
        }

        public TimeSpan TurnEnded(PlayerControl control) => TimeSpan.Zero;
    }

    /// <summary>Player 1 fires <paramref name="weapon"/> with <paramref name="angle"/> and <paramref name="power"/>.</summary>
    public static Result Fire(uint seed, int weapon, int angle, int power, bool sound = true, bool fly = false)
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        foreach (var r in records.InOrder)
            r.Account.SetStock(ItemKind.Weapon, weapon, 5);
        var random = new TurboPascalRandom(seed);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
        var output = new Output();
        var settings = new RoundSettings(10, game.Wind.Value, Crumble: 0, FallDown: true, Sound: sound, Output: output,
            FlySound: fly, Speeds: new SpeedOptions(8, 5, 8, 5), Frame: _ => { });
        var session = new TurnSession(game.Field, game.Players, new TurnInput(), new TurnSettings(Sound: sound));
        var round = new RoundPlay(game.Field, game.Players, session, settings, random, game.Start);
        var choice = -1;
        var turns = 0;
        foreach (var point in round.Steps())
        {
            switch (point.Kind)
            {
                case RoundPointKind.TurnStart when turns++ == 0:
                    var tank = game.Players[round.ToMove - 1].Tank;
                    tank.Aim(angle, power);
                    tank.Weapon = weapon;
                    round.NextTurn = new TurnOutcome();
                    break;
                case RoundPointKind.TurnStart:
                    round.NextTurn = null;
                    break;
                case RoundPointKind.Turn when turns == 1:
                    output.Restart();
                    break;
                case RoundPointKind.Death when choice < 0:
                    choice = point.Choice;
                    break;
            }

            if (turns > 1 || point.Kind is RoundPointKind.End or RoundPointKind.Exhausted)
                break;
        }

        output.EndPlayback();
        return new Result([.. output.Samples], output.Pictures, choice, output.Tones);
    }

    /// <summary>The lightning O6:14C5 in a round of two players.</summary>
    public static Result Lightning(uint seed, bool sound = true)
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        var random = new TurboPascalRandom(seed);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
        var output = new Output();
        output.Restart();
        Core.Round.Lightning.Run(game.Field, PlayfieldTank.CreateRecordZero(), new RoundSettings(10, game.Wind.Value, Crumble: 0,
            FallDown: true, Sound: sound, Output: output, Speeds: new SpeedOptions(8, 5, 8, 5), Frame: output.Frame), random);
        output.EndPlayback();
        return new Result([.. output.Samples], output.Pictures, -1, output.Tones);
    }

    /// <summary>The first <paramref name="count"/> suicides with a nuke whose death picture is <paramref name="choice"/>.</summary>
    public static IEnumerable<Result> Deaths(int choice, int count, bool sound = true) =>
        Enumerable.Range(1, 400).Select(s => Fire((uint)(7919 * s), 4, 90, 50, sound)).Where(r => r.Choice == choice).Take(count);
}
