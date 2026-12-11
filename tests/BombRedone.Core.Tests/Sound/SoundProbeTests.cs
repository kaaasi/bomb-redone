using System.Reflection;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;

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
