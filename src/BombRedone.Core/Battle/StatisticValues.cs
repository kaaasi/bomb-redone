using BombRedone.Core.Numerics;
using BombRedone.Core.Setup;

namespace BombRedone.Core.Battle;

/// <summary>
/// The twelve values of a statistics screen in screen order (docs/analyse/statistik.md ST3, ST4); the last two are drawn
/// in colour 4, the others in colour 14.
/// </summary>
public static class StatisticValues
{
    /// <summary>Labels of the player statistics. [ORIGINAL] O3:2474–24D2 ("Fatalties" as in the original).</summary>
    public static IReadOnlyList<string> PlayerLabels { get; } =
    [
        "Type:", "Score:", "Cash:", "Wins:", "Hits:", "Kills:", "Shots:", "Accuracy:", "Kills per Round:", "Kill Rate:",
        "Fatalties:", "  per Round:",
    ];

    /// <summary>Labels of the team statistics. [ORIGINAL] O3:2C06–2C6B.</summary>
    public static IReadOnlyList<string> TeamLabels { get; } =
    [
        "Players:", "Score:", "Computer:", "Wins:", "Hits:", "Kills:", "Shots:", "Accuracy:", "Kills per Round:",
        "Kill Rate:", "Fatalties:", "  per Round:",
    ];

    private const string Undefined = "Undefined";

    private static readonly Real48 Hundred = Real48.FromInt32(100);

    /// <summary>
    /// Values of the statistics of one record. [ORIGINAL] O3:27F9–2B5D: type from the control word, score (+13h), cash
    /// (+13h − +17h), the words +6Ah, +6Ch, +6Eh, +70h, accuracy Trunc(hits / shots · 100) + "%", kills / game Str(:5:2),
    /// kill rate Str(kills / shots · 100:3:0) + "%" ("Undefined" without shots), the round sum +68h and +68h / game
    /// Str(:5:1). The words are signed (cwd), the quotients Real48.
    /// </summary>
    /// <param name="player">The record.</param>
    /// <param name="game">Number of the game (DS:47E2).</param>
    public static IReadOnlyList<string> ForPlayer(BattlePlayer player, int game)
    {
        ArgumentNullException.ThrowIfNull(player);
        var hits = Word(player.Hits);
        var kills = Word(player.Kills);
        var shots = Word(player.Turns);
        var fatalities = Word(player.RoundSum);
        var account = player.Account;
        return
        [
            player.Control switch
            {
                PlayerControl.Keyboard => "Human (K)",
                PlayerControl.Mouse => "Human (M)",
                PlayerControl.Computer => "Computer",
                // [APPROX] Only in the remake (decision R9-D5 = C).
                PlayerControl.Gamepad => "Human (G)",
                // [APPROX] O3:2816–2865 leaves the buffer as it is for other control words; they do not occur.
                _ => "",
            },
            StatisticText.Int(account.Score),
            StatisticText.Int(unchecked(account.Score - account.Spent)),
            StatisticText.Int(Word(account.Wins)),
            StatisticText.Int(hits),
            StatisticText.Int(kills),
            StatisticText.Int(shots),
            shots == 0 ? Undefined : StatisticText.Int(Percent(Real(hits), Real(shots)).Trunc()) + "%",
            StatisticText.Str(Real(kills) / Real(game), 5, 2),
            shots == 0 ? Undefined : StatisticText.Str(Percent(Real(kills), Real(shots)), 3, 0) + "%",
            StatisticText.Int(fatalities),
            StatisticText.Str(Real(fatalities) / Real(game), 5, 1),
        ];
    }

    /// <summary>
    /// Values of the statistics of a team. [ORIGINAL] O3:3028–33FE: members (+0Fh), Trunc of the score sum, "YES"/"NO"
    /// for "all computers" (+0Eh), Str(average wins:3:1), Str(sums of hits, kills, shots:3:0), accuracy and kill rate as
    /// for a player ("Undefined" when the shot sum is 0), kills / game Str(:5:2), the average round sum Str(:5:1) and
    /// that / game Str(:5:1); the sums are those of <see cref="TeamSums"/>.
    /// </summary>
    /// <param name="sums">Sums of the team record.</param>
    /// <param name="members">Member count (+0Fh).</param>
    /// <param name="allComputers">"All computers" (+0Eh; also set for a team without members).</param>
    /// <param name="game">Number of the game (DS:47E2).</param>
    public static IReadOnlyList<string> ForTeam(StatisticTeamSums sums, int members, bool allComputers, int game)
    {
        var noShots = Real48.PascalEquals(sums.Shots, Real48.Zero);
        return
        [
            StatisticText.Int(members),
            StatisticText.Int(sums.Score.Trunc()),
            allComputers ? "YES" : "NO",
            StatisticText.Str(sums.Wins, 3, 1),
            StatisticText.Str(sums.Hits, 3, 0),
            StatisticText.Str(sums.Kills, 3, 0),
            StatisticText.Str(sums.Shots, 3, 0),
            noShots ? Undefined : StatisticText.Int(Percent(sums.Hits, sums.Shots).Trunc()) + "%",
            StatisticText.Str(sums.Kills / Real(game), 5, 2),
            noShots ? Undefined : StatisticText.Str(Percent(sums.Kills, sums.Shots), 3, 0) + "%",
            StatisticText.Str(sums.Fatalities, 5, 1),
            StatisticText.Str(sums.Fatalities / Real(game), 5, 1),
        ];
    }

    /// <summary>
    /// Sums of a team record. [ORIGINAL] O3:6713–6A79 (BOMB.OVR 0x0F19F): for every record of the team (record order) the
    /// score (+13h) and the words +68h..+70h are added as Real48; the round sum (+68h) and the wins (+6Ah) are then divided
    /// by the member count (not for a team without members).
    /// </summary>
    public static StatisticTeamSums TeamSums(IEnumerable<BattlePlayer> members)
    {
        ArgumentNullException.ThrowIfNull(members);
        Real48 score = default, fatalities = default, wins = default, hits = default, kills = default, shots = default;
        var count = 0;
        foreach (var p in members)
        {
            count++;
            score += Real48.FromInt32(p.Account.Score);
            fatalities += Real(Word(p.RoundSum));
            wins += Real(Word(p.Account.Wins));
            hits += Real(Word(p.Hits));
            kills += Real(Word(p.Kills));
            shots += Real(Word(p.Turns));
        }

        if (count != 0)
        {
            fatalities /= Real(count);
            wins /= Real(count);
        }

        return new StatisticTeamSums(score, fatalities, wins, hits, kills, shots);
    }

    private static Real48 Percent(Real48 part, Real48 whole) => part / whole * Hundred;

    private static Real48 Real(int value) => Real48.FromInt32(value);

    private static short Word(int value) => unchecked((short)value);
}

/// <summary>
/// The six Real48 sums of a team record (DS:4838 + 35h · t, +11h..+2Fh): score, average round sum (+68h), average wins,
/// hits, kills and shots.
/// </summary>
public readonly record struct StatisticTeamSums(Real48 Score, Real48 Fatalities, Real48 Wins, Real48 Hits, Real48 Kills,
    Real48 Shots);
