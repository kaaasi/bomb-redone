using System.Globalization;
using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Setup;

namespace BombRedone.Core.Tests.Computer;

/// <summary>
/// The shop of the computer players against the original O3:0E1F run in the probe (computer.py einkauf,
/// docs/analyse/computer.md section 7): who enters, what each decision buys, and the endless loop with much money.
/// </summary>
public sealed class ComputerShoppingTests
{
    public sealed record ShopCase(int Nr, int Players, string Computers, bool ComputersCanBuy, string Status, string Before,
        string After)
    {
        public override string ToString() => $"shop {Nr}";
    }

    public static TheoryData<ShopCase> Shops
    {
        get
        {
            var data = new TheoryData<ShopCase>();
            foreach (var c in ComputerProbeData.Shops)
                data.Add(c);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Shops))]
    public void The_shop_after_a_game_matches_the_original(ShopCase c)
    {
        var decisions = c.Computers.Split(' ').Select(x => x.Split(':'))
            .ToDictionary(x => int.Parse(x[0], CultureInfo.InvariantCulture), x => int.Parse(x[1], CultureInfo.InvariantCulture));
        var before = c.Before.Split(' ');
        var records = new BattleRecords(Enumerable.Range(1, c.Players).Select(i =>
        {
            var account = new PlayerAccount(i, PlayerSlot.DefaultName(i));
            SetAccount(account, before[i - 1]);
            var computer = decisions.TryGetValue(i, out var d);
            Intelligence? brain = null;
            if (computer)
            {
                brain = new MrStupid(i, new TurboPascalRandom(0));
                brain.Decision = d;
            }

            return new BattlePlayer(account, computer ? PlayerControl.Computer : PlayerControl.Keyboard, computer ? 1 : null, i)
            {
                Computer = brain,
            };
        }));

        var status = "ok";
        try
        {
            foreach (var n in records.ShopVisits(ItemCatalog.Original, c.ComputersCanBuy).ToList())
            {
                var player = records[n];
                var shop = new Shop(player.Account, ItemCatalog.Original);
                if (player.Control == PlayerControl.Computer)
                    ComputerShopping.Visit(shop, player.Computer!.Decision);
                else
                    shop.Done();          // Esc
            }
        }
        catch (InvalidOperationException e) when (e.Message.StartsWith("[APPROX]", StringComparison.Ordinal))
        {
            status = "hang";
        }

        Assert.Equal(c.Status, status);
        if (status == "ok")
            Assert.Equal(c.After, string.Join(" ", records.InOrder.Select((p, i) => Text(i + 1, p.Account))));
    }

    [Fact]
    public void The_battle_lets_computers_shop_without_a_step_of_their_own()
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i => new BattlePlayer(
            new PlayerAccount(i, PlayerSlot.DefaultName(i)) { Score = 60000 }, PlayerControl.Computer, 1, i)
        {
            Computer = new MrStupid(i, new TurboPascalRandom(0)) { Decision = 3 },
        }));
        foreach (var p in records.InOrder)
            p.Account.SetStock(ItemKind.Weapon, 1, 30);    // O2:0216: 30 Incinerators, tile 1 is not wanted
        var battle = new BattleSequence(records, 2, false, new TurboPascalRandom(5), new NoRound(), ItemCatalog.Original,
            computersCanBuy: true);

        Assert.Equal(BattleStepKind.Rating, battle.Start().Kind);
        Assert.Equal(BattleStepKind.Wipe, battle.Continue().Kind);
        // Decision 3 with 60000: six bundles of the laser (probe einkauf case 13).
        Assert.All(records.InOrder, p => Assert.Equal(6000, p.Account.Stock(ItemKind.Weapon, 5)));
        Assert.All(records.InOrder, p => Assert.Equal(60000, p.Account.Spent));
    }

    [Fact]
    public void Between_two_rounds_only_the_shuffle_draws_Random_also_with_computers_shopping()
    {
        // Probe computer.py folge: RandSeed at the end of round 1 = after rating and shop = before the next shuffle.
        BattleRecords Make() => new(Enumerable.Range(1, 3).Select(i => new BattlePlayer(
            new PlayerAccount(i, PlayerSlot.DefaultName(i)) { Score = 30000 }, PlayerControl.Computer, 1, i)
        {
            Computer = new MrStupid(i, new TurboPascalRandom(0)) { Decision = i },
        }));
        var random = new TurboPascalRandom(0x12345678);
        var battle = new BattleSequence(Make(), 2, false, random, new NoRound(), ItemCatalog.Original, computersCanBuy: true);
        battle.Start();
        var afterRound = random.Seed;
        Assert.Equal(BattleStepKind.Wipe, battle.Continue().Kind);
        Assert.Equal(afterRound, random.Seed);
        Assert.Contains(battle.Records.InOrder, p => p.Account.Spent > 0);

        battle.Continue();                                  // game 2: shuffle, round
        var expected = new TurboPascalRandom(afterRound);
        Make().Shuffle(expected);
        Assert.Equal(expected.Seed, random.Seed);
    }

    [Fact]
    public void Without_the_option_or_with_decision_0_a_computer_never_shops()
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i => new BattlePlayer(
            new PlayerAccount(i, PlayerSlot.DefaultName(i)) { Score = 60000 }, PlayerControl.Computer, 1, i)
        {
            Computer = new MrStupid(i, new TurboPascalRandom(0)) { Decision = i == 1 ? 0 : 2 },
        }));
        Assert.Empty(records.ShopVisits(ItemCatalog.Original, computersCanBuy: false));
        Assert.Equal([2], records.ShopVisits(ItemCatalog.Original, computersCanBuy: true));
    }

    [Fact]
    public void The_swap_writes_the_new_record_number_into_the_intelligence()
    {
        var records = new BattleRecords(Enumerable.Range(1, 3).Select(i => new BattlePlayer(
            new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Computer, 1, i)
        {
            Computer = new MrStupid(i, new TurboPascalRandom(0)),
        }));
        var first = records[1].Computer!;
        records.Swap(1, 3);
        Assert.Same(first, records[3].Computer);
        Assert.Equal([1, 2, 3], records.InOrder.Select(p => p.Computer!.Player));
    }

    private sealed class NoRound : IBattleRound
    {
        public int Play(BattleRecords records, int game) => 0;
    }

    private static readonly (ItemKind Kind, int Index)[] Fields =
    [
        .. Enumerable.Range(0, 18).Select(w => (ItemKind.Weapon, w)), (ItemKind.Guidance, 0), (ItemKind.Guidance, 1),
        (ItemKind.Defense, 0), (ItemKind.Defense, 1), (ItemKind.Defense, 2),
    ];

    private static void SetAccount(PlayerAccount a, string text)
    {
        var parts = text[(text.IndexOf(':', StringComparison.Ordinal) + 1)..].Split('/');
        a.Score = int.Parse(parts[0], CultureInfo.InvariantCulture);
        a.Spent = int.Parse(parts[1], CultureInfo.InvariantCulture);
        var stocks = parts[2].Split(',').Select(x => int.Parse(x, CultureInfo.InvariantCulture)).ToArray();
        for (var k = 0; k < Fields.Length; k++)
            a.SetStock(Fields[k].Kind, Fields[k].Index, stocks[k]);
    }

    private static string Text(int i, PlayerAccount a) => string.Create(CultureInfo.InvariantCulture,
        $"{i}:{a.Score}/{a.Spent}/{string.Join(",", Fields.Select(f => a.Stock(f.Kind, f.Index)))}");
}
