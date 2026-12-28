using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Turn;

/// <summary>
/// A tank without a usable weapon at the start of its turn gets one Baby Missile (weapon 1): no stock at all (#472, R8-D3)
/// or only the laser with at most 100 (R9-D1). Everything else stays as in the original. Synthetic, no original data.
/// </summary>
public sealed class TurnWithoutWeaponTests
{
    private const int BabyMissile = 1;
    private const int MaxWaits = 20_000;
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Runs the action on a thread of its own: the endless loops of #472 never yield, so only a limit from outside turns
    /// them into a failed test.
    /// </summary>
    internal static void WithTimeLimit(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception e)
            {
                error = e;
            }
        })
        { IsBackground = true };
        thread.Start();
        Assert.True(thread.Join(Limit), "The turn hangs.");
        if (error is not null)
            throw new InvalidOperationException("The turn failed: " + error.Message, error);
    }

    private static (TurnSession Session, TurnInput Input, TurnPlayer Player) Create(int weapon,
        params (int Weapon, int Stock)[] stocks)
    {
        var random = new TurboPascalRandom(0x12345678);
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, 0, 0, 0xFFFF, 2, false), random);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        SetStocks(players[0].Tank, stocks);
        players[0].Tank.Weapon = weapon;
        var input = new TurnInput();
        return (new TurnSession(field, players, input, new TurnSettings(), null, random), input, players[0]);
    }

    private static void SetStocks(PlayfieldTank tank, params (int Weapon, int Stock)[] stocks)
    {
        Array.Clear(tank.Stock);
        foreach (var (w, stock) in stocks)
            tank.Stock[w] = stock;
    }

    private static void SetEnergy(PlayfieldTank tank, int energy) =>
        typeof(PlayfieldTank).GetProperty(nameof(PlayfieldTank.Energy))!.SetValue(tank, energy);

    private static int[] Stocks(params (int Weapon, int Stock)[] stocks)
    {
        var expected = new int[TurnPlayer.Weapons];
        foreach (var (w, stock) in stocks)
            expected[w] = stock;
        return expected;
    }

    /// <summary>Plays the turn of player 1 with Space held; every poll without a fire command counts as a wait.</summary>
    private static void FireWithTheKeyboard(TurnSession session, TurnInput input)
    {
        input[Scancode.Space] = true;
        var waits = 0;
        foreach (var _ in session.Play(1, PlayerControl.Keyboard))
            Assert.True(++waits < MaxWaits, "The turn never ends.");
    }

    public static TheoryData<int, int> Unusable
    {
        get
        {
            var data = new TheoryData<int, int>();
            foreach (var laser in (int[])[0, 1, 99, 100])
            {
                foreach (var chosen in (int[])[0, 1, TurnPlayer.Laser, 17])
                    data.Add(laser, chosen);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Unusable))]
    public void Without_a_usable_weapon_the_tank_gets_one_baby_missile(int laser, int chosen) => WithTimeLimit(() =>
    {
        var (session, input, player) = Create(chosen, (TurnPlayer.Laser, laser));
        session.Begin(1);
        Assert.Equal(BabyMissile, player.Tank.Weapon);
        Assert.Equal(Stocks((BabyMissile, 1), (TurnPlayer.Laser, laser)), player.Tank.Stock);

        FireWithTheKeyboard(session, input);
        Assert.Equal([TurnCommand.Fire], session.Commands);
        Assert.Equal(BabyMissile, player.Tank.Weapon);
        Assert.Equal(Stocks((BabyMissile, 1), (TurnPlayer.Laser, laser)), player.Tank.Stock);
    });

    /// <summary>
    /// A stock below 0 is no weapon either, and the missile is one, not one more (#466, review of #481). The other negative
    /// stocks stay.
    /// </summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void A_negative_stock_is_no_weapon(bool all) => WithTimeLimit(() =>
    {
        (int Weapon, int Stock)[] stocks = all
            ? [.. Enumerable.Range(0, TurnPlayer.Weapons).Select(w => (w, -3))]
            : [(BabyMissile, -5)];
        var (session, input, player) = Create(BabyMissile, stocks);
        var expected = Stocks(stocks);
        expected[BabyMissile] = 1;
        session.Begin(1);
        Assert.Equal(BabyMissile, player.Tank.Weapon);
        Assert.Equal(expected, player.Tank.Stock);

        FireWithTheKeyboard(session, input);
        Assert.Equal([TurnCommand.Fire], session.Commands);
        Assert.Equal(expected, player.Tank.Stock);
    });

    /// <summary>The laser counts from 101 (O7:0EF7 passes it over up to 100): nothing is given.</summary>
    [Theory]
    [InlineData(101)]
    [InlineData(1000)]
    public void A_usable_laser_stays_the_only_weapon(int laser) => WithTimeLimit(() =>
    {
        var (session, input, player) = Create(BabyMissile, (TurnPlayer.Laser, laser));
        session.Begin(1);
        Assert.Equal(TurnPlayer.Laser, player.Tank.Weapon);
        FireWithTheKeyboard(session, input);
        Assert.Equal([TurnCommand.Fire], session.Commands);
        Assert.Equal(Stocks((TurnPlayer.Laser, laser)), player.Tank.Stock);
    });

    public static TheoryData<int, int> OtherWeapons
    {
        get
        {
            var data = new TheoryData<int, int>();
            for (var w = 0; w < TurnPlayer.Weapons; w++)
            {
                if (w == TurnPlayer.Laser)
                    continue;
                data.Add(w, 0);
                data.Add(w, 50);
            }

            return data;
        }
    }

    /// <summary>One piece of any other weapon is enough, with and without a laser remainder: nothing is given.</summary>
    [Theory]
    [MemberData(nameof(OtherWeapons))]
    public void A_single_other_weapon_stays_the_only_one(int weapon, int laser) => WithTimeLimit(() =>
    {
        // Chosen is the weapon after it, so the search of the original goes once round and meets a laser remainder first;
        // the turn then passes the laser over (O7:0EF7).
        var (session, input, player) = Create((weapon + 1) % TurnPlayer.Weapons, (weapon, 1), (TurnPlayer.Laser, laser));
        session.Begin(1);
        var found = laser > 0 ? TurnPlayer.Laser : weapon;
        Assert.Equal(found, player.Tank.Weapon);
        FireWithTheKeyboard(session, input);
        Assert.Equal(TurnCommand.Fire, session.Commands[^1]);
        Assert.Equal(weapon, player.Tank.Weapon);
        Assert.Equal(Stocks((weapon, 1), (TurnPlayer.Laser, laser)), player.Tank.Stock);
    });

    /// <summary>
    /// Computers of all seven kinds in a round without any other weapon: every turn ends with the shot of the missile it
    /// got, the stock is empty again afterwards and the laser remainder stays.
    /// </summary>
    [Theory]
    [MemberData(nameof(KindsAndRemainders))]
    public void Computers_shoot_the_missile_they_got(ComputerKind kind, int laser, WallKind wall) => WithTimeLimit(() =>
    {
        const int turns = 8;
        var random = new TurboPascalRandom(0x2468ACE1);
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, (int)wall, 0, 0xFFFF, 2, false), random);
        Assert.Equal(wall, field.Wall);
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
        {
            SetStocks(p.Tank, (TurnPlayer.Laser, laser));
            p.Computer = Intelligence.Create(kind, p.Number, random);
        }

        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(), null, random);
        var play = new RoundPlay(field, players, session, new RoundSettings(10, 0, 75, true), random,
            new StartPlayer(1, 1));
        var shots = 0;
        foreach (var point in play.Play(p =>
        {
            // The round goes on until all turns are played, whoever was hit.
            foreach (var q in players)
                SetEnergy(q.Tank, 100);
            Assert.Equal(Stocks((BabyMissile, 1), (TurnPlayer.Laser, laser)), p.Tank.Stock);
            var waits = 0;
            foreach (var _ in session.Play(p.Number, PlayerControl.Computer))
                Assert.True(++waits < MaxWaits, "The turn never ends.");
            Assert.Equal(TurnCommand.Fire, session.Commands[^1]);
            Assert.Equal(BabyMissile, p.Tank.Weapon);
            return shots++ < turns ? new TurnOutcome() : null;
        }))
        {
            if (point.Kind == RoundPointKind.AfterShot)
                Assert.Equal(Stocks((TurnPlayer.Laser, laser)), players[play.ToMove - 1].Tank.Stock);
        }

        Assert.True(shots > 0);
    });

    public static TheoryData<ComputerKind, int, WallKind> KindsAndRemainders
    {
        get
        {
            var data = new TheoryData<ComputerKind, int, WallKind>();
            foreach (var kind in Enum.GetValues<ComputerKind>().Where(k => (int)k is >= 1 and <= 7))
            {
                foreach (var laser in (int[])[0, 1, 99, 100])
                {
                    // Both helpers of Lob & Shoot and both plans of the Twanger depend on the wall.
                    data.Add(kind, laser, WallKind.Elastic);
                    data.Add(kind, laser, WallKind.None);
                }
            }

            return data;
        }
    }
}
