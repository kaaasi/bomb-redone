using System.Security.Cryptography;
using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Setup;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Status screens with statistics against the probe tools/reverse-engineering/statistik.py (docs/analyse/statistik.md):
/// the same records and keys, the 64000 pixels at every key wait of the original.
/// </summary>
public sealed class StatisticProbeTests(ITestOutputHelper output)
{
    /// <summary>A case of CASES in statistik.py with the key waits "procedure:key:hash" of the original.</summary>
    public sealed record Case(int Index, string Kind, int Players, int Game, int Games, bool AllComputer, string Controls,
        string Teams, string Names, string TeamNames, string Score, string Spent, string Wins, string Fatalities,
        string Hits, string Kills, string Shots, string Keys, string Waits, int GamesAfter)
    {
        public override string ToString() => $"case {Index} ({Kind}, {Players} players, {Keys})";
    }

    public static TheoryData<int> Cases(string kinds)
    {
        var data = new TheoryData<int>();
        var allowed = kinds.Split(',');
        foreach (var c in StatisticProbeData.All)
            if (c.Waits.Split('|').All(w => allowed.Contains(w.Split(':')[0])))
                data.Add(c.Index);
        return data;
    }

    private static readonly Lazy<ShopFonts> OriginalFonts =
        new(() => ShopFonts.Load(TestGameData.Load(), BitmapFontSubstitute.Create()));

    private static int[] Ints(string text) => text.Length == 0 ? [] : [.. text.Split(',').Select(int.Parse)];

    private static readonly Dictionary<string, ushort> Named = new()
    {
        ["Enter"] = BiosKey.Enter, ["Esc"] = BiosKey.Escape, ["Space"] = BiosKey.Space, ["Back"] = 0x0E08,
        ["Left"] = BiosKey.Left, ["Right"] = BiosKey.Right, ["Home"] = 0x4700, ["End"] = 0x4F00, ["Del"] = 0x5300,
    };

    /// <summary>BIOS word of a key name of the probe (letters lower case with their scan code, like KEYS there).</summary>
    public static ushort Key(string name)
    {
        if (Named.TryGetValue(name, out var key))
            return key;
        const string row1 = "QWERTYUIOP", row2 = "ASDFGHJKL", row3 = "ZXCVBNM", digits = "1234567890";
        var c = name[0];
        if (row1.Contains(c))
            return (ushort)(((0x10 + row1.IndexOf(c)) << 8) | char.ToLowerInvariant(c));
        if (row2.Contains(c))
            return (ushort)(((0x1E + row2.IndexOf(c)) << 8) | char.ToLowerInvariant(c));
        if (row3.Contains(c))
            return (ushort)(((0x2C + row3.IndexOf(c)) << 8) | char.ToLowerInvariant(c));
        return (ushort)(((0x02 + digits.IndexOf(c)) << 8) | c);
    }

    /// <summary>Records 1..n of the case (O2:0216 names "Player n", the values of the case).</summary>
    public static List<BattlePlayer> Records(Case c)
    {
        var names = c.Names.Length == 0 ? [] : c.Names.Split('|');
        var controls = Ints(c.Controls);
        var teams = Ints(c.Teams);
        var (score, spent, wins) = (Ints(c.Score), Ints(c.Spent), Ints(c.Wins));
        var (fatalities, hits, kills, shots) = (Ints(c.Fatalities), Ints(c.Hits), Ints(c.Kills), Ints(c.Shots));
        return [.. Enumerable.Range(0, c.Players).Select(i =>
            new BattlePlayer(new PlayerAccount(i + 1, i < names.Length ? names[i] : PlayerSlot.DefaultName(i + 1))
                {
                    Score = score[i], Spent = spent[i], Wins = wins[i],
                }, (PlayerControl)controls[i], null, teams.Length != 0 ? teams[i] : i + 1)
            {
                RoundSum = fatalities[i], Hits = hits[i], Kills = kills[i], Turns = shots[i],
            })];
    }

    private static string TeamName(Case c, int number)
    {
        foreach (var entry in c.TeamNames.Length == 0 ? [] : c.TeamNames.Split('|'))
            if (entry.Split(':', 2) is [var t, var name] && int.Parse(t) == number)
                return name;
        return $"Team {number}";
    }

    private static (int, int, int) Color(BattlePlayer p) => (p.Account.Number * 5, 63 - p.Account.Number, 7);

    private static Surface ScreenOf(IScreen screen) => screen switch
    {
        ScoreScreen s => s.Screen,
        ScoreTeamScreen t => t.Screen,
        _ => throw new InvalidOperationException(screen.GetType().Name),
    };

    /// <summary>Runs the keys of the case through the screens and compares the pixels at every wait.</summary>
    public static List<string> Run(Case c, Func<IScreen, Surface>? pixels = null)
    {
        var fonts = OriginalFonts.Value;
        var records = Records(c);
        var teamPlay = c.Teams.Length != 0;
        var differences = new List<string>();
        ScoreScreen? rating = null;
        ScoreTeamScreen? team = null;
        var games = c.Games;
        IScreen? current;
        var background = new Surface();
        if (c.Kind == "team")
        {
            var teams = records.GroupBy(r => r.Team).Select(g => new Team(g.Key, TeamName(c, g.Key), [.. g.Select(r => r.Account)]));
            current = team = new ScoreTeamScreen(fonts, background, MenuGraphics.DefaultColors.ToArray().Concat(new byte[768 - 48]).ToArray(),
                teams, c.Game, games, !c.AllComputer, (choice, position, screen) => choice == ScoreChoice.Statistics
                    ? ScoreBattleFlow.TeamStatistic(fonts, screen, background, records, position, c.Game, n => TeamName(c, n),
                        Color, () => screen)
                    : null);
        }
        else
        {
            // ScoreBattleFlow: DS:4812 is cleared after the last game and set back by "Add" (statistik.md ST11).
            var allComputers = c.AllComputer && c.Game != c.Games;
            List<BattlePlayer> sorted = [];
            current = rating = new ScoreScreen(fonts, [.. records.Select(r => new ScoreLine(r.Account, Color(r)))], c.Game,
                games, !c.AllComputer || c.Game == c.Games, (choice, line, screen) => choice switch
                {
                    ScoreChoice.Statistics => ScoreBattleFlow.PlayerStatistic(fonts, screen, sorted, line, c.Game,
                        teamPlay ? n => TeamName(c, n) : null, Color, () => screen),
                    ScoreChoice.Add => ScoreBattleFlow.AddDialog(fonts, screen, n =>
                    {
                        allComputers = c.AllComputer;
                        return games += n;
                    }, () => screen),
                    _ when c.Kind == "rating+team" => team = new ScoreTeamScreen(fonts, screen.Background, screen.Dac,
                        sorted.GroupBy(r => r.Team).Select(g => new Team(g.Key, TeamName(c, g.Key), [.. g.Select(r => r.Account)])),
                        c.Game, games, !allComputers, (_, _, _) => null),
                    _ => null,
                });
            // The status screen sorts the records (O3:5B61); the statistics take record n = line n.
            sorted.AddRange(rating.Standings.Select(s => records.Single(r => ReferenceEquals(r.Account, s.Player))));
            records = sorted;
        }

        var waits = c.Waits.Split('|');
        for (var i = 0; i < waits.Length; i++)
        {
            var parts = waits[i].Split(':');
            if (current is null)
            {
                differences.Add($"wait {i} ({parts[0]}): no screen");
                break;
            }

            var surface = current is StatisticScreen or StatisticAddDialog
                ? (current is StatisticScreen && team is not null && rating is null ? team.Screen : rating?.Screen ?? team!.Screen)
                : ScreenOf(current);
            var hash = Convert.ToHexString(SHA256.HashData(surface.Pixels)).ToLowerInvariant();
            if (hash != parts[2])
                differences.Add($"wait {i} ({parts[0]} before {parts[1]}): {hash[..12]} instead of {parts[2][..12]}");
            current = current.Update(TimeSpan.FromMilliseconds(15),
                new ScreenInput(KeyPressed: true) { Keys = [Key(parts[1])] });
            // A statistics screen ends after the key with both mouse buttons up.
            if (current is StatisticScreen)
                current = current.Update(TimeSpan.FromMilliseconds(15), ScreenInput.None);
        }

        if (current is ScoreTeamScreen auto)
        {
            // Without buttons the team status screen continues after 5 s (O3:7469); with buttons it waits.
            if (auto.Update(TimeSpan.FromSeconds(6), ScreenInput.None) is not null)
                differences.Add("the team status screen waits for a key");
        }

        if (games != c.GamesAfter)
            differences.Add($"games {games} instead of {c.GamesAfter}");
        return differences;
    }

    [GameDataTheory]
    [MemberData(nameof(Cases), "rating,stats")]
    public void Player_statistics_match_the_probe(int index)
    {
        var c = StatisticProbeData.All.Single(x => x.Index == index);
        var differences = Run(c);
        foreach (var d in differences)
            output.WriteLine(d);
        Assert.Empty(differences);
    }

    [GameDataTheory]
    [MemberData(nameof(Cases), "rating,stats,add,team")]
    public void Add_dialog_matches_the_probe(int index)
    {
        var c = StatisticProbeData.All.Single(x => x.Index == index);
        var differences = Run(c);
        foreach (var d in differences)
            output.WriteLine(d);
        Assert.Empty(differences);
    }

    [GameDataTheory]
    [MemberData(nameof(Cases), "team,teamstats")]
    public void Team_statistics_match_the_probe(int index)
    {
        var c = StatisticProbeData.All.Single(x => x.Index == index);
        var differences = Run(c);
        foreach (var d in differences)
            output.WriteLine(d);
        Assert.Empty(differences);
    }
}
