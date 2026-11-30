using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// A whole battle of a human against Mr. Stupid as the desktop plays it (player selection, battle records, rounds of
/// RoundGame/RoundPlay with the turns of TurnSession, shop, end result), without screens. Synthetic, no original data.
/// </summary>
public sealed class ComputerBattleTests
{
    private sealed class Rounds(TurboPascalRandom random) : IBattleRound
    {
        private Core.Playfield.Playfield? _last;

        public int Turns { get; private set; }

        public int Play(BattleRecords records, int game)
        {
            var round = RoundGame.Prepare(records, new PlayfieldOptions(records.Count, Wind: 2), random, _last);
            _last = round.Field;
            var session = new TurnSession(round.Field, round.Players, new TurnInput(), new TurnSettings(), null, random);
            var play = new RoundPlay(round.Field, round.Players, session, new RoundSettings(10, round.Wind.Value, 75, true),
                random, round.Start);
            foreach (var _ in play.Play(p =>
            {
                Turns++;
                var control = records[p.Number].Control;
                if (control != PlayerControl.Computer)
                {
                    p.Tank.Aim(45, 230);               // the human always fires the same shot
                    return new TurnOutcome();
                }

                foreach (var __ in session.Play(p.Number, control))
                {
                }

                return new TurnOutcome();
            }))
            {
            }

            round.Finish();
            return play.WinnerTeam;
        }
    }

    [Fact]
    public void A_battle_against_Mr_Stupid_runs_to_the_end_result()
    {
        var random = new TurboPascalRandom(0x2468ACE0);
        var roster = new PlayerRoster { Players = 2 };
        roster[2].Control = PlayerControl.Computer;
        roster[2].Name = "Mr. Stupid";
        var setup = roster.Start(random.Next);
        Assert.NotNull(setup.Players[1].Computer);

        var records = BattleRecords.FromSetup(setup);
        RoundGame.InitializeRecords(records);
        var rounds = new Rounds(random);
        var battle = new BattleSequence(records, 3, false, random, rounds, ItemCatalog.Original, computersCanBuy: true);

        var step = battle.Start();
        var steps = 0;
        while (step.Kind != BattleStepKind.Finished && steps++ < 100)
        {
            if (step.Kind == BattleStepKind.Shop)
                new Shop(records[step.Record].Account, ItemCatalog.Original).Done();
            step = battle.Continue();
        }

        Assert.Equal(BattleStepKind.Finished, step.Kind);
        Assert.Equal(4, battle.Game);
        Assert.True(rounds.Turns > 0);
        Assert.InRange(records.InOrder.Sum(r => r.Account.Wins), 0, 3);   // at most one winner per game
        // The intelligence still reads its own record after all shuffles and sorts.
        var computer = records.InOrder.Single(r => r.Control == PlayerControl.Computer);
        Assert.Equal(records.NumberOf(computer), computer.Computer!.Player);
    }
}
