using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// Battles of computers only, with random kinds, player numbers, walls and winds: no planning ends in a runtime error
/// (#467, decision R8-D2). Synthetic, no original data.
/// </summary>
public sealed class ComputerRandomBattlesTests
{
    [Fact]
    public void Random_battles_of_all_kinds_never_end_in_a_runtime_error()
    {
        for (uint battle = 0; battle < 40; battle++)
            Assert.NotEmpty(Play(battle));
    }

    /// <summary>
    /// The battles of <c>Play(0..4999)</c> that ended in runtime error 200 before R8-D2 (review of #470): each has a planning
    /// with a divisor of 0.
    /// </summary>
    [Theory]
    [InlineData(166)]
    [InlineData(580)]
    [InlineData(1666)]
    [InlineData(2434)]
    [InlineData(2714)]
    [InlineData(3661)]
    [InlineData(4024)]
    [InlineData(4197)]
    [InlineData(4947)]
    public void Battles_with_a_zero_divisor_come_to_their_end(uint battle) => Assert.NotEmpty(Play(battle));

    /// <summary>One battle of two games; the trace holds the plan, the record and the generator after every turn.</summary>
    internal static string Play(uint number)
    {
        var random = new TurboPascalRandom(number * 0x9E3779B1 + 1);
        var players = random.Next(9) + 2;
        var roster = new PlayerRoster { Players = players };
        for (var i = 1; i <= players; i++)
        {
            roster[i].Control = PlayerControl.Computer;
            roster[i].Name = ComputerOpponents.Names[random.Next(ComputerOpponents.IntelligenceCount) + 1];
        }

        var records = BattleRecords.FromSetup(roster.Start(random.Next));
        RoundGame.InitializeRecords(records);
        var trace = new StringBuilder();
        var battle = new BattleSequence(records, 2, false, random, new Rounds(random, trace), ItemCatalog.Original,
            computersCanBuy: true);
        var step = battle.Start();
        for (var steps = 0; step.Kind != BattleStepKind.Finished; steps++)
        {
            Assert.True(steps < 100);
            if (step.Kind == BattleStepKind.Shop)
                new Shop(records[step.Record].Account, ItemCatalog.Original).Done();
            step = battle.Continue();
        }

        return Convert.ToHexString(SHA256.HashData(Encoding.ASCII.GetBytes(trace.ToString())));
    }

    private sealed class Rounds(TurboPascalRandom random, StringBuilder trace) : IBattleRound
    {
        private Core.Playfield.Playfield? _last;

        public int Play(BattleRecords records, int game)
        {
            var options = new PlayfieldOptions(records.Count, PlayfieldOptions.RandomWall, Wind: PlayfieldOptions.RandomWind);
            var round = RoundGame.Prepare(records, options, random, _last);
            _last = round.Field;
            var session = new TurnSession(round.Field, round.Players, new TurnInput(), new TurnSettings(), null, random);
            var play = new RoundPlay(round.Field, round.Players, session, new RoundSettings(10, round.Wind.Value, 75, true),
                random, round.Start);
            foreach (var _ in play.Play(p =>
            {
                foreach (var __ in session.Play(p.Number, PlayerControl.Computer))
                {
                }

                var t = p.Tank;
                trace.Append(CultureInfo.InvariantCulture, $"{p.Number}:{t.Angle},{t.Power},{t.Direction},{t.Weapon},")
                    .Append(CultureInfo.InvariantCulture, $"{t.Energy},{random.Seed:X8};");
                return new TurnOutcome();
            }))
            {
            }

            round.Finish();
            return play.WinnerTeam;
        }
    }
}
