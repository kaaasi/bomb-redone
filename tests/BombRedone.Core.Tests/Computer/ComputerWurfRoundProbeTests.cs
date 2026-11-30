using static BombRedone.Core.Tests.Computer.ComputerRoundProbeTests;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Computer turns, whole rounds and two games with Lobber, Windless Wit and Wind Master against the probe
/// computer_wurf.py zug, runde and folge (docs/analyse/computer.md section 9.5): the checks of
/// <see cref="ComputerRoundProbeTests"/> with these kinds.
/// </summary>
public sealed class ComputerWurfRoundProbeTests
{
    /// <summary>Without the Twanger cases (kind 5 in the probe): Twanger belongs to spur computer-sicht (R4-D7).</summary>
    public static TheoryData<TurnCase> Turns => Data(ComputerWurfRoundProbeData.Turns.Where(t => !HasTwanger(t.Computers)));

    public static TheoryData<RoundCase> Rounds => Data(ComputerWurfRoundProbeData.Rounds.Where(r => !HasTwanger(r.Computers)));

    public static TheoryData<BattleCase> Battles => Data(ComputerWurfRoundProbeData.Battles);

    [Theory]
    [MemberData(nameof(Turns))]
    public void A_computer_turn_matches_the_original(TurnCase c) => CheckTurn(c);

    [Theory]
    [MemberData(nameof(Rounds))]
    public void A_round_with_these_computers_matches_the_original(RoundCase c) =>
        CheckRound(c, ComputerWurfRoundProbeData.Points);

    [Theory]
    [MemberData(nameof(Battles))]
    public void Two_games_with_these_computers_match_the_original(BattleCase c) =>
        CheckBattle(c, ComputerWurfRoundProbeData.BattlePoints);

    [Fact]
    public void The_cases_cover_each_kind_walls_and_a_human()
    {
        // computer_wurf.py: kinds 1 (Lobber), 4 (Windless Wit), 6 (Wind Master) in turns, rounds and games.
        foreach (var kind in new[] { ":1", ":4", ":6" })
        {
            Assert.Contains(ComputerWurfRoundProbeData.Turns, t => t.Computers.Contains(kind, StringComparison.Ordinal));
            Assert.Contains(ComputerWurfRoundProbeData.Rounds, r => r.Computers.Contains(kind, StringComparison.Ordinal));
        }

        Assert.Equal([0, 1, 2, 3], ComputerWurfRoundProbeData.Rounds.Select(r => r.Wall).Distinct().Order());
        Assert.Contains(ComputerWurfRoundProbeData.Rounds, r => r.Turns != "-");
        Assert.All(ComputerWurfRoundProbeData.Rounds, r => Assert.Equal("ok", r.Status));
        Assert.All(ComputerWurfRoundProbeData.Battles, r => Assert.Equal("ok", r.Status));
    }

    private static bool HasTwanger(string computers) =>
        computers.Split(' ').Any(x => x.EndsWith(":5", StringComparison.Ordinal));

    private static TheoryData<T> Data<T>(IEnumerable<T> items)
    {
        var data = new TheoryData<T>();
        foreach (var item in items)
            data.Add(item);
        return data;
    }
}
