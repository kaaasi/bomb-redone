using BombRedone.Core.Playfield;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The settings of the rounds of a battle (review P2-3 of the final check round 6): the game and the acceptance game s9
/// build them in one place; here the mapping of the option variables without original files.
/// </summary>
public class BattleOptionsTests
{
    private static readonly GameConfig Config = GameConfig.BombCfgDefaults with
    {
        CrumblePercent = 33, TanksFall = false, ShotTrail = true, Wind = WindSetting.High, Wall = WallSetting.Warp,
        Background = 3, InvisibleShot = true, TurretSpeed = 4, ShotSpeed = 12, FallSpeed = 6, ExplosionSpeed = 7,
        LaserSpeed = 9,
    };

    private static BattleOptions Options() => BattleOptions.From(OptionsSettings.FromConfig(Config),
        SoundOptionsSettings.ForConfig(Config), Config, games: 7);

    [Fact]
    public void A_new_battle_takes_the_options_of_the_menus_and_the_games_of_the_main_menu()
    {
        var options = Options();
        Assert.Equal(7, options.Games);
        Assert.Equal(33, options.CrumblePercent);
        Assert.False(options.TanksFall);
        Assert.True(options.ShotTrail);
        Assert.Equal(new PlayfieldOptions(4, (int)WallSetting.Warp, 3, Config.UserBackgroundMask, (int)WindSetting.High,
            true), options.Playfield(4));
    }

    [Fact]
    public void Round_and_turn_take_the_delays_of_BOMB_CFG_and_the_sound_of_the_moment()
    {
        var options = Options();
        var round = options.Round(Config, new Wind(3, -120), soundEffects: false);
        Assert.Equal((12, -120, 33, false, false, true), (round.SubSteps, round.Wind, round.Crumble, round.FallDown,
            round.Sound, round.Trail));
        Assert.Equal(new Core.Sound.SpeedOptions(4, 6, 7, 9), round.Speeds);
        var turn = options.Turn(Config, soundEffects: true);
        Assert.Equal(new Core.Turn.TurnSettings(true, 4, false), turn);
    }

    [Fact]
    public void A_save_gives_back_the_same_options()
    {
        var options = Options();
        Assert.Equal(options, BattleOptions.From(options.Globals(allComputers: false)));
    }
}
