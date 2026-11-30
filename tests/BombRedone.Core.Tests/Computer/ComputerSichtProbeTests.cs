using System.Globalization;
using System.Security.Cryptography;
using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Tests.Turn;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Whole rounds with the kinds of spur computer-sicht against the original code run in the probe
/// (computer_sicht.py runde, docs/analyse/computer.md section 10): the playfield of a feld.py case up to the start player,
/// the intelligences installed there (RandSeed kept), then the round O4:44A7 to its end. Compared: every checkpoint as in
/// <see cref="ComputerRoundProbeTests"/> and every plan of a Rifleman or Twanger (object, values per player, sight-line
/// pixels per restore of the screen).
/// </summary>
public sealed class ComputerSichtProbeTests
{
    public sealed record RoundCase(int Nr, string Seed, int Players, int Wall, int Background, int WindOption,
        string Computers, string Turns, string Sets, string Status, string Start, int Wind, int Delays)
    {
        public override string ToString() => $"round {Nr} ({Computers})";
    }

    public sealed record RoundPoint(int Nr, int Index, string Kind, int Turn, string Commands, int Pass, int ToMove,
        int Winner, string Seed, string Field, string Dac, string ShotLog, string Records);

    public sealed record PlanCase(int Nr, int Index, string Method, int Player, string SeedBefore, string SeedAfter,
        string Object, string Values, string Pixels, string Events);

    /// <summary>Name indices (DS:017C) the remake can play: all seven kinds.</summary>
    private static readonly HashSet<int> Ported = [0, 1, 2, 3, 4, 5, 6];

    /// <summary>Plans compared here; Wind Master (1B60) is compared by ComputerWurfProbeTests.</summary>
    private static readonly HashSet<string> PortedMethods = ["rifleman", "twanger", "lobshoot"];

    public static TheoryData<RoundCase> Rounds
    {
        get
        {
            var data = new TheoryData<RoundCase>();
            foreach (var c in ComputerSichtProbeData.Rounds.Where(r => Parse(r.Computers).Values.All(Ported.Contains)))
                data.Add(c);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Rounds))]
    public void A_round_with_the_kinds_of_the_spur_matches_the_original(RoundCase c)
    {
        var expected = ComputerSichtProbeData.Points.Where(p => p.Nr == c.Nr).ToList();
        var expectedPlans = ComputerSichtProbeData.Plans.Where(p => p.Nr == c.Nr && PortedMethods.Contains(p.Method)).ToList();
        var (points, plans) = Run(c);
        Assert.Equal(expectedPlans.Count, plans.Count);
        for (var i = 0; i < expectedPlans.Count; i++)
        {
            var e = expectedPlans[i];
            // A Twanger without wall 1–3 plans with a helper and never writes its words +14h..+3Fh: the probe shows
            // whatever the heap held there (docs/analyse/computer.md section 10.4).
            var values = e.Method == "twanger" && !Walled(c.Wall) ? "-" : e.Values;
            Assert.Equal((i, e.Player, e.Object, values, e.Pixels, ExpectedHelperCommand(e.Events)), (i, plans[i].Player,
                plans[i].Object, values == "-" ? "-" : plans[i].Values, plans[i].Pixels,
                ExpectedHelperCommand(e.Events) == "-" ? "-" : plans[i].HelperCommand));
        }

        Assert.Equal(expected.Count, points.Count);
        for (var i = 0; i < expected.Count; i++)
            Assert.Equal(expected[i], points[i]);
    }

    [Fact]
    public void The_rifleman_rounds_cover_walls_weapons_laser_teams_and_a_human()
    {
        var rounds = ComputerSichtProbeData.Rounds.Where(r => Parse(r.Computers).Values.All(Ported.Contains)).ToList();
        // Wall 4 (warp) is no wall for the computers (sets U129:0EEA/14B4/21E0 = {1, 2, 3}): rounds 25, 26 (#238).
        Assert.Equal([0, 1, 2, 3, 4], rounds.Select(r => r.Wall).Distinct().Order());
        Assert.Contains(rounds, r => r.Wall == 4 && Parse(r.Computers).Values.All(k => k == 2));   // name index 2: Rifleman
        Assert.Contains(rounds, r => r.Wall == 4 && Parse(r.Computers).Values.All(k => k == 3)); // 3: Lob & Shoot
        Assert.Contains(rounds, r => r.Turns != "-");
        Assert.Contains(rounds, r => r.Sets.Contains("team", StringComparison.Ordinal));
        Assert.Contains(rounds, r => r.Sets.Contains("stock5", StringComparison.Ordinal));
        Assert.All(ComputerSichtProbeData.Rounds, r => Assert.Equal("ok", r.Status));
        var weapons = ComputerSichtProbeData.Plans.Where(p => p.Method == "rifleman")
            .Select(p => int.Parse(p.Object.Split(',')[5], CultureInfo.InvariantCulture)).ToHashSet();
        Assert.Equal([1, 2, 3, 4, 5], weapons.Order());
    }

    private sealed record Plan(int Player, string Object, string Values, string Pixels, string HelperCommand);

    private static (List<RoundPoint> Points, List<Plan> Plans) Run(RoundCase c)
    {
        var random = new TurboPascalRandom(Convert.ToUInt32(c.Seed, 16));
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(c.Players, c.Wall, c.Background, 0xFFFF,
            c.WindOption, false), random);
        var wind = Wind.Choose(c.WindOption, random);
        var start = StartPlayer.Choose(new int[c.Players], Enumerable.Repeat(true, c.Players).ToArray(), random);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        // The probe installs the intelligences at O4:479A in player order and restores RandSeed (computer.py
        // make_computers).
        var creation = new TurboPascalRandom(random.Seed);
        foreach (var (player, k) in Parse(c.Computers).OrderBy(x => x.Key))
            players[player - 1].Computer = Intelligence.Create((ComputerKind)(k + 1), player, creation);
        foreach (var set in c.Sets == "-" ? [] : c.Sets.Split(' '))
        {
            if (set.Contains(":team=", StringComparison.Ordinal))
            {
                var parts = set.Split(":team=");
                players[int.Parse(parts[0], CultureInfo.InvariantCulture) - 1].Tank.Team =
                    int.Parse(parts[1], CultureInfo.InvariantCulture);
            }
            else
            {
                TurnHarness.Apply(players, start.Player, set);
            }
        }

        Assert.Equal(c.Start, $"{start.Player}/{random.Seed:X8}");
        Assert.Equal(c.Wind, wind.Value);
        field.Palette.ClearWritten();
        var settings = new RoundSettings(SubSteps, wind.Value, DefaultCrumble, true, false, true);
        var view = new RestoreView(field);
        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(), view, random);
        var round = new RoundPlay(field, players, session, settings, random, start);
        var humans = new Queue<string>(c.Turns == "-" ? [] : c.Turns.Split(';'));
        var commands = "-";
        var points = new List<RoundPoint>();
        var plans = new List<Plan>();
        foreach (var point in round.Play(p => Decide(session, view, p, players.Count, humans, plans, ref commands)))
        {
            if (point.Kind is RoundPointKind.DeathStart)
                continue;
            var kind = KindName(point.Kind);
            points.Add(new RoundPoint(c.Nr, points.Count, kind, point.Turn, kind == "turn" ? commands : "-", round.Pass,
                round.ToMove, round.WinnerTeam, random.Seed.ToString("X8", CultureInfo.InvariantCulture), FieldHash(field),
                Sha(field.Palette.WrittenEntries()), Sha(round.Log.Bytes), Records(players)));
        }

        return (points, plans);
    }

    private static TurnOutcome? Decide(TurnSession session, RestoreView view, TurnPlayer player, int count,
        Queue<string> humans, List<Plan> plans, ref string commands)
    {
        if (player.Computer is null)
        {
            if (humans.Count == 0)
                return null;
            var v = humans.Dequeue().Split(',').Select(s => int.Parse(s, CultureInfo.InvariantCulture)).ToArray();
            var t = player.Tank;
            t.Aim(v[0], v[1]);
            t.Weapon = v[2];
            t.Stock[t.Weapon] = Math.Max(t.Weapon == TurnPlayer.Laser ? t.Power : 1, t.Stock[t.Weapon]);
            commands = "-";
            return new TurnOutcome();
        }

        var sight = player.Computer as ISightLines;
        var planned = sight?.Plans ?? 0;
        var before = session.Commands.Count;
        view.Restores.Clear();
        foreach (var _ in session.Play(player.Number, PlayerControl.Computer))
        {
        }

        if (sight is not null && sight.Plans != planned)
        {
            var text = ComputerProbeTests.Text(player.Computer!).Split(',');
            text[1] = "0";
            plans.Add(new Plan(player.Number, string.Join(",", text),
                string.Join(",", sight.Values.Skip(1).Take(count).Select(x =>
                    x.ToString(CultureInfo.InvariantCulture))),
                Drawn(sight.Drawings.Count > 0 ? sight.Drawings : view.Restores),
                HelperCommandOf(player.Computer) is { } h ? ((int)h).ToString(CultureInfo.InvariantCulture) : "-"));
        }

        commands = TurnHarness.Compress(session.Commands.Skip(before)
            .Select(x => ((int)x).ToString(CultureInfo.InvariantCulture)).ToList());
        if (player.Tank.Weapon != TurnPlayer.Mirv)
            return new TurnOutcome();
        foreach (var _ in session.MirvSetup(player.Number, PlayerControl.Computer))
        {
        }

        var (pattern, detonation) = session.MirvChoice!.Value;
        return new TurnOutcome((MirvPattern)pattern, (MirvDetonation)detonation);
    }

    private static TurnCommand? HelperCommandOf(Intelligence? i) => i switch
    {
        LobAndShoot l => l.HelperCommand,
        Twanger t => t.HelperCommand,
        _ => null,
    };

    /// <summary>The command of the helper the probe recorded (event helpercmd:&lt;command&gt;:&lt;object&gt;), "-" without.</summary>
    private static string ExpectedHelperCommand(string events) =>
        events.Split(' ').FirstOrDefault(e => e.StartsWith("helpercmd:", StringComparison.Ordinal))?.Split(':')[1] ?? "-";

    private static string Drawn(IReadOnlyList<IReadOnlyList<(int Address, byte Color)>> drawings) =>
        drawings.Count == 0 ? "-" : string.Join(";", drawings.Select(Pixels));

    /// <summary>
    /// Replays the drawing calls of a planning (the Lobber as helper of Lob &amp; Shoot) on a copy of the screen and keeps,
    /// per restore of the screen, the pixels that differ from the save buffer – what computer_sicht.py records.
    /// </summary>
    private sealed class RestoreView(Core.Playfield.Playfield field) : ITurnView
    {
        public List<IReadOnlyList<(int Address, byte Color)>> Restores { get; } = [];

        public void ComputerDrew(TurnPlayer player, IReadOnlyList<ComputerDrawing> drawings)
        {
            var canvas = new ComputerCanvas((byte[])field.Screen.Pixels.Clone(), new byte[field.Screen.Pixels.Length]);
            foreach (var d in drawings)
            {
                if (d.Kind == ComputerDrawingKind.RestoreScreen)
                {
                    Restores.Add(Enumerable.Range(0, canvas.Screen.Length).Where(i => canvas.Screen[i] != canvas.Buffer[i])
                        .Select(i => (i, canvas.Screen[i])).ToList());
                }

                canvas.Apply(d);
            }
        }

        public void TurnStarted(TurnPlayer player) { }

        public void DrawFields(TurnPlayer player) { }

        public void DrawAngle(TurnPlayer player) { }

        public void DrawPower(TurnPlayer player) { }

        public void DrawDirection(TurnPlayer player) { }

        public void ShowTankInfo(TurnPlayer shown, IReadOnlyList<TurnPlayer> players) { }

        public void CloseTankInfo() { }

        public void ShowTargetBar(TurnPlayer shooter, bool mouse) { }

        public void DrawTarget(TurnPlayer shooter, TurnPlayer target) { }

        public void CloseTargetBar() { }

        public void ShowMirvPage(int page) { }

        public void CloseMirv() { }

        public byte? ShownPixel(int x, int y) => null;
    }

    /// <summary>Count and SHA-256 of the (address word, colour byte) list, as computer_sicht.py.</summary>
    internal static string Pixels(IReadOnlyList<(int Address, byte Color)> pixels)
    {
        var bytes = new byte[3 * pixels.Count];
        for (var i = 0; i < pixels.Count; i++)
        {
            bytes[3 * i] = (byte)pixels[i].Address;
            bytes[3 * i + 1] = (byte)(pixels[i].Address >> 8);
            bytes[3 * i + 2] = pixels[i].Color;
        }

        return string.Create(CultureInfo.InvariantCulture, $"{pixels.Count}:{Sha(bytes)}");
    }

    private static bool Walled(int wall) => wall is >= 1 and <= 3;

    private static Dictionary<int, int> Parse(string computers) =>
        computers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).ToDictionary(
            x => int.Parse(x[0], CultureInfo.InvariantCulture), x => int.Parse(x[1], CultureInfo.InvariantCulture));

    private static string KindName(RoundPointKind kind) => kind switch
    {
        RoundPointKind.Turn => "turn",
        RoundPointKind.AfterShot => "post",
        RoundPointKind.Death => "death",
        RoundPointKind.Lightning => "bolt",
        RoundPointKind.Continue => "next",
        RoundPointKind.End => "end",
        _ => kind.ToString(),
    };

    /// <summary>The default Crumble of the probe's BOMB.CFG (feld.py DEFAULT_CFG); sub-steps 10 and trail on as there.</summary>
    private const int DefaultCrumble = 75, SubSteps = 10;

    /// <summary>x/y/energy/alive/score/shots +5Eh/turns +70h/round sum/weapon/angle/power/dir, as computer.py SHORT.</summary>
    private static string Records(IReadOnlyList<TurnPlayer> players) => string.Join(" ", players.Select(p =>
    {
        var t = p.Tank;
        int[] v = [t.X, t.Y, t.Energy, t.Active ? 1 : 0, t.Score, t.Field5E, p.Turns, t.RoundSum, t.Weapon, t.Angle, t.Power,
            t.Direction];
        return string.Join("/", v.Select(x => x.ToString(CultureInfo.InvariantCulture)));
    }));

    private static string Sha(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static string FieldHash(Core.Playfield.Playfield field)
    {
        var crop = new byte[305 * 165];
        for (var y = 28; y <= 192; y++)
            field.Screen.Pixels.AsSpan(y * 320 + 8, 305).CopyTo(crop.AsSpan((y - 28) * 305));
        return Sha(crop);
    }
}
