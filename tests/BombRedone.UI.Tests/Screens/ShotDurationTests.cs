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

        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Delay && Pictures.Count > 0)
                Pictures[^1] = Pictures[^1] with { Delay = (Pictures[^1].Delay ?? 0) + command.Value };
        }

        public double Time(Func<ShotFrame, bool> which) =>
            Pictures.Where(p => which(p.Frame)).Sum(p => Timing.Hold(p.Frame, p.Delay).TotalMilliseconds);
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

    private static Film Fire(int weapon, int angle, int power)
    {
        var (field, wind, _, random) = Field();
        var shooter = field.Tanks[0];
        shooter.Aim(angle, power);
        shooter.Weapon = weapon;
        shooter.Stock[weapon] = 1000;
        var film = new Film();
        WeaponShot.Fire(field, shooter, new ShotSettings(10, wind, Sound: true, Frame: film.Frame, Crumble: 75, Output: film),
            random, MirvPattern.Random, MirvDetonation.Impact);
        return film;
    }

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
    /// its computing time. Then the beam is taken back (107 ms; recording 100 ms).
    /// </summary>
    [Fact]
    public void The_laser_charges_and_burns_as_long_as_in_the_original()
    {
        var film = Fire(5, 3, 500);

        Assert.Equal(500, film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Palette));
        Assert.Equal(1600 + 201, film.Time(f => f.Kind == ShotFrameKind.Palette), 0.5);
        Assert.Equal(270, film.Pictures.Count(p => p.Frame.Kind == ShotFrameKind.Beam));
        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Beam), 1636 * 0.95, 1636 * 1.05);
        Assert.Equal(107, film.Time(f => f.Kind == ShotFrameKind.Cleanup), 0.5);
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
        Assert.Equal(8, film.Time(f => f.Kind == ShotFrameKind.Fade), 0.5);
        Assert.InRange(film.Time(f => f.Kind == ShotFrameKind.Cleanup), cleanup * 0.8, cleanup * 1.1);
    }

    /// <summary>
    /// Death picture 6 (O5:29A0) draws its delay: 0 if Random(2) = 1. Then 403 steps of the tank colour pass in 16 ms before
    /// the explosions (recording s5_106: 157 ms between two explosions, s7_73 with ES 8: 3.4 s).
    /// </summary>
    [Fact]
    public void The_colour_runs_of_the_blast_are_skipped_with_delay_0()
    {
        var film = Death(0x7007);

        var runs = film.Pictures.Where(p => p.Frame == ShotFrame.Palette && p.Delay == 0).ToList();
        Assert.Equal(403, runs.Count);
        Assert.InRange(runs.Sum(p => Timing.Hold(p.Frame, p.Delay).TotalMilliseconds), 0, 16);
    }
}
