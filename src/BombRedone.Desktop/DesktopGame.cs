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
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>
/// Window of the game: feeds time and input to the current screen and shows its palette frame buffer scaled by whole
/// numbers. F11 toggles full screen, F12 toggles the 4:3 correction; these keys are not passed to the screens. F10 is the
/// boss key of the original (<see cref="BossKeyScreen"/>, decision B1 = A of the user, 11.12.2026: F10 as in the original,
/// the 4:3 correction moved from F10 to F12, a key the original does not use). Esc goes to the screens like any other key
/// (START, Random, Done, leaving dialogs); the window is closed with its close button (or Alt+F4) or when the screens end.
/// </summary>
public sealed class DesktopGame : Game
{
    private const int DefaultScale = 3;

    /// <summary>Keys the window keeps for itself.</summary>
    private static readonly Keys[] WindowKeys = [Keys.F11, Keys.F12];

    /// <summary>Keys that put nothing into the BIOS keyboard buffer when pressed alone.</summary>
    private static readonly Keys[] ModifierKeys =
    [
        Keys.LeftShift, Keys.RightShift, Keys.LeftControl, Keys.RightControl, Keys.LeftAlt, Keys.RightAlt,
        Keys.LeftWindows, Keys.RightWindows, Keys.CapsLock, Keys.NumLock, Keys.Scroll,
    ];

    private readonly GraphicsDeviceManager _graphics;
    private readonly Surface _surface = new();
    private readonly Surface _textSurface = new(BossScreen.Width, BossScreen.Height);
    private readonly uint[] _rgba;
    private readonly uint[] _textRgba;
    private readonly BossKeyScreen _bossKey;
    private readonly ScreenHost _screens;
    private SpriteBatch? _batch;
    private Texture2D? _texture;
    private Texture2D? _textTexture;
    private KeyboardState _previousKeys;
    private readonly List<ushort> _typed = [];
    private bool _aspectCorrection = true;

    /// <summary>
    /// The end result of the last battle (O3[1], <see cref="ScoreResults"/>), printed when the program ends like the original
    /// in text mode; here on the console.
    /// </summary>
    public static IReadOnlyList<TextLine> Results { get; private set; } = [];

    /// <summary>
    /// The playfield of the last round of the program run, for the CRI list DS:E820 (#165, review P3-3 #176). [ORIGINAL] Every
    /// reference to offset E820h lies in the CRI (BOMB.OVR 0x19964–0x19D35); nothing else clears the global, so the list goes
    /// on over the rounds of all battles.
    /// </summary>
    private static Playfield? _lastField;

    /// <summary>Tone output of the program run (docs/analyse/ton.md); created with the main menu.</summary>
    private static SpeakerOutput? _speaker;

    /// <summary>What the boss key saves: the save image of the current (or last) battle, its sequence and the round in play.</summary>
    private sealed class BossTarget(SaveSession saving, SaveImage image, BattleSequence battle)
    {
        public SaveSession Saving { get; } = saving;
        public SaveImage Image { get; } = image;
        public BattleSequence Battle { get; } = battle;
        public RoundGame? Round { get; set; }
    }

    private static BossTarget? _bossTarget;

    public DesktopGame()
    {
        _rgba = new uint[_surface.Width * _surface.Height];
        _textRgba = new uint[_textSurface.Width * _textSurface.Height];
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _surface.Width * DefaultScale,
            PreferredBackBufferHeight = _surface.Height * DefaultScale * Presentation.AspectNumerator
                                        / Presentation.AspectDenominator,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Bomb Redone";
        _bossKey = new BossKeyScreen(new TitleScreen(LoadTitleImages(), CreateMenu),
            BossFont.Load(BitmapFontSource.Load().Font), SaveBoss, CurrentDrive());
        _screens = new ScreenHost(_bossKey);
        // Printable characters come from the text input (keyboard layout and Shift applied: "?", punctuation, letters).
        Window.TextInput += (_, e) =>
        {
            var word = BiosKey.FromTypedCharacter(e.Character);
            if (word != 0)
                _typed.Add(word);
        };
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _texture = new Texture2D(GraphicsDevice, _surface.Width, _surface.Height);
        _textTexture = new Texture2D(GraphicsDevice, _textSurface.Width, _textSurface.Height);
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();
        if (Pressed(keys, Keys.F11))
            _graphics.ToggleFullScreen();
        if (Pressed(keys, Keys.F12))
            _aspectCorrection = !_aspectCorrection;

        _screens.Update(gameTime.ElapsedGameTime, ReadInput(keys));
        if (!_screens.IsRunning)
            Exit();
        _previousKeys = keys;
        _speaker?.Pump();
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        // The boss screen is the text mode 80 x 25 (640 x 400), every other screen mode 13h (320 x 200).
        var text = _bossKey.Boss is not null;
        var surface = text ? _textSurface : _surface;
        var rgba = text ? _textRgba : _rgba;
        var texture = text ? _textTexture! : _texture!;
        _screens.Draw(surface);
        surface.CopyTo(rgba);
        texture.SetData(rgba);

        var view = GraphicsDevice.Viewport;
        var rect = Presentation.Fit(view.Width, view.Height, surface.Width, surface.Height, _aspectCorrection);
        GraphicsDevice.Clear(Color.Black);
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(texture, new Rectangle(rect.X, rect.Y, rect.Width, rect.Height), Color.White);
        _batch.End();
        base.Draw(gameTime);
    }

    /// <summary>Title files from the original data; without them the title is skipped like without BOMB2.RAW.</summary>
    private static TitleImages LoadTitleImages()
    {
        try
        {
            return TitleImages.Load(GameData.Locate());
        }
        catch (DirectoryNotFoundException e)
        {
            Console.Error.WriteLine(e.Message);
            return TitleImages.None;
        }
    }

    /// <summary>
    /// Main menu after the title. Without the original files (fonts in BOMB.EXE) a placeholder stays. Game Options open
    /// the options screen, START the player selection and then the battle: rounds, status screens, shop, until the last
    /// game; then back to the menu (the end result is printed when the program ends). Load Game offers the saved games of
    /// the game folder (<see cref="LoadDialog"/>) and continues the chosen one. Sound Options open the box "Effect"/"Flying"
    /// (<see cref="SoundOptionsScreen"/>); the rounds play their tones through <see cref="SpeakerOutput"/>.
    /// </summary>
    private static IScreen CreateMenu()
    {
        GameData gameData;
        try
        {
            gameData = GameData.Locate();
        }
        catch (DirectoryNotFoundException e)
        {
            Console.Error.WriteLine(e.Message);
            return new PlaceholderScreen();
        }

        var fonts = MenuFonts.Load(gameData, BitmapFontSource.Load().Font);
        var shopFonts = ShopFonts.Load(gameData, BitmapFontSource.Load().Font);
        var configPath = gameData.Find("BOMB.CFG");
        var config = configPath is null ? null : GameConfig.Load(configPath);
        // Without BOMB.CFG the defaults of BOMBCFG.EXE apply (R1-D5 = C); the original halts instead.
        var settings = MenuSettings.ForConfig(config, mouseAvailable: true);
        var options = OptionsSettings.ForConfig(config);
        var sound = SoundOptionsSettings.ForConfig(config);
        _speaker ??= new SpeakerOutput();
        var random = TurboPascalRandom.FromClock(DateTime.Now);
        var roster = new PlayerRoster();
        var teams = new PlayerSelectTeams(options, BgiFontLibrary.Load(gameData)[BgiFontLibrary.Tiny]);
        // [ORIGINAL] The saved games lie in the current directory of BOMB.EXE, the game folder (docs/analyse/speichern.md
        // SP13: BOSS.TWS in the game folder); the remake uses the folder of the original files.
        var saving = new SaveSession(new FolderSaveStorage(gameData.RootDirectory));
        var cfg = config ?? GameConfig.BombCfgDefaults;

        // One palette rotation for the program run (unit 0C79: direction and tick counter stay between the screens).
        var rotation = new PaletteRotation();
        return new MenuScreen(fonts, settings, random.Next, (choice, menu) =>
        {
            // [ORIGINAL] O2:3DBA–3DD2: every main menu starts with the name QWERTYUI and autosave off.
            saving.Reset();
            return choice switch
            {
                MenuChoice.GameOptions => new OptionsScreen(menu, options),
                MenuChoice.SoundOptions => new SoundOptionsScreen(menu, sound),
                MenuChoice.Start => new PlayerSelectScreen(menu, roster, random.Next,
                    setup => Battle(fonts, shopFonts, cfg, options, sound, random, setup, menu, saving), teams),
                MenuChoice.LoadGame => new LoadDialog(menu, saving,
                    name => Load(fonts, shopFonts, cfg, random, name, menu, saving)),
                _ => new PlaceholderScreen(),
            };
        }, rotation);
    }

    /// <summary>What the rounds of a battle take from the options: the menu for a new battle, the file for a loaded one.</summary>
    private sealed record BattleOptions(int Walls, int Background, int BackgroundMask, int Wind, bool InvisibleShot,
        bool TeamPlay, int CrumblePercent, bool TanksFall, bool SoundEffects, bool ShotTrail, bool ComputersBuy, int Games,
        bool FlySound = false)
    {
        public static BattleOptions From(OptionsSettings options, SoundOptionsSettings sound, GameConfig cfg) =>
            new((int)options.Walls, options.Background, cfg.UserBackgroundMask, (int)options.Wind, options.InvisibleShot,
                options.TeamPlay, options.CrumblePercent, options.TanksFall, sound.Effect, options.TrailVisible,
                options.ComputersBuy, Math.Max(1, cfg.GamesToPlay), sound.Flying);

        public SaveGlobals Globals(bool allComputers) => new()
        {
            Wall = Walls, Background = Background, BackgroundMask = BackgroundMask, Wind = Wind,
            InvisibleShot = InvisibleShot, TeamPlay = TeamPlay, CrumblePercent = CrumblePercent, TanksFall = TanksFall,
            SoundEffects = SoundEffects, ShotTrail = ShotTrail, ComputersBuy = ComputersBuy, GamesToPlay = Games,
            AllComputers = allComputers, FlySound = FlySound,
        };

        public static BattleOptions From(SaveGlobals g) => new(g.Wall, g.Background, g.BackgroundMask, g.Wind,
            g.InvisibleShot, g.TeamPlay, g.CrumblePercent, g.TanksFall, g.SoundEffects, g.ShotTrail, g.ComputersBuy,
            Math.Max(1, g.GamesToPlay), g.FlySound);
    }

    /// <summary>
    /// A battle after the player selection (O3[0], spur spielfolge and runde): new records (O2:0216 stocks), per game the
    /// shuffle, the round (<see cref="PlayfieldRoundScreen"/> on <see cref="RoundGame"/>), the status screens and the shop
    /// (<see cref="ScoreBattleFlow"/>); after the last game the end result and back to <paramref name="menu"/>.
    /// </summary>
    private static IScreen? Battle(MenuFonts fonts, ShopFonts shopFonts, GameConfig cfg, OptionsSettings options,
        SoundOptionsSettings sound, TurboPascalRandom random, GameSetup setup, MenuScreen menu, SaveSession saving)
    {
        var records = BattleRecords.FromSetup(setup);
        RoundGame.InitializeRecords(records);
        var battleOptions = BattleOptions.From(options, sound, cfg);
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
    /// </summary>
    private static IScreen? Load(MenuFonts fonts, ShopFonts shopFonts, GameConfig cfg, TurboPascalRandom random,
        string name, MenuScreen menu, SaveSession saving)
    {
        SaveImage image;
        try
        {
            image = saving.Load(name, random);
        }
        catch (SavedGameException e)
        {
            Console.Error.WriteLine("Save File is not valid! " + e.Message);
            return null;
        }
        catch (SaveReadException e)
        {
            Console.Error.WriteLine("Save File is not valid! " + e.Message);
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
    private static ScoreBattleFlow Flow(MenuFonts fonts, ShopFonts shopFonts, GameConfig cfg, BattleOptions options,
        TurboPascalRandom random, BattleSequence battle, SaveImage image, bool allComputers, MenuScreen menu)
    {
        var records = battle.Records;

        IScreen? PlayRound(Func<int, IScreen?> complete)
        {
            var playfieldOptions = new PlayfieldOptions(records.Count, options.Walls, options.Background,
                options.BackgroundMask, options.Wind, options.InvisibleShot);
            var game = RoundGame.Prepare(records, playfieldOptions, random, _lastField);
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
            var roundSettings = new RoundSettings(cfg.ShotSpeed, game.Wind.Value, options.CrumblePercent, options.TanksFall,
                options.SoundEffects, options.ShotTrail, Output: _speaker, FlySound: options.FlySound,
                Speeds: new SpeedOptions(cfg.TurretSpeed, cfg.FallSpeed, cfg.ExplosionSpeed, cfg.LaserSpeed));
            var turn = new TurnSettings(Sound: options.SoundEffects, Delay: cfg.TurretSpeed, TeamPlay: options.TeamPlay);
            return new PlayfieldRoundScreen(screen, view, game.Players, [.. records.InOrder.Select(r => r.Control)],
                game.Start, HeldScancodes, roundSettings, random, ShotTiming.FromOptions(cfg.ExplosionSpeed, cfg.FallSpeed),
                turn, winner =>
                {
                    game.Finish();
                    image.TakeRound(game);
                    if (_bossTarget is not null)
                        _bossTarget.Round = null;
                    // [ORIGINAL] O3:787B: after the round UC79:003D(DS:3706) turns the rotation off.
                    menu.Rotation.Set(RotationSetting.Off);
                    return complete(winner);
                });
        }

        return new ScoreBattleFlow(shopFonts, battle, ItemCatalog.Original, allComputers, RecordColor,
            t => TeamName(image, t), () =>
            {
                Results = ScoreResults.Build(records.InOrder.Select(r => r.Account), battle.Game);
                menu.ResumeRotation();
                return menu;
            }, PlayRound, () => _lastField?.Palette);
    }

    /// <summary>
    /// Esc on the boss screen: saves as BOSS and ends the program (docs/analyse/speichern.md SP13, Halt(0)). Within a round
    /// the round is finished first, so the records hold what the tanks hold, as in the original where record and tank are
    /// one; the game number is the current one (DS:47E2).
    /// </summary>
    /// <remarks>
    /// [APPROX] Before the first battle of the program run there is no save image: the original then saves its variables as
    /// they are after the program start; the remake ends without a file. After a battle the image of the last battle stays,
    /// like the variables of the original.
    /// </remarks>
    private static IScreen? SaveBoss()
    {
        if (_bossTarget is not { } target)
        {
            Console.Error.WriteLine("Boss key: no battle has been played yet, nothing saved.");
            return null;
        }

        if (target.Round is { } round)
        {
            round.Finish();
            target.Image.TakeRound(round);
        }

        target.Image.Globals = target.Image.Globals with { Game = target.Battle.Game };
        target.Saving.SaveBoss(target.Image);
        return null;
    }

    /// <summary>
    /// Drive letter of the prompt. [APPROX] The original shows the drive of its current directory (GetDir(0)); the remake
    /// takes the drive of the current directory of the process, "C" on systems without drive letters.
    /// </summary>
    private static char CurrentDrive()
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

    /// <summary>
    /// The held-key table DS:452A of the keyboard handler U0C48:0008 from the keyboard state (scancodes, E0 keys + 100h).
    /// [APPROX] The window layer does not tell the keypad Enter from Enter. MonoGame maps SDL key codes, not scancodes
    /// (KeyboardUtil: SDLK_KP_0 → NumPad0, SDLK_KP_PERIOD → Decimal, SDLK_INSERT/SDLK_DELETE → Insert/Delete; read by
    /// reflection, docs/analyse/zug.md section 7, #160). Whether SDL reports the keypad keys with NumLock off as SDLK_KP_* or
    /// as SDLK_INSERT/SDLK_DELETE is up to SDL: in the latter case the cheat key (keypad Ins + Del, 52h/53h) does not work,
    /// like the grey keys in the original. Mass Kill (Ctrl+M, then Y or N; UC02:0349, U431:0A6F) reads the letters by key
    /// code as well: on a German layout Y is the key labelled Y, where the original's scancode 15h is the one labelled Z.
    /// </summary>
    private static bool[] HeldScancodes()
    {
        var held = new bool[Scancode.Count];
        var state = Keyboard.GetState();
        foreach (var key in state.GetPressedKeys())
        {
            var code = ToScancode(key);
            if (code > 0)
                held[code] = true;
        }

        return held;
    }

    private static int ToScancode(Keys key) => key switch
    {
        Keys.Escape => Scancode.Esc,
        >= Keys.D1 and <= Keys.D9 => Scancode.Digit1 + (key - Keys.D1),
        Keys.D0 => Scancode.Digit0,
        Keys.Tab => Scancode.Tab,
        Keys.W => Scancode.W,
        Keys.I => Scancode.I,
        Keys.Enter => Scancode.Enter,
        Keys.LeftControl => Scancode.Ctrl,
        Keys.RightControl => Scancode.RightCtrl,
        Keys.M => Scancode.M,
        Keys.Y => Scancode.Y,
        Keys.N => Scancode.N,
        Keys.D => Scancode.D,
        Keys.G => Scancode.G,
        Keys.H => Scancode.H,
        Keys.LeftShift => Scancode.LeftShift,
        Keys.C => Scancode.C,
        Keys.V => Scancode.V,
        Keys.RightShift => Scancode.RightShift,
        Keys.LeftAlt => Scancode.Alt,
        Keys.RightAlt => Scancode.RightAlt,
        Keys.Space => Scancode.Space,
        Keys.NumPad8 => Scancode.PadUp,
        Keys.NumPad9 => Scancode.PadPageUp,
        Keys.NumPad4 => Scancode.PadLeft,
        Keys.NumPad6 => Scancode.PadRight,
        Keys.NumPad2 => Scancode.PadDown,
        Keys.NumPad3 => Scancode.PadPageDown,
        Keys.NumPad0 => Scancode.PadInsert,
        Keys.Decimal => Scancode.PadDelete,
        Keys.Up => Scancode.Up,
        Keys.PageUp => Scancode.PageUp,
        Keys.Left => Scancode.Left,
        Keys.Right => Scancode.Right,
        Keys.Down => Scancode.Down,
        Keys.PageDown => Scancode.PageDown,
        Keys.Insert => Scancode.Insert,
        Keys.Delete => Scancode.Delete,
        _ => 0,
    };

    private ScreenInput ReadInput(KeyboardState keys)
    {
        var typed = keys.GetPressedKeys()
            .Where(k => _previousKeys.IsKeyUp(k) && !WindowKeys.Contains(k) && !ModifierKeys.Contains(k))
            .ToList();
        var keyPressed = typed.Count > 0;
        var bothShifts = keys.IsKeyDown(Keys.LeftShift) && keys.IsKeyDown(Keys.RightShift);
        var mouse = Mouse.GetState();
        var buttons = MouseButtons.None;
        if (IsActive && mouse.LeftButton == ButtonState.Pressed)
            buttons |= MouseButtons.Left;
        if (IsActive && mouse.RightButton == ButtonState.Pressed)
            buttons |= MouseButtons.Right;
        // [APPROX] Mouse driver coordinates from the window position: horizontal 0..639, vertical 0..199.
        var view = GraphicsDevice.Viewport;
        var rect = Presentation.Fit(view.Width, view.Height, _surface.Width, _surface.Height, _aspectCorrection);
        var mouseX = rect.Width > 0 ? Math.Clamp((mouse.X - rect.X) * 640 / rect.Width, 0, 639) : 0;
        var mouseY = rect.Height > 0 ? Math.Clamp((mouse.Y - rect.Y) * 200 / rect.Height, 0, 199) : 0;
        // [APPROX] Keys without a character first, then the typed characters of this frame; the order between the two
        // within one frame is not known (the BIOS buffer would hold them in typing order).
        var words = typed.Select(ToBiosKey).Where(k => k != 0).Concat(_typed).ToList();
        _typed.Clear();
        return new ScreenInput(keyPressed || words.Count > 0, bothShifts, buttons)
        {
            Keys = words,
            MouseX = mouseX,
            MouseY = mouseY,
        };
    }

    /// <summary>
    /// BIOS key word of a key without a printable character, as far as the screens use it; 0 for other keys (printable
    /// characters arrive through <see cref="GameWindow.TextInput"/>, <see cref="BiosKey.FromTypedCharacter"/>).
    /// </summary>
    private static ushort ToBiosKey(Keys key) => key switch
    {
        Keys.Escape => BiosKey.Escape,
        Keys.Enter => BiosKey.Enter,
        Keys.Space => BiosKey.Space,
        Keys.Up => BiosKey.Up,
        Keys.Down => BiosKey.Down,
        Keys.Left => BiosKey.Left,
        Keys.Right => BiosKey.Right,
        Keys.Back => 0x0E08,
        Keys.Home => 0x4700,
        Keys.End => 0x4F00,
        Keys.Delete => 0x5300,
        Keys.F10 => BossKeyScreen.F10,
        _ => 0,
    };

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _previousKeys.IsKeyUp(key);
}
