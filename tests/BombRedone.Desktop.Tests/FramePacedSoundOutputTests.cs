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
/// <see cref="PlayfieldRoundScreen"/> does (one hold of <see cref="ShotTiming"/> per frame, a frame more at turn start,
/// death start and round end); the sound time is the sum of the delays that reach the sound output.
/// </summary>
public sealed class FramePacedSoundOutputTests
{
    private const int Nuke = 4;
    private static readonly ShotTiming Timing = ShotTiming.FromOptions(8, 5);

    /// <summary>One entry of the shared log: a command for the speaker, or a frame of the playback with its hold.</summary>
    private sealed record Entry(SoundCommand? Command, ShotFrame? Frame = null, TimeSpan Hold = default, bool Death = false);

    private sealed class Sink(List<Entry> log) : ISoundOutput
    {
        public void Play(SoundCommand command) => log.Add(new Entry(command));
    }

    /// <summary>Passes everything on and notes the frames the sound output gets (#404, P3-3).</summary>
    private sealed class FrameSpy(IFrameSoundOutput inner, List<ShotFrame> frames) : IFrameSoundOutput
    {
        public void Play(SoundCommand command) => inner.Play(command);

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
        for (var i = 0; i < log.Count; i++)
        {
            times[i] = (sound, picture);
            if (log[i].Command is { Kind: SoundCommandKind.Delay } d)
                sound += d.Value;
            if (log[i].Frame is not null)
                picture += log[i].Hold.TotalMilliseconds;
        }

        return times;
    }

    /// <summary>
    /// Player 1 fires a nuke straight up with power 50 (it flies up, falls back and kills him); the log holds the commands
    /// and frames from the shot on, as the desktop plays them (Effect on, ES 8, FS 5).
    /// </summary>
    private static List<Entry> PlaySuicide(int latencyMs = 0) => PlaySuicide(latencyMs, []);

    /// <param name="reported">The frames the sound output got from Core, in order.</param>
    private static List<Entry> PlaySuicide(int latencyMs, List<ShotFrame> reported)
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        foreach (var r in records.InOrder)
            r.Account.SetStock(ItemKind.Weapon, Nuke, 5);
        var random = new TurboPascalRandom(0x12345678);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
        var log = new List<Entry>();
        var output = new FrameSpy(new FramePacedSoundOutput(new Sink(log), Timing, latencyMs), reported);
        var settings = new RoundSettings(10, game.Wind.Value, Crumble: 0, FallDown: true, Sound: true,
            Frame: kind => log.Add(new Entry(null, kind, Timing.Hold(kind))), Output: output,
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
                    log.Add(new Entry(null, ShotFrame.Flight, Timing.Tick));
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
                    log.Add(new Entry(null, ShotFrame.Palette, Timing.Explosion, Death: true));
                    break;
                case RoundPointKind.End or RoundPointKind.Exhausted:
                    log.Add(new Entry(null, ShotFrame.Flight, Timing.Tick));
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
        var explosion = log.FindIndex(e => e.Frame == ShotFrame.Explosion);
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
        Assert.Equal(times[explosion].Picture, times[ring].Sound);
    }

    [Fact]
    public void Tone_of_an_exploding_tank_sets_in_with_its_death_picture()
    {
        var reported = new List<ShotFrame>();
        var log = PlaySuicide(0, reported);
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

        Assert.Equal(times[death].Picture, times[death].Sound);
        Assert.True(times[tone].Sound >= times[death].Picture, $"tone {times[tone].Sound} ms, picture {times[death].Picture} ms");
    }

    [Fact]
    public void Each_frame_waits_for_the_holds_before_it_but_sound_is_never_cut()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing, 0);
        output.Play(SoundCommand.Delay(30));      // a turn: live, not part of the playback
        output.BeginPlayback();
        output.Play(SoundCommand.Sound(1000));
        output.Play(SoundCommand.Delay(20));      // firing tone before the first picture: sound 20 ms
        output.Frame(ShotFrame.Flight);           // picture 0
        output.Frame(ShotFrame.Flight);           // picture 15: the sound is still ahead
        output.Frame(ShotFrame.Palette);          // picture 30: 10 ms to wait
        output.Play(SoundCommand.Delay(8));       // sound 38
        output.Frame(ShotFrame.Fall);             // picture 38
        output.Play(SoundCommand.Delay(7));       // sound 45, longer than the hold of 5
        output.Frame(ShotFrame.Crater);           // picture 43: nothing to wait
        output.Play(SoundCommand.Delay(4));       // sound 49
        output.EndPlayback();                     // the crater keeps its 15 ms: picture 58, 9 ms to wait
        output.Play(SoundCommand.NoSound);
        output.Play(SoundCommand.Delay(5));       // the next turn
        output.Frame(ShotFrame.Flight);           // outside a playback: nothing
        output.EndPlayback();

        Assert.Equal(["D30", "S1000", "D20", "D10", "D8", "D7", "D4", "D9", "N", "D5"],
            log.Select(e => e.Command.ToString()));
    }

    [Fact]
    public void Tone_changes_after_the_last_delay_wait_for_the_next_picture()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing, 0);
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

    [Fact]
    public void A_playback_starts_its_sound_by_the_latency_of_the_pictures_late()
    {
        var log = new List<Entry>();
        var output = new FramePacedSoundOutput(new Sink(log), Timing, 30);
        output.Play(SoundCommand.Sound(500));     // live, before the playback: not delayed
        output.Play(SoundCommand.NoSound);
        output.BeginPlayback();
        output.Play(SoundCommand.Sound(1000));
        output.Play(SoundCommand.Delay(20));
        output.Frame(ShotFrame.Flight);
        output.EndPlayback();                     // picture 15, sound 20: nothing to wait

        Assert.Equal(["S500", "N", "D30", "S1000", "D20"], log.Select(e => e.Command.ToString()));
    }

    /// <summary>
    /// #404: Explosion tone against the first red of the rings on the same machine and recording path (session 12, game
    /// bar; ton_zeit.py messen with the game area cut out, ton.md section 12.4). The remake 514c965 had the ring tone one
    /// tick before the ring picture and no latency; the measured offsets less that model give the desktop's own share,
    /// which with the model of now must land where the original is.
    /// </summary>
    // The test only pins the constant to the measured values it was chosen from; it proves no fidelity. The acceptance is
    // the Windows check with a new recording (ton.md section 12.4, at --rot 40 and 100).
    [Fact]
    public void Explosion_tone_follows_the_picture_as_in_the_original_of_session_12()
    {
        int[] original = [3, -6, 20];             // s12_01..03
        int[] remake = [-40, -36, -36];           // s12_04..06, 514c965
        const int modelThen = -15;                // ring tone one tick before the ring picture (before the hold, #404)

        var log = PlaySuicide(FramePacedSoundOutput.PictureLatencyMs);
        var times = Times(log);
        var explosion = log.FindIndex(e => e.Frame == ShotFrame.Explosion);
        var ring = log.FindIndex(log.FindLastIndex(explosion, e => e.Frame == ShotFrame.Flight),
            e => e.Command is { Kind: SoundCommandKind.Sound });
        var modelNow = times[ring].Sound - times[explosion].Picture;

        // The latency is the first delay of the playback (in the sound time of Times).
        Assert.Equal("D" + FramePacedSoundOutput.PictureLatencyMs, log.First(e => e.Command is not null).Command!.ToString());
        var expected = remake.Select(r => r - modelThen + modelNow).ToArray();
        Assert.All(expected, e => Assert.InRange(e, 0, 30));      // never before the picture, within the user's target
        Assert.InRange(expected.Average() - original.Average(), -10, 10);
    }
}
