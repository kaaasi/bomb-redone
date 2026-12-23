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
/// Issue #400 (spur ton-zeit): the explosion tone and the tone of an exploding tank must set in with their pictures, not
/// when Core computes the shot. Synthetic, no original data: a round of Core with the frames played back as
/// <see cref="PlayfieldRoundScreen"/> does (one hold of <see cref="ShotTiming"/> per frame, longer if the delays given out
/// with it are, a frame more at turn start, death start and round end); the sound time is the sum of the delays that reach the sound output.
/// </summary>
public sealed class FramePacedSoundOutputTests
{
    private const int Nuke = 4;
    private static readonly ShotTiming Timing = ShotTiming.FromOptions(8, 5);

    /// <summary>One entry of the shared log: a command for the speaker, a frame of the playback, or a delay of Core.</summary>
    private sealed record Entry(SoundCommand? Command, ShotFrame? Frame = null, bool Death = false, int? CoreDelay = null);

    private sealed class Sink(List<Entry> log) : ISoundOutput
    {
        public void Play(SoundCommand command) => log.Add(new Entry(command));
    }

    /// <summary>Passes everything on and notes the frames the sound output gets (#404, P3-3) and the delays of Core.</summary>
    private sealed class FrameSpy(IFrameSoundOutput inner, List<ShotFrame> frames, List<Entry> log) : IFrameSoundOutput
    {
        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Delay)
                log.Add(new Entry(null, CoreDelay: command.Value));
            inner.Play(command);
        }

        public void BeginPlayback() => inner.BeginPlayback();

        public void Frame(ShotFrame kind)
        {
            frames.Add(kind);
            inner.Frame(kind);
        }

        public void EndPlayback() => inner.EndPlayback();
    }

    /// <summary>Times in ms from the start of the shot's playback: when each entry is heard and when each frame is shown.</summary>
    private static (double Sound, double Picture)[] Times(IReadOnlyList<Entry> log)
    {
        var times = new (double, double)[log.Count];
        double sound = 0, picture = 0;
        ShotFrame? shown = null;
        int? delays = null;
        for (var i = 0; i < log.Count; i++)
        {
            if (log[i].Frame is { } next)
            {
                // The picture before stood that long (#420, #426).
                picture += (Timing.Hold(shown, delays) + ShotTiming.Before(next)).TotalMilliseconds;
                (shown, delays) = (log[i].Frame, null);
            }

            times[i] = (sound, picture);
            if (log[i].Command is { Kind: SoundCommandKind.Delay } d)
                sound += d.Value;
            if (log[i].CoreDelay is { } ms)
                delays = (delays ?? 0) + ms;
        }

        return times;
    }

    /// <summary>
    /// Player 1 fires a nuke straight up with power 50 (it flies up, falls back and kills him); the log holds the commands
    /// and frames from the shot on, as the desktop plays them (Effect on, ES 8, FS 5).
    /// </summary>
    private static List<Entry> PlaySuicide() => PlaySuicide([]);

    /// <param name="reported">The frames the sound output got from Core, in order.</param>
    private static List<Entry> PlaySuicide(List<ShotFrame> reported)
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        foreach (var r in records.InOrder)
            r.Account.SetStock(ItemKind.Weapon, Nuke, 5);
        var random = new TurboPascalRandom(0x12345678);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
        var log = new List<Entry>();
        var output = new FrameSpy(new FramePacedSoundOutput(new Sink(log), Timing), reported, log);
        var settings = new RoundSettings(10, game.Wind.Value, Crumble: 0, FallDown: true, Sound: true,
            Frame: kind => log.Add(new Entry(null, kind)), Output: output,
            Speeds: new SpeedOptions(8, 5, 8, 5));
        var session = new TurnSession(game.Field, game.Players, new TurnInput(), new TurnSettings(Sound: true));
        var round = new RoundPlay(game.Field, game.Players, session, settings, random, game.Start);
        var turns = 0;
        foreach (var point in round.Steps())
        {
            switch (point.Kind)
            {
                case RoundPointKind.TurnStart:
                    // PlayfieldRoundScreen.Advance: Capture(Flight), then the turn.
                    log.Add(new Entry(null, ShotFrame.Flight));
                    var player = game.Players[round.ToMove - 1];
                    player.Tank.Aim(90, 50);
                    player.Tank.Weapon = Nuke;
                    round.NextTurn = turns++ == 0 ? new TurnOutcome() : null;
                    break;
                case RoundPointKind.Turn:
                    log.Clear();                 // the playback of the shot starts after the turn
                    reported.Clear();
                    break;
                case RoundPointKind.DeathStart:
                    log.Add(new Entry(null, ShotFrame.Palette, Death: true));
                    break;
                case RoundPointKind.End or RoundPointKind.Exhausted:
                    log.Add(new Entry(null, ShotFrame.Flight));
                    break;
            }
        }

        return log;
    }

    [Fact]
    public void Ring_tone_is_held_to_the_ring_picture_as_part_of_the_output_path_offset()
    {
        var log = PlaySuicide();
        var times = Times(log);
        var explosion = log.FindIndex(e => e.Frame?.Kind == ShotFrameKind.Explosion);
        Assert.True(explosion > 0, "the shot explodes");
        var lastFlight = log.FindLastIndex(explosion, e => e.Frame == ShotFrame.Flight);
        Assert.True(lastFlight > 10, "the nuke flies over several ticks");

        // [ORIGINAL] O6:0305: Crt.Sound before the rings are drawn (in emulator time 9..19 ms before the ring picture).
        var ring = log.FindIndex(lastFlight, e => e.Command is { Kind: SoundCommandKind.Sound });
        Assert.InRange(ring, lastFlight + 1, explosion - 1);
        Assert.True(times[explosion].Picture >= 15 * 10, $"flight {times[explosion].Picture} ms");
        // #404 [APPROX]: the ring tones come with the drawing of the rings, before Core reports the ring picture; they are
        // held to that picture (the original's order is up to one tick earlier). This is part of the compensation of the
        // output path, measured over the game bar (explosion tone +3, -6, +20 ms after the first red in the original;
        // ton.md section 12.4), not original behaviour.
        Assert.InRange(times[explosion].Picture - times[ring].Sound, 0, 0.999);
    }

    [Fact]
    public void Tone_of_an_exploding_tank_sets_in_with_its_death_picture()
    {
        var reported = new List<ShotFrame>();
        var log = PlaySuicide(reported);
        var times = Times(log);
        var death = log.FindIndex(e => e.Death);
        Assert.True(death > 0, "the shooter dies");
        // #404 P3-3: the output gets every picture of the playback, the one the screen adds at the death start too (else
        // the death tone sounds one ES early); the frame at the round end follows the playback.
        var shown = log.Where(e => e.Frame is not null).Select(e => e.Frame!.Value).ToList();
        Assert.Equal(shown.Take(shown.Count - 1), reported);
        Assert.Equal(ShotFrame.Palette, reported[log.Take(death).Count(e => e.Frame is not null)]);
        var tone = log.FindIndex(death, e => e.Command is { Kind: SoundCommandKind.Sound });
        Assert.True(tone > death, "the death pictures sound");

        // The sound carries parts of a millisecond over to the next picture (#422).
        Assert.InRange(times[death].Picture - times[death].Sound, 0, 0.999);
        Assert.True(times[tone].Sound > times[death].Picture - 1, $"tone {times[tone].Sound} ms, picture {times[death].Picture} ms");
    }

    [Fact]
    public void Each_frame_waits_for_the_hold_before_it_and_for_its_delays()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing);
        output.Play(SoundCommand.Delay(30));      // a turn: live, not part of the playback
        output.BeginPlayback();
        output.Play(SoundCommand.Sound(1000));
        output.Play(SoundCommand.Delay(20));      // firing tone before the first picture: the turn's picture stands for it
        output.Frame(ShotFrame.Flight);           // 20: nothing to wait
        output.Frame(ShotFrame.Flight);           // 35: the hold of 15
        output.Frame(ShotFrame.Palette);          // 50: 15 again
        output.Play(SoundCommand.Delay(8));       // its hold
        output.Frame(ShotFrame.Fall);             // 58
        output.Play(SoundCommand.Delay(4));
        output.Play(SoundCommand.Delay(3));       // together 7: the picture stands for them, not for FS
        output.Frame(ShotFrame.Crater);           // 65: nothing to wait
        output.Play(SoundCommand.Delay(4));
        output.EndPlayback();                     // the delay decides, also shorter than the 15 ms of a tick (#422)
        output.Play(SoundCommand.NoSound);
        output.Play(SoundCommand.Delay(5));       // the next turn
        output.Frame(ShotFrame.Flight);           // outside a playback: nothing
        output.EndPlayback();

        Assert.Equal(["D30", "S1000", "D20", "D15", "D15", "D8", "D4", "D3", "D4", "N", "D5"],
            log.Select(e => e.Command.ToString()));
    }

    [Fact]
    public void Tone_changes_after_the_last_delay_wait_for_the_next_picture()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing);
        output.BeginPlayback();
        output.Frame(ShotFrame.Flight);           // picture 0
        output.Play(SoundCommand.Sound(700));     // ring tones drawn with the next picture (O6:0305)
        output.Play(SoundCommand.Sound(900));
        output.Frame(ShotFrame.Explosion);        // picture 15: the tones start here, not at 0
        output.Play(SoundCommand.Sound(400));
        output.Frame(ShotFrame.Palette);          // picture 30
        output.Play(SoundCommand.Delay(8));       // Delay(ES) while the palette step stands
        output.Play(SoundCommand.Sound(300));
        output.Frame(ShotFrame.Palette);          // picture 38: nothing to wait
        output.Play(SoundCommand.NoSound);
        output.EndPlayback();                     // picture 46

        Assert.Equal(["D15", "S700", "S900", "D15", "S400", "D8", "S300", "D8", "N"],
            log.Select(e => e.Command.ToString()));
    }

    /// <summary>#426, P3-3: Delay(0) ends the picture at once (O5:29A0), only without a delay it stands its usual hold.</summary>
    [Fact]
    public void A_delay_of_0_is_not_a_missing_delay()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing);
        output.BeginPlayback();
        output.Frame(ShotFrame.Palette);
        output.Play(SoundCommand.Delay(0));
        output.Play(SoundCommand.Sound(700));
        output.Frame(ShotFrame.Palette);          // no delay: ES
        output.Play(SoundCommand.Sound(900));
        output.EndPlayback();

        Assert.Equal(["D0", "S700", "D8", "S900"], log.Select(e => e.Command.ToString()));
    }

    /// <summary>
    /// #426: while the original computes the next picture the one before stands on; a tone it has ended stops before that, the
    /// tones of the next picture wait for it.
    /// </summary>
    [Fact]
    public void The_sound_waits_for_what_is_computed_before_a_picture()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing);
        output.BeginPlayback();
        output.Frame(ShotFrame.Flight);
        output.Play(SoundCommand.NoSound);        // O4:1303, end of the flight
        output.Play(SoundCommand.Sound(150));     // O6:140B
        output.Play(SoundCommand.NoSound);
        output.Frame(new ShotFrame(ShotFrameKind.Grains, 1000));
        output.EndPlayback();

        Assert.Equal(["D15", "N", "D300", "S150", "N", "D48"], log.Select(e => e.Command.ToString()));
    }

    /// <summary>#422: drawing times have parts of a millisecond; the sound carries them over instead of losing them.</summary>
    [Fact]
    public void Parts_of_a_millisecond_do_not_add_up()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing);
        var picture = new ShotFrame(ShotFrameKind.Palette, 10);         // 8 ms and 0.37 ms of computing
        output.BeginPlayback();
        for (var i = 0; i < 1000; i++)
        {
            output.Frame(picture);
            output.Play(SoundCommand.Delay(8));
        }

        output.EndPlayback();
        Assert.Equal(Timing.Hold(picture, 8).TotalMilliseconds * 1000, log.Sum(e => e.Command!.Value.Value), 1.0);
    }

    /// <summary>#411: the output starts the time line of the pictures before the first command of the playback.</summary>
    [Fact]
    public void A_playback_starts_the_time_line_of_the_pictures()
    {
        var output = new PlaybackSink();
        var paced = new FramePacedSoundOutput(output, Timing);
        paced.Play(SoundCommand.Sound(500));      // live, before the playback
        paced.Play(SoundCommand.NoSound);
        paced.BeginPlayback();
        paced.Play(SoundCommand.Sound(1000));
        paced.Play(SoundCommand.Delay(20));
        paced.Frame(ShotFrame.Flight);
        paced.EndPlayback();                      // the picture starts after the tone and keeps its hold

        Assert.Equal(["S500", "N", "start", "S1000", "D20", "D15"], output.Log);
    }

    private sealed class PlaybackSink : IPlaybackSoundOutput
    {
        public List<string> Log { get; } = [];

        /// <summary>Tones with a time of their own.</summary>
        public List<(SoundCommand Command, TimeSpan Time)> Timed { get; } = [];

        public void Play(SoundCommand command) => Log.Add(command.ToString());

        public void Play(SoundCommand command, TimeSpan time) => Timed.Add((command, time));

        /// <summary>Runs of tones that share a time.</summary>
        public List<(IReadOnlyList<SoundCommand> Tones, TimeSpan? Gate, TimeSpan Time)> Runs { get; } = [];

        public void Play(IReadOnlyList<SoundCommand> tones, TimeSpan? gate, TimeSpan time, double growth = 0) => Runs.Add((tones, gate, time));

        public void StartPlayback() => Log.Add("start");

        public TimeSpan TurnEnded(PlayerControl control) => TimeSpan.Zero;
    }

    /// <summary>
    /// #428: the flight tone ends with the impact (NoSound in Core). The first picture of a motion is the screen before it, so
    /// the tone is off before the original spends time on the motion, not one picture later.
    /// </summary>
    [Fact]
    public void A_motion_without_sound_starts_silent()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing);
        output.BeginPlayback();
        output.Frame(ShotFrame.Flight);
        output.Play(SoundCommand.Sound(700));
        output.Play(SoundCommand.NoSound);
        output.Frame(new ShotFrame(ShotFrameKind.LandslideStep));
        output.Frame(new ShotFrame(ShotFrameKind.LandslideStep, 51_000));
        output.Frame(new ShotFrame(ShotFrameKind.Landslide, 30_000));
        output.EndPlayback();

        Assert.Equal([SoundCommand.Delay(15), SoundCommand.Sound(700), SoundCommand.NoSound, SoundCommand.Delay(17), SoundCommand.Delay(10)],
            log.Select(e => e.Command!.Value));
    }

    /// <summary>
    /// #418: the tones of the siren share the hold of its picture; what follows waits neither longer nor shorter. An output that
    /// knows no such tones gets the time as a delay.
    /// </summary>
    [Fact]
    public void The_tones_of_the_siren_fill_its_picture()
    {
        static void Play(FramePacedSoundOutput output)
        {
            output.BeginPlayback();
            output.Frame(ShotFrame.Flight);
            output.Frame(new ShotFrame(ShotFrameKind.Siren, 58002));
            for (var i = 0; i < 58002; i++)
                output.Play(SoundCommand.Sound(1000 + i % 29001));
            output.Play(SoundCommand.NoSound);
            output.Frame(ShotFrame.Flight);
            output.Play(SoundCommand.Sound(700));
            output.EndPlayback();
        }

        var sink = new PlaybackSink();
        Play(new FramePacedSoundOutput(sink, Timing));
        Assert.Equal(["start", "D15", "N", "D15", "S700"], sink.Log);
        Assert.Equal(58002, sink.Timed.Count);
        Assert.Equal(522, sink.Timed.Sum(t => t.Time.TotalMilliseconds), 0.001);
        Assert.All(sink.Timed, t => Assert.InRange(t.Time.TotalMicroseconds, 8.9, 9.1));

        var log = new List<Entry>();
        Play(new FramePacedSoundOutput(new Sink(log), Timing));
        Assert.Equal(15 + 522 + 15, log.Where(e => e.Command!.Value.Kind == SoundCommandKind.Delay).Sum(e => e.Command!.Value.Value));
    }

    /// <summary>
    /// #437: the tones given out for the grains, particles and splinters of a picture share its hold; what follows waits neither
    /// longer nor shorter than with an output that knows no such tones. A tone without a grain (before them) takes no time.
    /// </summary>
    [Theory]
    [InlineData(ShotFrameKind.Wave, 300, 21, true)]
    [InlineData(ShotFrameKind.Particles, 300, 21, true)]
    [InlineData(ShotFrameKind.Fountain, 200, 64, false)]
    [InlineData(ShotFrameKind.Grains, 2776, 134, false)]
    [InlineData(ShotFrameKind.Splinters, 11, 5, false)]
    public void The_tones_of_the_grains_fill_their_picture(ShotFrameKind kind, int size, int ms, bool clicks)
    {
        void Play(FramePacedSoundOutput output)
        {
            output.BeginPlayback();
            output.Frame(ShotFrame.Flight);
            output.Play(SoundCommand.Sound(50));
            for (var i = 0; i < size; i++)
            {
                output.Play(SoundCommand.Sound(100 + i));
                if (clicks)
                    output.Play(SoundCommand.NoSound);
            }

            output.Play(SoundCommand.NoSound);
            output.Frame(new ShotFrame(kind, size));
            output.Frame(ShotFrame.Flight);
            output.Play(SoundCommand.Sound(700));
            output.EndPlayback();
        }

        static int Waited(IEnumerable<string> log) => log.Where(c => c[0] == 'D').Sum(c => int.Parse(c[1..]));

        var sink = new PlaybackSink();
        Play(new FramePacedSoundOutput(sink, Timing));
        var (tones, gate, time) = Assert.Single(sink.Runs);
        Assert.Equal(Enumerable.Range(100, size), tones.Select(t => (int)t.Value));
        Assert.Equal(ms, time.TotalMilliseconds);
        Assert.Equal(clicks ? TimeSpan.FromMicroseconds(7) : null, gate);
        Assert.Equal("S50", sink.Log[^4]);       // before the run, N, the wait for the next picture and S700 after it

        var log = new List<Entry>();
        Play(new FramePacedSoundOutput(new Sink(log), Timing));
        Assert.Equal(Waited(log.Select(e => e.Command!.Value.ToString())), ms + Waited(sink.Log.Where(c => c != "start")));
    }

    /// <summary>With the sound off Core gives out no tones: the picture stands in silence as before.</summary>
    [Fact]
    public void Without_sound_the_picture_of_the_grains_is_silent()
    {
        var sink = new PlaybackSink();
        var output = new FramePacedSoundOutput(sink, Timing);
        output.BeginPlayback();
        output.Play(SoundCommand.NoSound);
        output.Frame(new ShotFrame(ShotFrameKind.Fountain, 100));
        output.EndPlayback();

        Assert.Empty(sink.Runs);
        Assert.Equal(["start", "N", "D32"], sink.Log);
    }
}
