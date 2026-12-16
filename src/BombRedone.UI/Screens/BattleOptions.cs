using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;

namespace BombRedone.UI.Screens;

/// <summary>
/// What the rounds of a battle take from the options: the menu for a new battle, the file for a loaded one. One place
/// builds the playfield, round and turn settings from it, for the game (Desktop GameFlow) and for the acceptance game s9
/// (review P2-3 of the final check round 6: the tests bind the same construction the game uses).
/// </summary>
/// <param name="Walls">DS:E8AA.</param>
/// <param name="Background">DS:E8AC.</param>
/// <param name="BackgroundMask">DS:E8AE.</param>
/// <param name="Wind">DS:E8A8.</param>
/// <param name="InvisibleShot">DS:E8B4.</param>
/// <param name="TeamPlay">DS:E8BC.</param>
/// <param name="CrumblePercent">DS:E8A4.</param>
/// <param name="TanksFall">DS:E8B8.</param>
/// <param name="SoundEffects">"Effect" DS:E8B3 at the start of the battle (Ctrl+S toggles it later).</param>
/// <param name="ShotTrail">DS:E8B5.</param>
/// <param name="ComputersBuy">DS:E8BA.</param>
/// <param name="Games">DS:E8A6.</param>
/// <param name="FlySound">"Fly" DS:E8B2.</param>
public sealed record BattleOptions(int Walls, int Background, int BackgroundMask, int Wind, bool InvisibleShot,
    bool TeamPlay, int CrumblePercent, bool TanksFall, bool SoundEffects, bool ShotTrail, bool ComputersBuy, int Games,
    bool FlySound = false)
{
    /// <summary>
    /// A new battle: the game and sound options of the menus, the user background mask of BOMB.CFG and the games of the
    /// main menu. [ORIGINAL] Left/Right on "Games" change DS:E8A6 itself (BOMB.OVR O2:25C3), the battle sequence compares
    /// with the same variable (O3:79A8); BOMB.CFG only gives the start value.
    /// </summary>
    public static BattleOptions From(OptionsSettings options, SoundOptionsSettings sound, GameConfig cfg, int games)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(sound);
        ArgumentNullException.ThrowIfNull(cfg);
        return new((int)options.Walls, options.Background, cfg.UserBackgroundMask, (int)options.Wind,
            options.InvisibleShot, options.TeamPlay, options.CrumblePercent, options.TanksFall, sound.Effect,
            options.TrailVisible, options.ComputersBuy, Math.Max(1, games), sound.Flying);
    }

    /// <summary>A loaded battle: the global values of the file (docs/formate/spielstand.md T7).</summary>
    public static BattleOptions From(SaveGlobals g)
    {
        ArgumentNullException.ThrowIfNull(g);
        return new(g.Wall, g.Background, g.BackgroundMask, g.Wind, g.InvisibleShot, g.TeamPlay, g.CrumblePercent,
            g.TanksFall, g.SoundEffects, g.ShotTrail, g.ComputersBuy, Math.Max(1, g.GamesToPlay), g.FlySound);
    }

    /// <summary>The global values a save of this battle starts with.</summary>
    public SaveGlobals Globals(bool allComputers) => new()
    {
        Wall = Walls, Background = Background, BackgroundMask = BackgroundMask, Wind = Wind,
        InvisibleShot = InvisibleShot, TeamPlay = TeamPlay, CrumblePercent = CrumblePercent, TanksFall = TanksFall,
        SoundEffects = SoundEffects, ShotTrail = ShotTrail, ComputersBuy = ComputersBuy, GamesToPlay = Games,
        AllComputers = allComputers, FlySound = FlySound,
    };

    /// <summary>The game options as the status window shows them (the same variables, DS:E8A4 …).</summary>
    public OptionsSettings Settings() => new()
    {
        CrumblePercent = CrumblePercent, Walls = (WallSetting)Walls, TrailVisible = ShotTrail,
        InvisibleShot = InvisibleShot, TanksFall = TanksFall, ComputersBuy = ComputersBuy, Background = Background,
        Wind = (WindSetting)Wind, TeamPlay = TeamPlay,
    };

    /// <summary>What the set-up O8:0984 of a round with <paramref name="players"/> records reads (runde.md §2, §3).</summary>
    public PlayfieldOptions Playfield(int players) =>
        new(players, Walls, Background, BackgroundMask, Wind, InvisibleShot);

    /// <summary>
    /// The round loop O4[0]: shot speed and the delays TS, FS, ES, LS of BOMB.CFG, the wind of the round, Crumble, Fall,
    /// Effect (<paramref name="soundEffects"/>, DS:E8B3 as it is now), Trail and Fly (docs/analyse/ton.md).
    /// </summary>
    public RoundSettings Round(GameConfig cfg, Core.Playfield.Wind wind, bool soundEffects, ISoundOutput? output = null,
        Action<ShotFrame>? frame = null)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        return new RoundSettings(cfg.ShotSpeed, wind.Value, CrumblePercent, TanksFall, soundEffects, ShotTrail, frame,
            output, FlySound, new SpeedOptions(cfg.TurretSpeed, cfg.FallSpeed, cfg.ExplosionSpeed, cfg.LaserSpeed));
    }

    /// <summary>The turn: Effect for its tones, the delay TS after every input poll, team play.</summary>
    public TurnSettings Turn(GameConfig cfg, bool soundEffects)
    {
        ArgumentNullException.ThrowIfNull(cfg);
        return new TurnSettings(Sound: soundEffects, Delay: cfg.TurretSpeed, TeamPlay: TeamPlay);
    }
}
