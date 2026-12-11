using System.Globalization;
using System.Reflection;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Tests.Round;
using BombRedone.Core.Tests.Turn;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Sound;

/// <summary>
/// The sound commands of Core against the original code run in the probe (spur ton, docs/analyse/ton.md). Expected values
/// from <c>python3 -I tools/reverse-engineering/ton.py folgen</c> and <c>csharp</c>: per case the number of Crt.Sound /
/// NoSound / Delay calls, the SHA-256 of their text ("S&lt;hz&gt; N D&lt;ms&gt; …") and RandSeed at the end.
/// </summary>
public sealed class SoundProbeTests
{
    /// <summary>A shot of the probe: feld.py case, then the shooter's fields as <c>ton.py</c> S() sets them.</summary>
    public sealed record ShotSpec(
        uint Seed, int Players, int Wall, int Background, int WindOption, bool Invisible, bool NoFall, int Shooter, int Angle,
        int Power, int Weapon, int Pattern, int Detonation, string? Defense, int? TankY);

    public sealed record SoundCase(
        int Nr, string Kind, int Index, bool Sound, bool Fly, string Note, int Count, string Sha, string RandSeed, ShotSpec? Shot)
    {
        public override string ToString() => $"sound {Nr} ({Note})";
    }

    public static TheoryData<SoundCase> ShotCases
    {
        get
        {
            var data = new TheoryData<SoundCase>();
            foreach (var c in SoundProbeData.All.Where(c => c.Kind == "schuss"))
                data.Add(c);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ShotCases))]
    public void Shot_plays_the_commands_of_the_original(SoundCase c)
    {
        var recorder = new SoundRecorder();
        var random = FireShot(c.Shot!, c.Sound, c.Fly, recorder);

        AssertSequence(c, recorder);
        Assert.Equal(c.RandSeed, random.Seed.ToString("X8"));
    }

    public static TheoryData<SoundCase> RoundCases
    {
        get
        {
            var data = new TheoryData<SoundCase>();
            foreach (var c in SoundProbeData.All.Where(c => c.Kind == "runde"))
                data.Add(c);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(RoundCases))]
    public void Round_plays_the_commands_of_the_original(SoundCase c)
    {
        var recorder = new SoundRecorder();
        var random = PlayRound(RoundProbeData.Cases[c.Index], c.Sound, recorder);

        AssertSequence(c, recorder);
        Assert.Equal(c.RandSeed, random.Seed.ToString("X8"));
    }

    public static TheoryData<SoundCase> TurnCases
    {
        get
        {
            var data = new TheoryData<SoundCase>();
            foreach (var c in SoundProbeData.All.Where(c => c.Kind == "zug"))
                data.Add(c);
            return data;
        }
    }

    /// <summary>The turn yields Crt.Sound / NoSound / Delay itself (<see cref="TurnWait"/>); they are the commands of O7:040C.</summary>
    [Theory]
    [MemberData(nameof(TurnCases))]
    public void Turn_plays_the_commands_of_the_original(SoundCase c)
    {
        var t = TurnProbeData.All[c.Index];
        var random = new TurboPascalRandom(Convert.ToUInt32(t.Seed, 16));
        var field = Core.Playfield.Playfield.Build(
            new PlayfieldOptions(t.Players, t.Wall, t.Background, 0xFFFF, t.WindOption, false), random);
        Wind.Choose(t.WindOption, random);
        StartPlayer.Choose(new int[t.Players], Enumerable.Repeat(true, t.Players).ToArray(), random);
        var players = field.Tanks.Select(x => new TurnPlayer(x)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        foreach (var set in t.Sets == "-" ? [] : t.Sets.Split(' '))
            TurnHarness.Apply(players, t.Shooter, set);
        var control = (PlayerControl)t.Control;
        var input = new TurnInput { MousePresent = control == PlayerControl.Mouse, MouseX = 160, MouseY = 100 };
        var session = new TurnSession(field, players, input, new TurnSettings(Sound: c.Sound));
        var steps = t.Steps.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        var applyStep = typeof(TurnHarness).GetMethod("ApplyStep", BindingFlags.NonPublic | BindingFlags.Static)!;
        var recorder = new SoundRecorder();
        var used = 0;
        session.Begin(t.Shooter);
        foreach (var w in session.Play(t.Shooter, control))
        {
            switch (w.Kind)
            {
                case TurnWaitKind.Sound:
                    recorder.Play(SoundCommand.Sound(w.Value));
                    break;
                case TurnWaitKind.NoSound:
                    recorder.Play(SoundCommand.NoSound);
                    break;
                case TurnWaitKind.Delay:
                    recorder.Play(SoundCommand.Delay(w.Value));
                    break;
                case TurnWaitKind.Poll when used < steps.Length:
                    applyStep.Invoke(null, [input, steps[used++]]);
                    break;
            }
        }

        AssertSequence(c, recorder);
        Assert.Equal(c.RandSeed, random.Seed.ToString("X8"));
    }

    [Fact]
    public void Every_case_of_the_probe_is_listed()
    {
        Assert.Equal(Enumerable.Range(0, SoundProbeData.All.Length), SoundProbeData.All.Select(c => c.Nr));
    }

    internal static TurboPascalRandom FireShot(ShotSpec s, bool sound, bool fly, ISoundOutput output)
    {
        var random = new TurboPascalRandom(s.Seed);
        var field = Core.Playfield.Playfield.Build(
            new PlayfieldOptions(s.Players, s.Wall, s.Background, 0xFFFF, s.WindOption, s.Invisible), random);
        var wind = Wind.Choose(s.WindOption, random);
        StartPlayer.Choose(new int[s.Players], Enumerable.Repeat(true, s.Players).ToArray(), random);

        // stocks of new records as in the probe (O2:0216): Lead Ball 100, weapon 1 30, weapon 11 100 (WeaponProbeTests)
        foreach (var tank in field.Tanks)
            (tank.Stock[0], tank.Stock[1], tank.Stock[11]) = (100, 30, 100);
        var shooter = field.Tanks[s.Shooter - 1];
        shooter.Aim(s.Angle, s.Power);
        shooter.Weapon = s.Weapon;
        shooter.Stock[s.Weapon] = s.Weapon == 5 ? Math.Max(s.Power, shooter.Stock[5]) : Math.Max(1, shooter.Stock[s.Weapon]);
        foreach (var item in s.Defense?.Split(' ') ?? [])
        {
            var parts = item.Split(':');
            var v = parts[1].Split(',').Select(int.Parse).ToArray();
            var tank = field.Tanks[int.Parse(parts[0]) - 1];
            (tank.Defense[Damage.Shield], tank.Defense[Damage.Inertia], tank.Defense[Damage.Repulser]) = (v[0], v[1], v[2]);
        }

        if (s.TankY is { } y)
            SetInternal(shooter, nameof(shooter.Y), y);  // ton.py writes +11h at the weapon entry
        var settings = new ShotSettings(10, wind.Value, Sound: sound, Crumble: 75, Output: output, FlySound: fly);
        WeaponShot.Fire(field, shooter, settings, random, (MirvPattern)s.Pattern, (MirvDetonation)s.Detonation);
        return random;
    }

    /// <summary>
    /// A round of tod.py like RoundProbeTests.Run (same input, the turn results of the script), with the sound option of the
    /// case and the output; returns the generator at the end (the probe's RandSeed at its last measuring point).
    /// </summary>
    internal static TurboPascalRandom PlayRound(RoundProbeTests.RoundCase c, bool sound, ISoundOutput output)
    {
        var random = new TurboPascalRandom(Convert.ToUInt32(c.Seed, 16));
        var field = Core.Playfield.Playfield.Build(
            new PlayfieldOptions(c.Players, c.Wall, c.Background, 0xFFFF, c.WindOption, c.Invisible), random);
        var wind = Wind.Choose(c.WindOption, random);
        var start = StartPlayer.Choose(new int[c.Players], Enumerable.Repeat(true, c.Players).ToArray(), random);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        foreach (var set in (c.Sets ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var name = set[(set.IndexOf(':', StringComparison.Ordinal) + 1)..set.IndexOf('=', StringComparison.Ordinal)];
            var who = set.Contains(':', StringComparison.Ordinal)
                ? int.Parse(set[..set.IndexOf(':', StringComparison.Ordinal)], CultureInfo.InvariantCulture)
                : start.Player;
            var value = int.Parse(set[(set.IndexOf('=', StringComparison.Ordinal) + 1)..], CultureInfo.InvariantCulture);
            var tank = players[who - 1].Tank;
            if (name == "team")
                tank.Team = value;
            else if (name is "x" or "y")
                SetInternal(tank, name == "x" ? nameof(tank.X) : nameof(tank.Y), value);
            else
                TurnHarness.Apply(players, start.Player, set);
        }

        var settings = new RoundSettings(c.SubSteps, wind.Value, c.Crumble ?? 75, !c.NoFall, sound, c.Trail, Output: output);
        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(Sound: sound));
        var round = new RoundPlay(field, players, session, settings, random, start);
        if (c.Pass is { } pass)
            round.Pass = pass;
        var turns = new Queue<string>(c.Turns.Split(';', StringSplitOptions.RemoveEmptyEntries));
        var seeds = new Queue<uint>((c.DeathSeeds ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Select(s => Convert.ToUInt32(s, 16)));

        TurnOutcome? Turn(TurnPlayer player)
        {
            if (turns.Count == 0)
                return null;
            var v = turns.Dequeue().Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            var t = player.Tank;
            t.Aim(v[0], v[1]);
            t.Weapon = v.Length > 2 ? v[2] : 0;
            t.Guidance = v.Length > 4 ? v[3] : 0;
            if (t.Guidance != 0)
            {
                t.GuidanceTarget = v[4];
                if ((t.Guidance & 1) != 0)
                    t.Herbs = Math.Max(1, t.Herbs);
                if ((t.Guidance & 2) != 0)
                    t.Vicks = Math.Max(1, t.Vicks);
            }

            t.Stock[t.Weapon] = Math.Max(t.Weapon == TurnPlayer.Laser ? t.Power : 1, t.Stock[t.Weapon]);
            return v.Length > 6 ? new TurnOutcome((MirvPattern)v[5], (MirvDetonation)v[6]) : new TurnOutcome();
        }

        foreach (var point in round.Play(Turn))
        {
            if (point.Kind == RoundPointKind.DeathStart && seeds.Count > 0)
                random.SetSeed(seeds.Dequeue());
        }

        return random;
    }

    internal static void SetInternal(object target, string property, object value) =>
        target.GetType().GetProperty(property, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)!
            .SetValue(target, value);

    /// <summary>
    /// Compares length and SHA-256; on a mismatch with the probe's text at hand (analyse/ton/folgen/&lt;nr&gt;.txt, only on a
    /// machine with the originals) the message names the first differing command.
    /// </summary>
    internal static void AssertSequence(SoundCase c, SoundRecorder recorder)
    {
        if (recorder.Commands.Count == c.Count && recorder.Sha256 == c.Sha)
            return;
        var detail = "";
        var probe = ProbeText(c.Nr);
        if (probe is not null)
        {
            var want = probe.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            var got = recorder.Commands.Select(x => x.ToString()).ToArray();
            var i = 0;
            while (i < want.Length && i < got.Length && want[i] == got[i])
                i++;
            detail = $"; first difference at {i}: probe {Window(want, i)} / core {Window(got, i)}";
        }

        Assert.Fail($"{c}: {recorder.Commands.Count} commands, expected {c.Count}{detail}");
    }

    private static string Window(string[] items, int i) =>
        string.Join(' ', items.Skip(Math.Max(0, i - 4)).Take(10));

    private static string? ProbeText(int nr)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "BombRedone.slnx")))
            dir = dir.Parent;
        var path = dir is null ? null : Path.Combine(dir.FullName, "analyse", "ton", "folgen", $"{nr:00}.txt");
        return path is not null && File.Exists(path) ? File.ReadAllText(path).Trim() : null;
    }
}
