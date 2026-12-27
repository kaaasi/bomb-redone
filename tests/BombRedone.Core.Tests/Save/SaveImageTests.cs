using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Formats;

namespace BombRedone.Core.Tests.Save;

/// <summary>State of the battle ↔ saved game, with synthetic records (no original data).</summary>
public sealed class SaveImageTests
{
    private static BattleRecords Battle(TurboPascalRandom random)
    {
        var human = new BattlePlayer(new PlayerAccount(2, "Anna"), PlayerControl.Keyboard, null, 2)
        {
            Alive = true, Weapon = 3, Guidance = 1, GuidanceTarget = 3, Hits = 4, Kills = 1, RoundSum = 7, Turns = 12,
            RoundsStarted = 2,
        };
        human.Account.Score = 4500;
        human.Account.Spent = 1000;
        human.Account.Wins = 2;
        human.Account.SetStock(ItemKind.Weapon, 1, 30);
        human.Account.SetStock(ItemKind.Guidance, 1, 2);
        human.Account.SetStock(ItemKind.Defense, 2, 150);
        var computer = new BattlePlayer(new PlayerAccount(5, "Lobber"), PlayerControl.Computer, 2, 5)
        {
            Computer = Intelligence.Create(ComputerKind.Lobber, 2, random),
        };
        return new BattleRecords([human, computer]);
    }

    private static readonly SaveGlobals Globals = new()
    {
        LastImpactSize = 10, Game = 3, RoundWind = 2, RoundPass = 4, RoundWall = 2, PlayerToMove = 1,
        RoundWallStopsOrBounces = true, WindValue = -45, CrumblePercent = 30, GamesToPlay = 10, Wind = 5, Wall = 5,
        Background = 9, BackgroundMask = 0xFFFF, SoundEffects = true, ShotTrail = true, TanksFall = true,
        ComputersBuy = true,
    };

    /// <summary>[APPROX] Only in the remake (R9-D5 = C): the control 4 is saved and read; no intelligence follows it.</summary>
    [Fact]
    public void A_gamepad_player_is_saved_and_loaded()
    {
        var records = new BattleRecords([
            new BattlePlayer(new PlayerAccount(1, "Anna"), PlayerControl.Gamepad, null, 1),
            new BattlePlayer(new PlayerAccount(2, "Ben"), PlayerControl.Mouse, null, 2)]);
        var image = SaveImage.ForBattle(records, Globals, new byte[SaveImage.TeamTableSize]);
        Assert.Equal(SavedGame.SizeFor(2, 0), image.ToBytes().Length);
        var loaded = SaveImage.Load(image.ToSavedGame(), new TurboPascalRandom(1));
        Assert.Equal([PlayerControl.Gamepad, PlayerControl.Mouse], loaded.Records.InOrder.Select(r => r.Control));
        Assert.Equal(image.ToBytes(), loaded.ToBytes());
    }

    [Fact]
    public void A_new_battle_is_saved_with_the_layout_of_the_original()
    {
        var random = new TurboPascalRandom(1);
        var records = Battle(random);
        var image = SaveImage.ForBattle(records, Globals, new byte[SaveImage.TeamTableSize]);

        var game = image.ToSavedGame();

        Assert.Equal(SavedGame.SizeFor(2, 1), image.ToBytes().Length);
        Assert.Equal(2, game.Globals.PlayerCount);
        Assert.Equal(3, game.Globals.CurrentGame);
        Assert.Equal(-45, game.Globals.WindValue);
        Assert.True(game.Globals.ComputersBuy);
        var a = game.Players[0].Record;
        Assert.Equal((1, "Anna", 4500, 1000, 2), (a.Number, a.Name, a.Score, a.Spent, a.GamesWon));
        Assert.Equal((3, 1, 3, 4, 1, 7, 12, 2), (a.SelectedWeapon, a.GuidanceMode, a.GuidanceTarget, a.Hits, a.Kills,
            a.RoundSum, a.Turns, a.RoundsStarted));
        Assert.Equal((30, 2, 150), (a.Weapon(1), a.Guidance(1), a.Defense(2)));
        Assert.Equal(1, a.TakesTurns);
        Assert.Equal(2, a.Team);
        // Colour divisors of player 2 (O2:0216) and energy 100 of a new record.
        Assert.Equal((0x7FFF, 1, 0x7FFF), (a.ColorDivisor(0), a.ColorDivisor(1), a.ColorDivisor(2)));
        Assert.Equal(100, a.Energy);
        var c = game.Players[1];
        Assert.True(c.IsComputer);
        Assert.Equal((2, 2), (c.Intelligence!.Kind, c.Intelligence.PlayerNumber));
        Assert.Equal(records[2].Computer!.Decision, c.Intelligence.Choice);
    }

    [Fact]
    public void Loading_rebuilds_the_battle_and_saving_again_gives_the_same_bytes()
    {
        var records = Battle(new TurboPascalRandom(1));
        var image = SaveImage.ForBattle(records, Globals, Enumerable.Range(0, SaveImage.TeamTableSize).Select(i => (byte)i).ToArray());
        image.SetRoundFields(records[1], new SaveRoundFields(292, 112, 271, 44, -1, 99, 6));
        var bytes = image.ToBytes();

        var loaded = SaveImage.Load(SavedGame.Read(bytes), new TurboPascalRandom(7));

        Assert.Equal(bytes, loaded.ToBytes());
        Assert.Equal(Globals, loaded.Globals);
        var human = loaded.Records[1];
        Assert.Equal((2, "Anna", 4500, 1000, 2), (human.Account.Number, human.Name, human.Account.Score, human.Account.Spent,
            human.Account.Wins));
        Assert.Equal(new SaveRoundFields(292, 112, 271, 44, -1, 99, 6), loaded.RoundFields(human));
        Assert.Equal(5, loaded.Records[2].Account.Number);
        Assert.Equal(ComputerKind.Lobber, loaded.Records[2].Computer!.Kind);
    }

    [Fact]
    public void Loading_draws_the_init_of_every_computer_and_keeps_the_stored_decision()
    {
        var records = Battle(new TurboPascalRandom(1));
        records[2].Computer!.Decision = 4;
        var bytes = SaveImage.ForBattle(records, Globals, new byte[SaveImage.TeamTableSize]).ToBytes();
        var random = new TurboPascalRandom(0xDEADBEEF);
        var expected = new TurboPascalRandom(0xDEADBEEF);
        _ = Intelligence.Create(ComputerKind.Lobber, 2, expected);

        var loaded = SaveImage.Load(SavedGame.Read(bytes), random);

        Assert.Equal(expected.Seed, random.Seed);
        Assert.Equal(4, loaded.Records[2].Computer!.Decision);
    }

    [Fact]
    public void Saving_writes_the_records_in_their_current_order_with_the_position_as_number()
    {
        var records = Battle(new TurboPascalRandom(1));
        var image = SaveImage.ForBattle(records, Globals, new byte[SaveImage.TeamTableSize]);

        records.Swap(1, 2);
        var game = image.ToSavedGame();

        Assert.Equal(["Lobber", "Anna"], game.Players.Select(p => p.Record.Name));
        Assert.Equal([1, 2], game.Players.Select(p => (int)p.Record.Number));
        Assert.Equal(1, game.Players[0].Intelligence!.PlayerNumber);
    }

    [Fact]
    public void Loaded_bytes_the_battle_does_not_model_are_kept()
    {
        var records = Battle(new TurboPascalRandom(1));
        var bytes = SaveImage.ForBattle(records, Globals with { RoundPlayerHelper = 0x6553, Unknown47E8 = 0x2072 },
            new byte[SaveImage.TeamTableSize]).ToBytes();
        // Unrelated memory behind the name and in an unread byte of the record, a Boolean byte other than 1.
        var record = SavedGame.HeaderSize + SavedGameGlobals.Size;
        bytes[record + 0x0C] = 0x55;
        bytes[record + 0x25] = 0x00;
        bytes[record + 0x5A + 3] = 0x00;
        bytes[SavedGame.HeaderSize + 40] = 0x02;

        var loaded = SaveImage.Load(SavedGame.Read(bytes), new TurboPascalRandom(3));

        Assert.Equal(bytes, loaded.ToBytes());
    }

    [Fact]
    public void Changes_of_the_battle_after_loading_are_saved()
    {
        var bytes = SaveImage.ForBattle(Battle(new TurboPascalRandom(1)), Globals, new byte[SaveImage.TeamTableSize]).ToBytes();
        var loaded = SaveImage.Load(SavedGame.Read(bytes), new TurboPascalRandom(3));

        loaded.Records[1].Account.Score += 1500;
        loaded.Records[1].Account.Wins++;
        loaded.Records[1].Account.Name = "Bert";
        loaded.Globals = loaded.Globals with { Game = 4 };
        loaded.SetEnergy(100);
        var game = loaded.ToSavedGame();

        Assert.Equal((6000, 3, "Bert"), (game.Players[0].Record.Score, (int)game.Players[0].Record.GamesWon,
            game.Players[0].Record.Name));
        Assert.Equal(4, game.Globals.CurrentGame);
        Assert.All(game.Players, p => Assert.Equal(100, p.Record.Energy));
    }
    [Fact]
    public void The_team_table_of_a_new_battle_holds_names_flags_and_member_counts()
    {
        var setup = new GameSetup(
        [
            new PlayerSetup(1, "Anna", PlayerControl.Keyboard, null, 1),
            new PlayerSetup(2, "Lobber", PlayerControl.Computer, 2, 2),
            new PlayerSetup(3, "Shooter", PlayerControl.Computer, 1, 2),
        ], AllComputers: false)
        {
            Teams = [new TeamSetup(1, "Humans", [1]), new TeamSetup(2, "Crazy CPUs and more", [2, 3])],
        };

        var table = SaveImage.TeamTableFor(setup);
        var image = SaveImage.ForBattle(BattleRecords.FromSetup(setup), new SaveGlobals { TeamPlay = true }, table);
        var read = image.ToSavedGame().Teams.Teams;

        Assert.Equal("Humans", image.TeamName(1));
        Assert.Equal("Crazy CPUs an", image.TeamName(2));
        Assert.Equal("", image.TeamName(3));
        Assert.Equal((false, (short)1), (read[1].AllComputers, read[1].MemberCount));
        Assert.Equal((true, (short)2), (read[2].AllComputers, read[2].MemberCount));
    }
}
