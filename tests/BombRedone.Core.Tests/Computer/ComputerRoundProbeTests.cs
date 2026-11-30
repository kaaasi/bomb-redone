using System.Globalization;
using System.Security.Cryptography;
using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Tests.Turn;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Computer turns and whole rounds with computers against the original code run in the probe (computer.py zug and runde,
/// docs/analyse/computer.md sections 5 and 6): the playfield of a feld.py case up to the start player, the intelligences
/// installed there (RandSeed kept), then the turn O7:040C or the round O4:44A7 to its end. Compared: every command,
/// delays, intelligence and record, RandSeed, field, written DAC entries, shot log and the records at every checkpoint.
/// </summary>
public sealed class ComputerRoundProbeTests
{
    public sealed record TurnCase(int Nr, string Seed, int Players, int Wall, int Background, int WindOption,
        string Computers, string Sets, int Shooter, string Options, string Status, string Commands, string Delays,
        string Object, string Record, string SeedStart, string SeedEnd, string Field, string Dac)
    {
        public override string ToString() => $"turn {Nr}";
    }

    public sealed record RoundCase(int Nr, string Seed, int Players, int Wall, int Background, int WindOption,
        string Computers, string Turns, string Sets, string Status, string Start, int Wind, int Delays)
    {
        public override string ToString() => $"round {Nr}";
    }

    public sealed record RoundPoint(int Nr, int Index, string Kind, int Turn, string Commands, int Pass, int ToMove,
        int Winner, string Seed, string Field, string Dac, string ShotLog, string Records);

    public sealed record BattleCase(int Nr, string Seed, int Players, int Wall, int Background, int WindOption,
        string Computers, string Turns, bool ComputersCanBuy, string Status, string Start)
    {
        public override string ToString() => $"battle {Nr}";
    }

    public sealed record BattlePoint(int Nr, int Index, int Game, string Kind, int Turn, string Commands, int Pass,
        int ToMove, int Winner, string Seed, string Field, string Dac, string ShotLog, string Records);

    public static TheoryData<BattleCase> Battles
    {
        get
        {
            var data = new TheoryData<BattleCase>();
            foreach (var c in ComputerRoundProbeData.Battles)
                data.Add(c);
            return data;
        }
    }

    /// <summary>
    /// Two games of the game sequence O3:7847 with computers (computer.py folge): round 1, team bonus, rating order, shop
    /// (computers buy by themselves), shuffle, round 2. Like the probe, game 1 starts from RandSeed after its shuffle.
    /// </summary>
    [Theory]
    [MemberData(nameof(Battles))]
    public void Two_games_with_computers_match_the_original(BattleCase c) =>
        CheckBattle(c, ComputerRoundProbeData.BattlePoints);

    /// <summary>Runs <paramref name="c"/> and compares it with its points in <paramref name="all"/> (also for computer_wurf.py).</summary>
    internal static void CheckBattle(BattleCase c, IEnumerable<BattlePoint> all)
    {
        var random = new TurboPascalRandom(Convert.ToUInt32(c.Seed, 16));
        var computers = Parse(c.Computers);
        var records = new BattleRecords(Enumerable.Range(1, c.Players).Select(i => new BattlePlayer(
            new PlayerAccount(i, PlayerSlot.DefaultName(i)), computers.ContainsKey(i) ? PlayerControl.Computer : PlayerControl.Keyboard,
            computers.TryGetValue(i, out var k) ? k + 1 : null, i)
        {
            Computer = computers.TryGetValue(i, out var kind) ? Intelligence.Create((ComputerKind)(kind + 1), i, new TurboPascalRandom(0)) : null,
        }));
        RoundGame.InitializeRecords(records);
        var options = new PlayfieldOptions(c.Players, c.Wall, c.Background, 0xFFFF, c.WindOption, false);
        var humans = new Queue<string>(c.Turns == "-" ? [] : c.Turns.Split(';'));
        var points = new List<BattlePoint>();
        Core.Playfield.Playfield? previous = null;
        for (var game = 1; game <= 2; game++)
        {
            if (game == 2)
            {
                records.Shuffle(random);
                points.Add(Point(c.Nr, points.Count, game - 1, "shuffle", -1, "-", null, random, null, records));
            }

            var round = RoundGame.Prepare(records, options, random, previous);
            previous = round.Field;
            if (game == 1)
            {
                Assert.Equal(c.Start, $"{round.Start.Player}/{random.Seed:X8}");
                // The probe installs the intelligences here and restores RandSeed (computer.py make_computers).
                var creation = new TurboPascalRandom(random.Seed);
                foreach (var (n, kind) in computers.OrderBy(x => x.Key))
                    records[n].Computer!.Decision = Intelligence.Create((ComputerKind)(kind + 1), n, creation).Decision;
                round.Field.Palette.ClearWritten();
            }
            else
            {
                points.Add(Point(c.Nr, points.Count, game, "start", -1, "-", null, random, round, records));
            }

            var settings = new RoundSettings(SubSteps, round.Wind.Value, DefaultCrumble, true, false, true);
            var session = new TurnSession(round.Field, round.Players, new TurnInput(), new TurnSettings(), null, random);
            var play = new RoundPlay(round.Field, round.Players, session, settings, random, round.Start);
            var commands = "-";
            foreach (var point in play.Play(p => Decide(session, p, humans, ref commands)))
            {
                if (point.Kind is RoundPointKind.DeathStart)
                    continue;
                var kind = KindName(point.Kind);
                points.Add(new BattlePoint(c.Nr, points.Count, game, kind, point.Turn, kind == "turn" ? commands : "-",
                    play.Pass, play.ToMove, play.WinnerTeam, Hex(random), FieldHash(round.Field),
                    Sha(round.Field.Palette.WrittenEntries()), Sha(play.Log.Bytes), Records(round.Players)));
            }

            round.Finish();
            if (game == 1)
            {
                records.AddTeamBonus(play.WinnerTeam);
                records.SortForRating();
                foreach (var n in records.ShopVisits(ItemCatalog.Original, c.ComputersCanBuy).ToList())
                {
                    var shop = new Shop(records[n].Account, ItemCatalog.Original);
                    if (records[n].Control == PlayerControl.Computer)
                        ComputerShopping.Visit(shop, records[n].Computer!.Decision);
                    else
                        shop.Done();                     // Esc
                }
            }
        }

        var expected = all.Where(p => p.Nr == c.Nr).ToList();
        Assert.Equal(expected.Count, points.Count);
        for (var i = 0; i < expected.Count; i++)
        {
            var e = expected[i];
            var a = points[i];
            if (e.Kind is "shuffle" or "start")
            {
                Assert.Equal((e.Kind, e.Game, e.Seed), (a.Kind, a.Game, a.Seed));
            }
            else if (e.Game == 1)
            {
                Assert.Equal(e, a);
            }
            else
            {
                // In game 2 the probe still holds values of game 1 that the remake starts afresh per round: DS:47E0 keeps
                // the last winner until the round end check, the written DAC entries are counted from game 1 on, and the
                // shot log DS:4A80 is not cleared (a round only reads the entries of its own shots, +5Eh starts at 0).
                Assert.Equal(e with { Dac = "-", ShotLog = "-", Winner = e.Kind == "end" ? e.Winner : 0 },
                    a with { Dac = "-", ShotLog = "-" });
            }
        }
    }

    private static BattlePoint Point(int nr, int index, int game, string kind, int turn, string commands, RoundPlay? play,
        TurboPascalRandom random, RoundGame? round, BattleRecords records) =>
        new(nr, index, game, kind, turn, commands, play?.Pass ?? 0, play?.ToMove ?? 0, play?.WinnerTeam ?? 0, Hex(random),
            "-", "-", "-", "-");

    private static TurnOutcome? Decide(TurnSession session, TurnPlayer player, Queue<string> humans, ref string commands)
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

        var before = session.Commands.Count;
        foreach (var _ in session.Play(player.Number, PlayerControl.Computer))
        {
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

    private static Dictionary<int, int> Parse(string computers) =>
        computers.Split(' ', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(':')).ToDictionary(
            x => int.Parse(x[0], CultureInfo.InvariantCulture), x => int.Parse(x[1], CultureInfo.InvariantCulture));

    private static string Hex(TurboPascalRandom random) => random.Seed.ToString("X8", CultureInfo.InvariantCulture);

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

    public static TheoryData<TurnCase> Turns
    {
        get
        {
            var data = new TheoryData<TurnCase>();
            foreach (var c in ComputerRoundProbeData.Turns)
                data.Add(c);
            return data;
        }
    }

    public static TheoryData<RoundCase> Rounds
    {
        get
        {
            var data = new TheoryData<RoundCase>();
            foreach (var c in ComputerRoundProbeData.Rounds)
                data.Add(c);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Turns))]
    public void A_computer_turn_matches_the_original(TurnCase c) => CheckTurn(c);

    /// <summary>One computer turn of a probe case (computer.py or computer_wurf.py zug) against the original.</summary>
    internal static void CheckTurn(TurnCase c)
    {
        var (field, players, random, _, wind) = Set(c.Seed, c.Players, c.Wall, c.Background, c.WindOption, c.Computers,
            c.Sets, c.Shooter);
        Assert.Equal(c.SeedStart, random.Seed.ToString("X8", CultureInfo.InvariantCulture));
        var sound = c.Options.Contains("sound", StringComparison.Ordinal);
        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(Sound: sound), null, random)
        {
            Wind = wind.Value,
            ShotLog = new ShotLog(players.Count),   // zero after the boot of the probe
        };
        field.Palette.ClearWritten();

        session.Begin(c.Shooter);
        var delays = 0;
        var ms = 0;
        foreach (var w in session.Play(c.Shooter, PlayerControl.Computer))
        {
            if (w.Kind == TurnWaitKind.Delay)
            {
                delays++;
                ms += w.Value;
            }
        }

        var shooter = players[c.Shooter - 1];
        Assert.Equal(c.Commands, TurnHarness.Compress(session.Commands.Select(x => ((int)x).ToString(CultureInfo.InvariantCulture)).ToList()));
        Assert.Equal(c.Delays, $"{delays}/{ms}");
        Assert.Equal(c.Object, ComputerProbeTests.Text(shooter.Computer!));
        Assert.Equal(c.Record, ComputerProbeTests.Record(shooter.Tank));
        Assert.Equal(c.SeedEnd, random.Seed.ToString("X8", CultureInfo.InvariantCulture));
        Assert.Equal(c.Field, FieldHash(field));
        Assert.Equal(c.Dac, Sha(field.Palette.WrittenEntries()));
    }

    [Theory]
    [MemberData(nameof(Rounds))]
    public void A_round_with_computers_matches_the_original(RoundCase c) => CheckRound(c, ComputerRoundProbeData.Points);

    /// <summary>A whole round of a probe case against its points in <paramref name="all"/> (also for computer_wurf.py).</summary>
    internal static void CheckRound(RoundCase c, IEnumerable<RoundPoint> all)
    {
        var expected = all.Where(p => p.Nr == c.Nr).ToList();
        var actual = Run(c);
        Assert.Equal(expected.Count, actual.Count);
        for (var i = 0; i < expected.Count; i++)
            Assert.Equal(expected[i], actual[i]);
    }

    [Fact]
    public void The_rounds_cover_walls_teams_of_computers_and_a_human()
    {
        Assert.Equal([0, 1, 2, 3], ComputerRoundProbeData.Rounds.Select(r => r.Wall).Distinct().Order());
        Assert.Contains(ComputerRoundProbeData.Rounds, r => r.Turns != "-");
        Assert.Contains(ComputerRoundProbeData.Points, p => p.Kind == "death");
        Assert.All(ComputerRoundProbeData.Rounds, r => Assert.Equal("ok", r.Status));
    }

    private static List<RoundPoint> Run(RoundCase c)
    {
        var (field, players, random, start, wind) = Set(c.Seed, c.Players, c.Wall, c.Background, c.WindOption,
            c.Computers, c.Sets, null);
        Assert.Equal(c.Start, $"{start.Player}/{random.Seed:X8}");
        Assert.Equal(c.Wind, wind.Value);
        field.Palette.ClearWritten();
        var settings = new RoundSettings(SubSteps, wind.Value, DefaultCrumble, true, false, true);
        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(), null, random);
        var round = new RoundPlay(field, players, session, settings, random, start);
        var humans = new Queue<string>(c.Turns == "-" ? [] : c.Turns.Split(';'));
        var commands = "-";
        var points = new List<RoundPoint>();
        foreach (var point in round.Play(p => Decide(session, p, humans, ref commands)))
        {
            if (point.Kind is RoundPointKind.DeathStart)
                continue;
            var kind = KindName(point.Kind);
            points.Add(new RoundPoint(c.Nr, points.Count, kind, point.Turn, kind == "turn" ? commands : "-", round.Pass,
                round.ToMove, round.WinnerTeam, random.Seed.ToString("X8", CultureInfo.InvariantCulture), FieldHash(field),
                Sha(field.Palette.WrittenEntries()), Sha(round.Log.Bytes), Records(players)));
        }

        return points;
    }

    private static (Core.Playfield.Playfield Field, List<TurnPlayer> Players, TurboPascalRandom Random, StartPlayer Start,
        Wind Wind) Set(string seed, int n, int wall, int background, int windOption, string computers, string sets,
        int? shooter)
    {
        var random = new TurboPascalRandom(Convert.ToUInt32(seed, 16));
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(n, wall, background, 0xFFFF, windOption, false), random);
        var wind = Wind.Choose(windOption, random);
        var start = StartPlayer.Choose(new int[n], Enumerable.Repeat(true, n).ToArray(), random);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        // The probe installs the intelligences at O4:479A in player order and restores RandSeed: they exist before the
        // battle, their decisions come from the RandSeed of that moment.
        var creation = new TurboPascalRandom(random.Seed);
        foreach (var entry in computers.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var parts = entry.Split(':');
            var player = int.Parse(parts[0], CultureInfo.InvariantCulture);
            var kind = (ComputerKind)(int.Parse(parts[1], CultureInfo.InvariantCulture) + 1);
            players[player - 1].Computer = Intelligence.Create(kind, player, creation);
        }

        foreach (var set in sets == "-" ? [] : sets.Split(' '))
            TurnHarness.Apply(players, shooter ?? start.Player, set);
        return (field, players, random, start, wind);
    }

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
