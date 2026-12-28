using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>
/// The screens of a program run without the window (#302): title, main menu, battles, "Load Game", dialog "SAVE GAME" and
/// the boss key with its save BOSS, behind <see cref="BossKey"/>. Everything the run takes from outside comes in through
/// the constructor: the original files, the clock for Random, the tone output, the held-key table, the folder of the
/// saved games, the drive letter and the error output. <see cref="DesktopGame"/> feeds time and input from MonoGame;
/// tests feed simulated input (tests/BombRedone.Desktop.Tests).
/// </summary>
/// <remarks>
/// The methods were moved unchanged from <see cref="DesktopGame"/> (p3-runde-5, #302); only their static state became the
/// state of this object (one object per program run, as there was one window) and the direct calls to the world outside
/// (GameData.Locate, DateTime.Now, Console.Error, the keyboard, the folder of the original files) became the inputs below.
/// </remarks>
public sealed class GameFlow
{
    private readonly Func<GameData> _locate;
    private readonly Func<DateTime> _clock;
    private readonly Func<ISoundOutput> _createOutput;
    private readonly Func<bool[]> _heldScancodes;
    private readonly Func<GameData, ISaveStorage> _storage;
    private readonly Func<GameData, byte[]?> _config;
    private readonly TextWriter _errors;

    /// <param name="locate">The original files (<see cref="GameData.Locate()"/>); DirectoryNotFoundException if there are none.</param>
    /// <param name="clock">Time of day that seeds Random when the main menu is built (<see cref="TurboPascalRandom.FromClock"/>).</param>
    /// <param name="createOutput">Tone output of the program run, created with the first main menu.</param>
    /// <param name="heldScancodes">The held-key table DS:452A of the keyboard handler, read by the rounds.</param>
    /// <param name="saveFolder">Folder of the saved games for the given original files.</param>
    /// <param name="drive">Drive letter of the prompt on the boss screen.</param>
    /// <param name="errors">Messages the remake writes to the console.</param>
    public GameFlow(Func<GameData> locate, Func<DateTime> clock, Func<ISoundOutput> createOutput, Func<bool[]> heldScancodes,
        Func<GameData, string> saveFolder, char drive, TextWriter errors)
        : this(locate, clock, createOutput, heldScancodes, FolderStorage(saveFolder), ReadConfig, drive, errors)
    {
    }

    /// <summary>
    /// The same with every access to files as an input, so that a program run can be recorded and replayed
    /// (<see cref="GameRecorder"/>, <see cref="GameReplay"/>).
    /// </summary>
    /// <param name="locate">See the other constructor.</param>
    /// <param name="clock">See the other constructor.</param>
    /// <param name="createOutput">See the other constructor.</param>
    /// <param name="heldScancodes">See the other constructor.</param>
    /// <param name="storage">The saved games for the given original files.</param>
    /// <param name="config">Contents of BOMB.CFG for the given original files (<see cref="ReadConfig"/>); null if there is none.</param>
    /// <param name="drive">See the other constructor.</param>
    /// <param name="errors">See the other constructor.</param>
    internal GameFlow(Func<GameData> locate, Func<DateTime> clock, Func<ISoundOutput> createOutput, Func<bool[]> heldScancodes,
        Func<GameData, ISaveStorage> storage, Func<GameData, byte[]?> config, char drive, TextWriter errors)
    {
        ArgumentNullException.ThrowIfNull(locate);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(createOutput);
        ArgumentNullException.ThrowIfNull(heldScancodes);
        ArgumentNullException.ThrowIfNull(storage);
        ArgumentNullException.ThrowIfNull(config);
        ArgumentNullException.ThrowIfNull(errors);
        _locate = locate;
        _clock = clock;
        _createOutput = createOutput;
        _heldScancodes = heldScancodes;
        _storage = storage;
        _config = config;
        _errors = errors;
        DefaultFont = BitmapFontSource.Load();
        var font = DefaultFont.Font;
        BossFont = BossFont.Load(font);
        BossKey = new BossKeyScreen(new TitleScreen(LoadTitleImages(), CreateMenu), BossFont, SaveBoss, drive,
            () => _speaker?.Play(SoundCommand.NoSound));
        KeyHelp = new KeyHelpKeyScreen(BossKey, font, heldScancodes, () => _controlOnTurn?.Invoke(),
            () => _speaker?.Play(SoundCommand.NoSound), Abort, () => _massKillOpen?.Invoke() == true,
            elapsed => _rotateRound?.Invoke(elapsed), AnyTime, () => _statusData?.Invoke(),
            () => (Bindings?.Invoke() ?? KeyBindings.Original).Names, () => _padBindings);
    }

    private static Func<GameData, ISaveStorage> FolderStorage(Func<GameData, string> saveFolder)
    {
        ArgumentNullException.ThrowIfNull(saveFolder);
        return data => new FolderSaveStorage(saveFolder(data));
    }

    /// <summary>Contents of BOMB.CFG in the folder of the original files, null if there is none.</summary>
    internal static byte[]? ReadConfig(GameData data) => data.Find("BOMB.CFG") is { } path ? File.ReadAllBytes(path) : null;

    /// <summary>The 8 × 8 font of the run, chosen once at the start.</summary>
    internal BitmapFontSelection DefaultFont { get; }

    /// <summary>The 8 × 16 font of the boss screen.</summary>
    internal BossFont BossFont { get; }

    /// <summary>
    /// F3, F4, Ctrl+S and Ctrl+R of the any-time hook UC02:0349 (docs/analyse/tastenhilfe.md §2, review P1-1 of the final
    /// check round 6).
    /// </summary>
    private void AnyTime(AnyTimeKey key)
    {
        switch (key)
        {
            // [ORIGINAL] UC02:0394–03A2: below 100 (unsigned) DS:E8C2 + 1; UC02:03AF–03BD: above 0 DS:E8C2 − 1; both copy the
            // low byte to DS:E8DD, the ticks of the running rotation (MenuScreen.PaletteSpeed writes both).
            case AnyTimeKey.SlowerRotation when _menu is { } menu && (uint)menu.PaletteSpeed < 100:
                menu.PaletteSpeed++;
                break;
            case AnyTimeKey.FasterRotation when _menu is { } menu && menu.PaletteSpeed != 0:
                menu.PaletteSpeed--;
                break;
            // [ORIGINAL] UC02:03DF–03F7: DS:E8B3 on → 0 and NoSound (11F8:02F4); off → 1.
            case AnyTimeKey.SoundSwitch when _effect is { } effect:
                if (effect.Get())
                {
                    effect.Set(false);
                    _speaker?.Play(SoundCommand.NoSound);
                }
                else
                {
                    effect.Set(true);
                }

                break;
            case AnyTimeKey.NewColors:
                _newColors?.Invoke();
                break;
        }
    }

    /// <summary>Called when the player chooses "Settings" in the main menu; not set in a replay.</summary>
    internal Action? OpenSettings { get; init; }

    /// <summary>
    /// The keys the player has set, asked when the key overview opens; not set: those of the original. The table of
    /// <c>heldScancodes</c> has them already.
    /// </summary>
    internal Func<KeyBindings>? Bindings { get; init; }

    /// <summary>
    /// The buttons of the gamepad in a turn, null while it is switched off; asked when the player selection or the load dialog
    /// opens (the settings are out of reach from then on). Not set: off.
    /// </summary>
    internal Func<PadBindings?>? Gamepad { get; init; }

    private PadBindings? _padBindings;

    /// <summary>
    /// The configuration with the options and the number of games as the main menu holds them now; null before the main menu.
    /// Asked only at the main menu (<see cref="ProgramRun"/>): what F3 and F4 change within a round would be in it.
    /// </summary>
    internal GameConfig? MenuConfig => _menuConfig?.Invoke();

    private Func<GameConfig>? _menuConfig;

    /// <summary>RandSeed of the run (created with the main menu); for the checkpoints of a recording and tests.</summary>
    internal TurboPascalRandom? Random { get; private set; }

    /// <summary>The main menu of the run: "Pspeed" DS:E8C2 and the rotation (F3, F4).</summary>
    private MenuScreen? _menu;

    /// <summary>"Effect" DS:E8B3 as the screen of the moment holds it: the sound options, then the battle (Ctrl+S).</summary>
    private (Func<bool> Get, Action<bool> Set)? _effect;

    /// <summary>
    /// Ctrl+R within a round: new background colours (U431:000C). [APPROX] Outside a round (after F10 and Space) the remake
    /// does nothing; the original changes the colours of the menu screens too. While a shot plays back, Core has already
    /// computed it, so the nine Random numbers follow those of the shot instead of falling inside it.
    /// </summary>
    private Action? _newColors;

    /// <summary>Ctrl+P within a round: the values of the status window; null outside rounds.</summary>
    private Func<StatusWindowData?>? _statusData;

    /// <summary><see cref="PlayfieldRoundScreen.PlaybackPosition"/> of the round in play; null outside rounds.</summary>
    private Func<TimeSpan?>? _playbackPosition;

    /// <summary>
    /// Time of the picture shown now since the start of the playback, null while no shot plays back: the clock of the sound
    /// (<see cref="SampleQueue"/>, #411).
    /// </summary>
    public TimeSpan? PlaybackPosition => _playbackPosition?.Invoke();

    /// <summary>
    /// The game stands still inside the keyboard interrupt: boss screen, key overview, quit query or status window. The
    /// window holds the sound output back meanwhile (<see cref="PlaybackLoop"/>).
    /// </summary>
    public bool Frozen => BossKey.Boss is not null || KeyHelp.Help is not null || KeyHelp.Quit is not null
        || KeyHelp.Status is not null;

    /// <summary>Exit code of the program run: 0, or <see cref="KeyHelpQuitScreen.AbortExitCode"/> after Ctrl+Q and Y.</summary>
    public int ExitCode { get; private set; }

    /// <summary>
    /// Y in the quit query (Ctrl+Q): the program ends with "  Game Aborted......" in text mode and Halt(1), written to the
    /// console like <see cref="Results"/> (TextMode(3) clears the screen, so only this line remains); no saved game.
    /// </summary>
    private IScreen? Abort()
    {
        Results = [KeyHelpQuitScreen.AbortMessage];
        ExitCode = KeyHelpQuitScreen.AbortExitCode;
        return null;
    }

    /// <summary>The boss key over the title and everything after it.</summary>
    public BossKeyScreen BossKey { get; }

    /// <summary>
    /// The first screen of the run: F1 (key overview, docs/analyse/tastenhilfe.md) around the boss key. The rounds switch
    /// its any-time keys on and off (DS:4766, O4:44AE and O4:4E6B).
    /// </summary>
    public KeyHelpKeyScreen KeyHelp { get; }

    /// <summary>Control of the player on turn of the round in play for the key overview; null outside rounds.</summary>
    private Func<PlayerControl?>? _controlOnTurn;

    /// <summary>The Mass Kill query of the round in play is open (DS:4766 = 0 meanwhile); null outside rounds.</summary>
    private Func<bool>? _massKillOpen;

    /// <summary>
    /// The palette rotation of the round on screen while the quit query is open (KeyHelpKeyScreen, DOSBox session 8 s8_104).
    /// [APPROX] Outside a round (Ctrl+Q after F10 and Space) the rotation of the menu screens stands while the query is open;
    /// the original rotates on there too.
    /// </summary>
    private Action<TimeSpan>? _rotateRound;

    /// <summary>
    /// The end result of the last battle (O3[1], <see cref="ScoreResults"/>), printed when the program ends like the original
    /// in text mode; here on the console.
    /// </summary>
    public IReadOnlyList<TextLine> Results { get; private set; } = [];

    /// <summary>
    /// The playfield of the last round of the program run, for the CRI list DS:E820 (#165, review P3-3 #176). [ORIGINAL] Every
    /// reference to offset E820h lies in the CRI (BOMB.OVR 0x19964–0x19D35); nothing else clears the global, so the list goes
    /// on over the rounds of all battles.
    /// </summary>
    private Playfield? _lastField;

    /// <summary>What the boss key saves: the save image of the current (or last) battle, its sequence and the round in play.</summary>
    private sealed class BossTarget(SaveSession saving, SaveImage image, BattleSequence battle)
    {
        public SaveSession Saving { get; } = saving;
        public SaveImage Image { get; } = image;
        public BattleSequence Battle { get; } = battle;
        public RoundGame? Round { get; set; }
    }

    private BossTarget? _bossTarget;

    /// <summary>Tone output of the program run (docs/analyse/ton.md); created with the main menu.</summary>
    private ISoundOutput? _speaker;

    /// <summary>Title files from the original data; without them the title is skipped like without BOMB2.RAW.</summary>
    private TitleImages LoadTitleImages()
    {
        try
        {
            return TitleImages.Load(_locate());
        }
        catch (DirectoryNotFoundException e)
        {
            _errors.WriteLine(e.Message);
            return TitleImages.None;
        }
    }

    /// <summary>
    /// Main menu after the title. Without the original files (fonts in BOMB.EXE) a placeholder stays. Game Options open
    /// the options screen, START the player selection and then the battle: rounds, status screens, shop, until the last
    /// game; then the program ends with the end result like the original. Load Game offers the saved games of
    /// the game folder (<see cref="LoadDialog"/>) and continues the chosen one. Sound Options open the box "Effect"/"Flying"
    /// (<see cref="SoundOptionsScreen"/>); the rounds play their tones through the tone output of the run.
    /// </summary>
    private IScreen CreateMenu()
    {
        GameData gameData;
        try
        {
            gameData = _locate();
        }
        catch (DirectoryNotFoundException e)
        {
            _errors.WriteLine(e.Message);
            return new PlaceholderScreen();
        }

        var fonts = MenuFonts.Load(gameData, DefaultFont.Font);
        var shopFonts = ShopFonts.Load(gameData, DefaultFont.Font);
        var config = _config(gameData) is { } bytes ? GameConfig.Read(bytes) : null;
        // Without BOMB.CFG the defaults of BOMBCFG.EXE apply (R1-D5 = C); the original halts instead.
        var settings = MenuSettings.ForConfig(config, mouseAvailable: true);
        var options = OptionsSettings.ForConfig(config);
        var sound = SoundOptionsSettings.ForConfig(config);
        _speaker ??= _createOutput();
        var random = Random = TurboPascalRandom.FromClock(_clock());
        var roster = new PlayerRoster();
        var teams = new PlayerSelectTeams(options, BgiFontLibrary.Load(gameData)[BgiFontLibrary.Tiny]);
        // [ORIGINAL] The saved games lie in the current directory of BOMB.EXE, the game folder (docs/analyse/speichern.md
        // SP13: BOSS.TWS in the game folder); the remake uses the folder of the original files.
        var saving = new SaveSession(_storage(gameData));
        var cfg = config ?? GameConfig.BombCfgDefaults;

        // One palette rotation for the program run (unit 0C79: direction and tick counter stay between the screens).
        var rotation = new PaletteRotation();
        _effect = (() => sound.Effect, value => sound.Effect = value);
        _menuConfig = () => cfg with
        {
            CrumblePercent = options.CrumblePercent, Wall = options.Walls, ShotTrail = options.TrailVisible,
            InvisibleShot = options.InvisibleShot, TanksFall = options.TanksFall, ComputersBuy = options.ComputersBuy,
            Background = options.Background, Wind = options.Wind, TeamPlay = options.TeamPlay,
            PaletteSpeed = _menu!.PaletteSpeed, GamesToPlay = _menu.Games, SoundEffects = sound.Effect, FlySound = sound.Flying,
        };
        return _menu = new MenuScreen(fonts, settings, random.Next, (choice, menu) =>
        {
            // [ORIGINAL] O2:3DBA–3DD2: every main menu starts with the name QWERTYUI and autosave off.
            saving.Reset();
            if (choice is MenuChoice.Start or MenuChoice.LoadGame)
                _padBindings = Gamepad?.Invoke();
            return choice switch
            {
                MenuChoice.GameOptions => new OptionsScreen(menu, options),
                MenuChoice.SoundOptions => new SoundOptionsScreen(menu, sound),
                MenuChoice.Start => new PlayerSelectScreen(menu, roster, random.Next,
                    setup => Battle(fonts, shopFonts, cfg, options, sound, random, setup, menu, saving), teams,
                    gamepad: _padBindings is not null),
                MenuChoice.LoadGame => new LoadDialog(menu, saving,
                    name => Load(fonts, shopFonts, cfg, random, name, menu, saving)),
                _ => new PlaceholderScreen(),
            };
        }, rotation) { OpenSettings = OpenSettings };
    }

    /// <summary>
    /// A battle after the player selection (O3[0], spur spielfolge and runde): new records (O2:0216 stocks), per game the
    /// shuffle, the round (<see cref="PlayfieldRoundScreen"/> on <see cref="RoundGame"/>), the status screens and the shop
    /// (<see cref="ScoreBattleFlow"/>); after the last game the program ends with the end result (O3[1]); there is no way
    /// back to the main menu.
    /// </summary>
    private IScreen? Battle(MenuFonts fonts, ShopFonts shopFonts, GameConfig cfg, OptionsSettings options,
        SoundOptionsSettings sound, TurboPascalRandom random, GameSetup setup, MenuScreen menu, SaveSession saving)
    {
        var records = BattleRecords.FromSetup(setup);
        RoundGame.InitializeRecords(records);
        var battleOptions = BattleOptions.From(options, sound, cfg, menu.Games);
        var image = SaveImage.ForBattle(records, battleOptions.Globals(setup.AllComputers), SaveImage.TeamTableFor(setup));
        var battle = new BattleSequence(records, battleOptions.Games, options.TeamPlay, random, null, ItemCatalog.Original,
            options.ComputersBuy) { Saving = saving, Image = image };
        _bossTarget = new BossTarget(saving, image, battle);
        return Flow(fonts, shopFonts, cfg, battleOptions, random, battle, image, setup.AllComputers, menu).Start();
    }

    /// <summary>
    /// "Load Game": the chosen file becomes the battle (<see cref="BattleSequence.FromSave"/>, docs/analyse/speichern.md
    /// SP2–SP4, SP9), which starts with the status screen of the saved game. [APPROX] A file with a wrong header ends the
    /// program like the original (T3d), the message "Save File is not valid!" goes to the console instead of the screen.
    /// [APPROX] A file that cannot be read any more (gone or locked, SP15) shows the same message the same way and returns
    /// to the main menu (decision R4-B4); the original reports nothing and plays on with the old memory contents.
    /// [APPROX] Decision R4-B4 also for a file with the right header that ends early (SavedGameError.TooShort): message
    /// and main menu; the original reads on ($I-) and keeps the old values of the unread variables.
    /// </summary>
    private IScreen? Load(MenuFonts fonts, ShopFonts shopFonts, GameConfig cfg, TurboPascalRandom random,
        string name, MenuScreen menu, SaveSession saving)
    {
        SaveImage image;
        try
        {
            image = saving.Load(name, random);
        }
        catch (SavedGameException e) when (e.Error != SavedGameError.TooShort)
        {
            _errors.WriteLine("Save File is not valid! " + e.Message);
            return null;
        }
        catch (Exception e) when (e is SaveReadException or SavedGameException)
        {
            _errors.WriteLine("Save File is not valid! " + e.Message);
            return menu;
        }

        var battleOptions = BattleOptions.From(image.Globals);
        var battle = BattleSequence.FromSave(image, saving, random, null, ItemCatalog.Original);
        _bossTarget = new BossTarget(saving, image, battle);
        return Flow(fonts, shopFonts, cfg, battleOptions, random, battle, image, image.Globals.AllComputers, menu).Resume();
    }

    /// <summary>The screens of a battle: rounds, status screens, dialog "SAVE GAME", shop, end result.</summary>
    /// <remarks>
    /// The remains of a round (tank, barrel, energy, +5Eh, wind and wall: <see cref="SaveImage.TakeRound"/>) go into the save
    /// image at the end of each round, before the autosave, and when the boss key saves within a round; loading never uses
    /// them, the round is played anew (SP4).
    /// </remarks>
    private ScoreBattleFlow Flow(MenuFonts fonts, ShopFonts shopFonts, GameConfig cfg, BattleOptions options,
        TurboPascalRandom random, BattleSequence battle, SaveImage image, bool allComputers, MenuScreen menu)
    {
        var records = battle.Records;
        // "Effect" DS:E8B3 for the battle: Ctrl+S toggles it in the round in play, in the rounds after it and in the save
        // image (the original saves the variable as it is, docs/analyse/speichern.md).
        var effect = options.SoundEffects;
        PlayfieldRoundScreen? inPlay = null;
        _effect = (() => effect, value =>
        {
            effect = value;
            image.Globals = image.Globals with { SoundEffects = value };
            if (inPlay is not null)
                inPlay.SoundEffects = value;
        });

        IScreen? PlayRound(Func<int, IScreen?> complete)
        {
            var game = RoundGame.Prepare(records, options.Playfield(records.Count), random, _lastField);
            _lastField = game.Field;
            if (_bossTarget is not null)
                _bossTarget.Round = game;
            if (options.TeamPlay)
            {
                for (var i = 0; i < records.Count; i++)
                    game.Players[i].TeamName = TeamName(image, records.InOrder[i].Team);
            }

            var screen = new PlayfieldScreen(fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray(),
                rotation: menu.Rotation, paletteSpeed: menu.PaletteSpeed);
            var view = new PlayfieldTurnView(screen, fonts, game.Wind, teamPlay: options.TeamPlay);
            // The tones and the Random numbers of the pictures follow Effect (DS:E8B3) and Flying (DS:E8B2) as in the original
            // (docs/analyse/ton.md); the delays are TS, FS, ES, LS of BOMB.CFG.
            // The tones of a shot sound with its pictures (FramePacedSoundOutput, spur ton-zeit, #400).
            var timing = ShotTiming.FromOptions(cfg.ExplosionSpeed, cfg.FallSpeed);
            var output = _speaker is null ? null : new FramePacedSoundOutput(_speaker, timing);
            var roundSettings = options.Round(cfg, game.Wind, effect, output);
            var turn = options.Turn(cfg, effect);
            PlayerControl[] controls = [.. records.InOrder.Select(r => r.Control)];
            var round = new PlayfieldRoundScreen(screen, view, game.Players, controls,
                game.Start, _heldScancodes, roundSettings, random, timing,
                turn, winner =>
                {
                    // [ORIGINAL] O4:4E6B: U431:0000 at the round end, the any-time keys (F1) are off.
                    KeyHelp.Enabled = false;
                    _controlOnTurn = null;
                    _massKillOpen = null;
                    _rotateRound = null;
                    _newColors = null;
                    _statusData = null;
                    _playbackPosition = null;
                    inPlay = null;
                    game.Finish();
                    image.TakeRound(game);
                    if (_bossTarget is not null)
                        _bossTarget.Round = null;
                    // [ORIGINAL] O3:787B: after the round UC79:003D(DS:3706) turns the rotation off.
                    menu.Rotation.Set(RotationSetting.Off);
                    return complete(winner);
                })
            {
                TurnEnded = control => (_speaker as IPlaybackSoundOutput)?.TurnEnded(control) ?? TimeSpan.Zero,
                PadBindings = _padBindings ?? PadBindings.Original,
            };
            // [ORIGINAL] O4:44AE: U431:0006 at the round start, the any-time keys (F1) are on; DS:47EE is the shooter while
            // Core's shot or deaths are played back (Core is already at the next turn then).
            KeyHelp.Enabled = true;
            _massKillOpen = () => view.MassKillOpen;
            _rotateRound = screen.RunPaletteRotation;
            inPlay = round;
            _newColors = () =>
            {
                Backgrounds.NewColors(game.Field.Palette, menu.Rotation, random);
                screen.TakeDac(Backgrounds.FirstColor, Backgrounds.FirstColor + 29);
            };
            // [ORIGINAL] U431:0F1B shows the options (DS:E8A4 …), Effect and Fly, game DS:47E2 of DS:E8A6, wall DS:47EC and
            // wind DS:47E4 of the round.
            _statusData = () => new StatusWindowData(options.Settings(), effect, options.FlySound, battle.Game, battle.Games,
                (WallSetting)(int)game.Field.Wall, (WindSetting)game.Wind.Level);
            _playbackPosition = () => round.PlaybackPosition;
            _controlOnTurn = () => round.PlayingBack || round.Round.ToMove < 1 ? null : controls[round.Round.ToMove - 1];
            return round;
        }

        return new ScoreBattleFlow(shopFonts, battle, ItemCatalog.Original, allComputers, RecordColor,
            t => TeamName(image, t), () =>
            {
                // [ORIGINAL] BOMB.EXE 0x01B80–0x01BCC (0000:04E0–052C): after the game sequence O3[0] the main program frees
                // its buffers, closes the graphics, prints the end result O3[1] and halts; it never returns to the main
                // menu (DOSBox session 9: Exit in the final rating s9_102, then the text s9_105).
                // [APPROX] The wipe O3:79B2 after Exit (s9_103, s9_104) is not animated, as after every game (ScoreBattleFlow).
                Results = ScoreResults.Build(records.InOrder.Select(r => r.Account), battle.Game);
                return null;
            }, PlayRound, () => _lastField?.Palette);
    }

    /// <summary>
    /// Esc on the boss screen: saves as BOSS and ends the program (docs/analyse/speichern.md SP13, Halt(0)). Within a round
    /// the round is finished first, so the records hold what the tanks hold, as in the original where record and tank are
    /// one; the game number is the current one (DS:47E2), the games those of the battle with "Add" (DS:E8A6).
    /// </summary>
    /// <remarks>
    /// [APPROX] Before the first battle of the program run there is no save image: the original then saves its variables as
    /// they are after the program start; the remake ends without a file. After a battle the image of the last battle stays,
    /// like the variables of the original.
    /// </remarks>
    private IScreen? SaveBoss()
    {
        if (_bossTarget is not { } target)
        {
            _errors.WriteLine("Boss key: no battle has been played yet, nothing saved.");
            return null;
        }

        if (target.Round is { } round)
        {
            round.Finish();
            target.Image.TakeRound(round);
        }

        // [ORIGINAL] SP13 saves DS:47E2 and DS:E8A6 as they are: "Add" on the status screen (ST9) raises DS:E8A6 at once.
        target.Image.Globals = target.Image.Globals with
        {
            Game = target.Battle.Game, GamesToPlay = target.Battle.Games,
        };
        target.Saving.SaveBoss(target.Image);
        return null;
    }

    /// <summary>
    /// Drive letter of the prompt. [APPROX] The original shows the drive of its current directory (GetDir(0)); the remake
    /// takes the drive of the current directory of the process, "C" on systems without drive letters.
    /// </summary>
    internal static char CurrentDrive()
    {
        var root = Path.GetPathRoot(Directory.GetCurrentDirectory());
        return root is { Length: >= 2 } && root[1] == ':' && char.IsAsciiLetter(root[0]) ? char.ToUpperInvariant(root[0]) : 'C';
    }

    private static string TeamName(SaveImage image, int team) =>
        team is >= 0 and < SavedGameTeamTable.Count ? image.TeamName(team) : "";

    /// <summary>6-bit colour of a record at full energy (O10:01AC with the divisors of its player, #153).</summary>
    private static (int Red, int Green, int Blue) RecordColor(BattlePlayer record)
    {
        var (r, g, b) = Playfield.ColorDivisors[record.Account.Number - 1];
        return (63 / r, 63 / g, 63 / b);
    }
}
