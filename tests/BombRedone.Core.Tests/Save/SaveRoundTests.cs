using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;

namespace BombRedone.Core.Tests.Save;

/// <summary>
/// The remains of a round in the save image (<see cref="SaveImage.TakeRound"/>): tank fields per record in the order of
/// the game, wind and wall of the round in the globals. Synthetic, no original data.
/// </summary>
public sealed class SaveRoundTests
{
    private static BattleRecords Records(int players) => new(Enumerable.Range(1, players).Select(i =>
        new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));

    private static (SaveImage Image, RoundGame Game) Round(int players, PlayfieldOptions options, uint seed)
    {
        var records = Records(players);
        RoundGame.InitializeRecords(records);
        var image = SaveImage.ForBattle(records, new SaveGlobals { Wall = options.Wall, Wind = options.Wind },
            new byte[SaveImage.TeamTableSize]);
        records.Shuffle(new TurboPascalRandom(seed));
        var game = RoundGame.Prepare(records, options, new TurboPascalRandom(seed));
        return (image, game);
    }

    [Theory]
    [InlineData(2, 0x12345678u)]
    [InlineData(5, 0x0BADF00Du)]
    public void The_tank_of_each_record_goes_into_its_record(int players, uint seed)
    {
        var (image, game) = Round(players, new PlayfieldOptions(players, Wall: 2, Wind: 3), seed);
        game.Players[0].Tank.Aim(130, 512);

        image.TakeRound(game);

        for (var i = 0; i < players; i++)
        {
            var tank = game.Players[i].Tank;
            Assert.Equal(new SaveRoundFields(tank.X, tank.Y, tank.Power, tank.Angle, tank.Direction, tank.Energy,
                tank.Field5E), image.RoundFields(image.Records.InOrder[i]));
        }

        Assert.Equal((130, 512), (image.RoundFields(image.Records.InOrder[0]).TurretAngle,
            image.RoundFields(image.Records.InOrder[0]).Power));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 4)]
    [InlineData(4, 0)]
    [InlineData(PlayfieldOptions.RandomWall, PlayfieldOptions.RandomWind)]
    public void Wind_and_wall_of_the_round_go_into_the_globals(int wall, int wind)
    {
        var (image, game) = Round(3, new PlayfieldOptions(3, Wall: wall, Wind: wind), 0x0C0FFEEu);

        image.TakeRound(game);

        var g = image.Globals;
        Assert.Equal((game.Wind.Level, game.Wind.Value), (g.RoundWind, g.WindValue));
        Assert.Equal((int)game.Field.Wall, g.RoundWall);
        Assert.Equal(game.Field.Wall is WallKind.Sticky or WallKind.Elastic or WallKind.Accelerate, g.RoundWallStopsOrBounces);
        Assert.Equal(game.Field.Wall == WallKind.Warp, g.RoundWallWarps);
        Assert.Equal((wall, wind), (g.Wall, g.Wind));
    }

    [Fact]
    public void The_saved_file_holds_the_round()
    {
        var (image, game) = Round(2, new PlayfieldOptions(2, Wind: 2), 7);

        image.TakeRound(game);
        var saved = image.ToSavedGame();

        Assert.Equal(game.Wind.Value, (int)saved.Globals.WindValue);
        for (var i = 0; i < 2; i++)
        {
            var tank = game.Players[i].Tank;
            var record = saved.Players[i].Record;
            Assert.Equal((tank.X, tank.Y, tank.Energy), ((int)record.TankX, (int)record.TankY, (int)record.Energy));
        }
    }

    [Fact]
    public void A_round_with_other_players_is_refused()
    {
        var (image, _) = Round(2, new PlayfieldOptions(2), 1);
        var (_, other) = Round(3, new PlayfieldOptions(3), 1);

        Assert.Throws<ArgumentException>(() => image.TakeRound(other));
    }
}
