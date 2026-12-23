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

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Issue #422 (spur bild-tempo): pictures between two turns stand as long as in the original. Expected values from
/// docs/analyse/ton.md section 12.7: Crt.Delay of the disassembly plus the instructions the original code runs in the probe
/// (3000 per millisecond, the reference cycles=fixed 3000), for the options ES 8, LS 5; checked there against the DOSBox
/// recordings. Synthetic, no original data. The flight (15 ms per picture, A136) is not part of it.
/// </summary>
public sealed class ShotDurationTests
{
    private static readonly ShotTiming Timing = ShotTiming.FromOptions(8, 5);

    /// <summary>Collects the pictures with their delays like <see cref="PlayfieldRoundScreen"/>.</summary>
    private sealed class Film : ISoundOutput
    {
        public List<(ShotFrame Frame, int? Delay)> Pictures { get; } = [];

        public void Frame(ShotFrame frame) => Pictures.Add((frame, null));

        public int Tones { get; private set; }

        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Sound)
                Tones++;
            if (command.Kind == SoundCommandKind.Delay && Pictures.Count > 0)
                Pictures[^1] = Pictures[^1] with { Delay = (Pictures[^1].Delay ?? 0) + command.Value };
        }

        /// <summary>How long picture <paramref name="i"/> stands: its hold and the time before the next one is drawn.</summary>
        public double Stand(int i) => (Timing.Hold(Pictures[i].Frame, Pictures[i].Delay)
            + (i + 1 < Pictures.Count ? ShotTiming.Before(Pictures[i + 1].Frame) : TimeSpan.Zero)).TotalMilliseconds;

        public double Time(Func<ShotFrame, bool> which) =>
            Enumerable.Range(0, Pictures.Count).Where(i => which(Pictures[i].Frame)).Sum(Stand);
    }

    /// <summary>The field of the probe (feld_schuss.py case A): seed 12345678, two tanks, background None.</summary>
    private static (Core.Playfield.Playfield Field, int Wind, StartPlayer Start, TurboPascalRandom Random) Field()
    {
        var random = new TurboPascalRandom(0x12345678);
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, 0, 0, 0xFFFF, 2, false), random);
        var wind = Wind.Choose(2, random);
        var start = StartPlayer.Choose(new int[2], [true, true], random);
        return (field, wind.Value, start, random);
    }

    /// <param name="crumble">Not 0: the tanks and the landslide after the shot too (O4:49CB).</param>
    private static Film Fire(int weapon, int angle, int power, int crumble = 0, bool sound = true)
    {
        var (field, wind, _, random) = Field();
        var shooter = field.Tanks[0];
        shooter.Aim(angle, power);
        shooter.Weapon = weapon;
        shooter.Stock[weapon] = 1000;
        var film = new Film();
        WeaponShot.Fire(field, shooter, new ShotSettings(10, wind, Sound: sound, Frame: film.Frame, Crumble: 75, Output: film),
            random, MirvPattern.Random, MirvDetonation.Impact);
        AfterShot.Run(field, crumble, false, random, film.Frame, film);
        return film;
    }

    private static bool IsLandslide(ShotFrame f) => f.Kind is ShotFrameKind.Landslide or ShotFrameKind.LandslideStep;

    /// <summary>
    /// The round of the probe (tod.py, ton.py cases 35–41): player 2 kills player 1 with a Baby Missile, RandSeed is set at the
    /// death so that Random(7) chooses the picture; the pictures from the death on.
    /// </summary>
    private static Film Death(uint seed)
    {
        var (field, wind, start, random) = Field();
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        typeof(PlayfieldTank).GetProperty(nameof(PlayfieldTank.Energy))!.SetValue(players[0].Tank, 5);
        var film = new Film();
        var settings = new RoundSettings(10, wind, 75, true, Sound: true, Frame: film.Frame, Output: film);
        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(Sound: true));
        var round = new RoundPlay(field, players, session, settings, random, start);
        foreach (var point in round.Play(p =>
        {
            p.Tank.Aim(45, 230);
            p.Tank.Weapon = 1;
            return new TurnOutcome();
        }))
        {
            if (point.Kind != RoundPointKind.DeathStart)
                continue;
            random.SetSeed(seed);
            film.Pictures.Clear();
        }

        return film;
    }

    private static bool IsExplosion(ShotFrame f) =>
        f.Kind is ShotFrameKind.Explosion or ShotFrameKind.Palette or ShotFrameKind.Crater;

    /// <summary>Rings, palette runs and crater of an explosion (O6:0265–058C) in the middle of the field.</summary>
    [Theory]
    [InlineData(1, 264, 291)]                     // radius 10; recordings s11_01–04: 285–300 ms
    [InlineData(2, 384, 438)]                     // radius 15
    [InlineData(3, 744, 932)]                     // radius 30; recordings s7_38, s7_46: 970–985 ms
    [InlineData(4, 1464, 2163)]                   // radius 60
    public void An_explosion_lasts_as_long_as_in_the_original(int weapon, int delays, int original)
    {
        var film = Fire(weapon, 45, 200);

        Assert.Equal(delays, film.Pictures.Where(p => IsExplosion(p.Frame)).Sum(p => p.Delay ?? 0));
        Assert.InRange(film.Time(IsExplosion), original * 0.97, original * 1.03);
    }

    /// <summary>
    /// The explosions of the MIRV run with ES div 5 (O4:13DB), 1 ms per step; five of them last 102–117 ms each in the probe,
    /// 544 ms together (tone of the last one in the recording s7_04: 92 ms).
    /// </summary>
    [Fact]
    public void The_explosions_of_the_mirv_are_short()
    {
        var film = Fire(7, 45, 262);

        Assert.Equal(5 * 48, film.Pictures.Where(p => IsExplosion(p.Frame)).Sum(p => p.Delay ?? 0));
        Assert.InRange(film.Time(IsExplosion), 544 * 0.9, 544 * 1.1);
    }

    /// <summary>
    /// Laser through the terrain (O4:3426, angle 3, power 500). Charge: 500 steps with Delay(LS div k), 1600 ms (recording
    /// s5_122: 1.61 s), the last one also with the firing tone of 201 ms. Beam: 270 steps with Delay(LS), probe 1636 ms with
    /// its computing time. Then the beam stands black until it is taken back (107 ms; recording 100 ms; #426, P3-1).
    /// </summary>
    [Fact]
    public void The_laser_charges_and_burns_as_long_as_in_the_original()
    {
        var film = Fire(5, 3, 500);

        Assert.Equal(500, film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Palette));
        // 1612 ms in the probe with the computing time, recording 1.61–1.63 s
        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Palette), 1610 + 201, 1630 + 201);
        Assert.Equal(270, film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Beam));
        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Beam), 1636 * 0.95, 1636 * 1.05);
        Assert.Equal(107, film.Time(f => f.Kind == ShotFrameKind.BeamOut), 0.5);
    }

    /// <summary>Laser on a tank without shield (angle 4): 34 hits with 15 sparks, each shown for Delay(LS) (O4:3F46).</summary>
    [Fact]
    public void The_sparks_of_the_laser_on_a_tank_stand_for_the_laser_speed()
    {
        var film = Fire(5, 4, 500);

        Assert.Equal(304 + 34 * 15, film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Beam));
        // 814 delays of 5 ms and 231 ms of computing in the probe
        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Beam), 4301 * 0.95, 4301 * 1.05);
    }

    /// <summary>
    /// Death pictures 0 and 2 (O5:001F, O5:1BDE): bursts drawn and taken back, the 15 rings around the tank, the fade without
    /// a delay and the clean-up, each with its delays and computing time in the probe.
    /// </summary>
    [Theory]
    [InlineData(0x1004, 173, 1502, 255)]
    [InlineData(0x3000, 341, 2999, 255)]
    public void The_rings_of_a_death_last_as_long_as_in_the_original(uint seed, int rings, int ringTime, int cleanup)
    {
        var film = Death(seed);

        Assert.Equal(rings, film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Ring));
        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Ring), ringTime * 0.97, ringTime * 1.03);
        // The last step of the fade is a black disc; it stands while the rings are taken back (43–57 ms in the recordings
        // s11_04, s7_75), at least two pictures at 60 Hz (#426, P3-1).
        var last = film.Pictures.FindLastIndex(p => p.Frame.Kind == ShotFrameKind.Fade);
        Assert.InRange(film.Stand(last), 2000.0 / 60, 57);
        Assert.InRange(film.Time(f => f.Kind is ShotFrameKind.Fade or ShotFrameKind.RingsOut), 8 + cleanup * 0.95, 8 + cleanup * 1.05);
    }

    /// <summary>
    /// The CRI burns (O6:084E–0E47): no Crt.Delay, only computing time. Probe ton.py cases 6, 8, 9, 10; the recordings s5_42,
    /// 44, 46, 48 (other rounds) give 0.22–0.30 ms per pixel taken, the probe 0.22–0.28.
    /// </summary>
    [Theory]
    [InlineData(6, 443)]
    [InlineData(8, 2690)]
    [InlineData(9, 1351)]
    [InlineData(10, 3006)]
    public void The_cri_burns_as_long_as_in_the_original(int weapon, int original)
    {
        var film = Fire(weapon, 45, 262);

        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Cri), original * 0.95, original * 1.05);
    }

    /// <summary>
    /// #418: the siren of a CRI on a tank (O6:0905–0931) has no Crt.Delay, but its 58,002 tones hold the program for 522 ms
    /// (recordings s16_01–03, s16_05). Without "Effect" (O6:08F8) there is neither tone nor time.
    /// </summary>
    [Theory]
    [InlineData(6)]
    [InlineData(8)]
    [InlineData(9)]
    [InlineData(10)]
    public void The_siren_of_the_cri_holds_the_picture(int weapon)
    {
        var film = Fire(weapon, 90, 50);

        var siren = Assert.Single(Enumerable.Range(0, film.Pictures.Count), i => film.Pictures[i].Frame.Kind == ShotFrameKind.Siren);
        Assert.Equal(522, film.Stand(siren), 0.5);
        Assert.Equal(13 + 58002, film.Tones);

        var silent = Fire(weapon, 90, 50, sound: false);
        Assert.Equal(0, silent.Tones);
        Assert.DoesNotContain(silent.Pictures, p => p.Frame.Kind == ShotFrameKind.Siren);
        Assert.Equal(film.Pictures.Count(p => p.Frame.Kind != ShotFrameKind.Siren), silent.Pictures.Count);
    }

    /// <summary>Splinters of the death pictures 0 (one after another) and 2 (all at once), from the first tone to the bursts.</summary>
    [Theory]
    [InlineData(0x1004, 263)]
    [InlineData(0x3000, 292)]
    public void The_splinters_of_a_death_fly_as_long_as_in_the_original(uint seed, int original) =>
        Assert.InRange(Death(seed).Time(f => f.Kind == ShotFrameKind.Splinters), original * 0.95, original * 1.05);

    /// <summary>
    /// Death pictures 1, 3 (particles, sparks: O5:0DA0) and 4 (earth fountain: O5:2662) have no Crt.Delay. Whole picture in the
    /// probe up to the last search; in the recordings the same rhythm of bursts up to 130 ms and pauses up to 585 ms
    /// (s5_111, s7_65, s7_46, s8_77).
    /// </summary>
    [Theory]
    [InlineData(0x2006, 2840)]                      // picture 1
    [InlineData(0x4007, 2721)]                      // picture 3
    [InlineData(0x5006, 1911)]                      // picture 4
    public void The_particles_of_a_death_last_as_long_as_in_the_original(uint seed, int original)
    {
        var film = Death(seed);

        var time = film.Time(f => f.Kind is ShotFrameKind.Wave or ShotFrameKind.Particles or ShotFrameKind.Fountain
            or ShotFrameKind.Cleanup or ShotFrameKind.Wipe or ShotFrameKind.WaveOut);
        if (film.Pictures.Find(p => p.Frame.Kind == ShotFrameKind.Wave).Frame is { Size: > 0 } wave)
            time += ShotTiming.Before(wave).TotalMilliseconds;    // the first one computed while the picture before stands
        Assert.InRange(time, original * 0.95, original * 1.05);
    }

    /// <summary>
    /// #430: the sparks of death picture 3 stay on screen until the search U431:0594 reaches them (<see cref="ShotFrameKind.Wipe"/>),
    /// the particles of picture 1 are gone before it (<see cref="ShotFrameKind.Cleanup"/>): the last sparks stand 107 ms longer.
    /// </summary>
    [Fact]
    public void The_last_sparks_stand_while_the_screen_is_searched()
    {
        var film = Death(0x4007);

        Assert.DoesNotContain(film.Pictures, p => p.Frame.Kind == ShotFrameKind.Cleanup);
        var wipe = film.Pictures.FindIndex(p => p.Frame.Kind == ShotFrameKind.Wipe);
        Assert.Equal(new ShotFrame(ShotFrameKind.Wipe, 1), film.Pictures[wipe].Frame);
        var last = film.Pictures[wipe - 1].Frame;
        Assert.Equal(ShotFrameKind.Particles, last.Kind);
        Assert.Equal(0.07 * last.Size + 107, film.Stand(wipe - 1), 0.01);
        Assert.Equal(0, Timing.Hold(film.Pictures[wipe].Frame, film.Pictures[wipe].Delay).TotalMilliseconds);
    }

    /// <summary>
    /// #433: in death picture 1 the screen is searched after the last particles are taken away (O5:0C19–0C66), so nothing
    /// stands longer for it: the last picture is <see cref="ShotFrameKind.Cleanup"/>, not <see cref="ShotFrameKind.Wipe"/>.
    /// </summary>
    [Fact]
    public void The_sky_is_empty_while_the_screen_is_searched()
    {
        var film = Death(0x2006);

        var last = film.Pictures.FindLastIndex(p => p.Frame.Kind == ShotFrameKind.WaveOut);
        Assert.Equal(new ShotFrame(ShotFrameKind.Cleanup, 1), film.Pictures[last + 1].Frame);
        Assert.Equal(0, film.Stand(last), 0.01);
        Assert.Equal(107, Timing.Hold(film.Pictures[last + 1].Frame).TotalMilliseconds, 0.01);
        Assert.DoesNotContain(film.Pictures, p => p.Frame.Kind == ShotFrameKind.Wipe);
    }

    /// <summary>
    /// #428: in death picture 1 the sky is empty while the next wave is computed (recordings s5_108, s5_111: no particle on
    /// screen for up to 0.6 s). The last particles go when the next picture shows them gone, not when the next wave comes.
    /// </summary>
    [Fact]
    public void The_sky_is_empty_between_two_waves()
    {
        var film = Death(0x2006);

        var empty = Enumerable.Range(0, film.Pictures.Count).Where(i => film.Pictures[i].Frame.Kind == ShotFrameKind.WaveOut).ToList();
        Assert.Equal(8, empty.Count);
        foreach (var i in empty)
        {
            var n = film.Pictures[i].Frame.Size;
            Assert.Equal(new ShotFrame(ShotFrameKind.Particles, n), film.Pictures[i - 1].Frame);
            Assert.Equal(0.07 * n, film.Stand(i - 1), 0.01);
            if (i == empty[^1])
                continue;
            Assert.Equal(ShotFrameKind.Wave, film.Pictures[i + 1].Frame.Kind);
            Assert.Equal(1.53 * film.Pictures[i + 1].Frame.Size, film.Stand(i), 0.01);
        }
    }

    /// <summary>
    /// #428: the landslide U431:0496 after a weapon lasts as long as in the original (probe ton.py with Crumble 75; weapon 17
    /// slides twice) and moves in steps of about 1/60 s; the longest took 0.84 s here, 4.5 s in the recording s5_44.
    /// </summary>
    [Theory]
    [InlineData(4, 63.0)]
    [InlineData(8, 835.2)]
    [InlineData(9, 516.4)]
    [InlineData(12, 74.1)]
    [InlineData(16, 88.7)]
    [InlineData(17, 307.9 + 77.1)]
    public void The_landslide_moves_as_long_as_in_the_original(int weapon, double original)
    {
        var film = Fire(weapon, 45, 262, crumble: 75);

        Assert.Equal(original, film.Time(IsLandslide), 0.1);
        var steps = Enumerable.Range(0, film.Pictures.Count).Where(i => IsLandslide(film.Pictures[i].Frame)).ToList();
        Assert.All(steps, i => Assert.True(film.Stand(i) < 100, $"{film.Stand(i)} ms"));
        Assert.True(steps.Count <= original / (1000.0 / 60) + 4, $"{steps.Count} pictures");
    }

    /// <summary>#428: the Dirt balls O6:1083–111D (weapons 13–16) grow as long as in the original (probe).</summary>
    [Theory]
    [InlineData(13, 53)]
    [InlineData(14, 102)]
    [InlineData(15, 339)]
    [InlineData(16, 1156)]
    public void The_dirt_balls_grow_as_long_as_in_the_original(int weapon, int original)
    {
        var film = Fire(weapon, 45, 262);

        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Dirt), original * 0.95, original * 1.05);
        Assert.True(film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Dirt) <= original / (1000.0 / 60) + 3);
    }

    /// <summary>
    /// Xplosive Dirt O6:1197: the positions of its 2776 grains are computed for 835 ms, then they are drawn in 134 ms.
    /// </summary>
    [Fact]
    public void The_xplosive_dirt_computes_before_it_draws()
    {
        var film = Fire(17, 45, 262);

        var grains = film.Pictures.FindIndex(p => p.Frame.Kind == ShotFrameKind.Grains);
        Assert.Equal(2776, film.Pictures[grains].Frame.Size);
        Assert.InRange(ShotTiming.Before(film.Pictures[grains].Frame).TotalMilliseconds, 835 * 0.97, 835 * 1.03);
        Assert.InRange(film.Stand(grains), 134 * 0.97, 134 * 1.03);
    }

    /// <summary>
    /// Lightning O6:14C5 over an empty field: the first bolt is complete after 97 ms, then one every 62 ms (546 ms for the eight
    /// of ton.py case 42; recording s5_100: seven in 0.43 s).
    /// </summary>
    [Fact]
    public void The_bolts_of_the_lightning_last_as_long_as_in_the_original()
    {
        var (field, wind, _, random) = Field();
        var film = new Film();
        Lightning.Run(field, PlayfieldTank.CreateRecordZero(), new RoundSettings(10, wind, 0, false, Frame: film.Frame, Output: film),
            random);

        var bolts = film.Pictures.Where(p => p.Frame.Kind == ShotFrameKind.Bolt).ToList();
        Assert.Equal(ShotFrameKind.Bolt, film.Pictures[0].Frame.Kind);
        var time = film.Time(f => f.Kind == ShotFrameKind.Bolt) + ShotTiming.Before(film.Pictures[0].Frame).TotalMilliseconds;
        Assert.InRange(time, (43 + 62 * bolts.Count) * 0.95, (43 + 62 * bolts.Count) * 1.05);
    }

    /// <summary>A row of a falling tank: Delay(FS) and 0.32 ms (O7:0020); 5.35–5.5 ms in the recordings s5_44, s5_111.</summary>
    [Fact]
    public void A_falling_tank_takes_its_drawing_time_too() =>
        Assert.InRange(Timing.Hold(ShotFrame.Fall, 5).TotalMilliseconds, 5.3, 5.5);

    /// <summary>
    /// So that no kind of picture gets the flat 15 ms of the flight unnoticed (#422, #426): only the flight (A136) has them.
    /// </summary>
    [Fact]
    public void Only_the_flight_stands_for_a_flat_tick() =>
        Assert.Equal([ShotFrameKind.Flight], Enum.GetValues<ShotFrameKind>()
            .Where(k => Timing.Hold(new ShotFrame(k, 1)) - (Timing with { Tick = TimeSpan.Zero }).Hold(new ShotFrame(k, 1)) > TimeSpan.Zero));

    /// <summary>
    /// Death picture 6 (O5:29A0) draws its delay: 0 if Random(2) = 1. Then 403 steps of the tank colour pass in 15 ms (probe)
    /// before the explosions, two pictures of the recording s5_106 (#426, P3-2); s7_73 with ES 8: 3.4 s. At 60 Hz they must
    /// last longer than one picture, else the flash is missed.
    /// </summary>
    [Fact]
    public void The_colour_runs_of_the_blast_flash_with_delay_0()
    {
        var film = Death(0x7007);

        var runs = film.Pictures.Where(p => p.Frame == ShotFrame.Palette && p.Delay == 0).ToList();
        Assert.Equal(403, runs.Count);
        Assert.InRange(runs.Sum(p => Timing.Hold(p.Frame, p.Delay).TotalMilliseconds), 1000.0 / 60, 2 * 14.3);
    }
}
