using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The round of DOSBox session 10 (spur abgleich-s10, docs/analyse/bildvergleich-s10.md): Player 1 (keyboard) against
/// Mr. Stupid, one game, standard.CFG with background Stars, replayed on one random generator as <see cref="S9Battle"/>
/// does it, with the any-time keys of the recording in between: Ctrl+P (status window), Ctrl+R (new background colours,
/// nine Random(64) of the game generator), F3/F4 (ticks of the rotation) and Ctrl+S ("Effect" DS:E8B3), each as the game
/// does it (GameFlow, KeyHelpKeyScreen). The palette rotation of Stars runs (its DAC is compared as a rotation), the tones
/// go to <see cref="Sound"/>. Pictures are never committed (AGENTS.md 2.1).
/// </summary>
internal sealed class S10Battle
{
    /// <summary>standard.CFG with background Stars (Game Options s10_02).</summary>
    public static GameConfig Options => GameConfig.BombCfgDefaults with { Background = 1 };

    /// <summary>Games of the battle (main menu s10_01).</summary>
    public const int Games = 1;

    private readonly TurboPascalRandom _random;
    private readonly TurnInput _input = new() { MousePresent = true };
    private readonly MenuFonts _fonts;
    private RoundGame? _game;
    private TurnSession? _session;
    private RoundPlay? _play;
    private IEnumerator<RoundPoint>? _steps;
    private IEnumerator<TurnWait>? _turn;
    private Action<ShotFrame>? _frame;
    private int _waits;

    /// <param name="seedBeforeField">RandSeed before O8:0984 (from the stars of s10_04).</param>
    public S10Battle(uint seedBeforeField)
    {
        // Player 1 left, Mr. Stupid right (s10_04); the decision +0Eh only matters for the shop, which a battle of one game
        // never reaches.
        var mrStupid = Intelligence.Create(ComputerKind.MrStupid, 2, _ => 0);
        mrStupid.Player = 2;
        Records = new BattleRecords(
        [
            new BattlePlayer(new PlayerAccount(1, "Player 1"), PlayerControl.Keyboard, null, 1),
            new BattlePlayer(new PlayerAccount(2, "Mr. Stupid"), PlayerControl.Computer, (int)ComputerKind.MrStupid, 2)
            {
                Computer = mrStupid,
            },
        ]);
        RoundGame.InitializeRecords(Records);
        _random = new TurboPascalRandom(seedBeforeField);
        var fontPath = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException("Reference font missing (tools/claude/fetch-reference.sh).");
        _fonts = MenuFonts.Load(TestGameData.Load(), BitmapFontSource.ReadReference(fontPath));
        // [ORIGINAL] "BOMB PT": the rotation runs on INT 1Ch (0C79:0244), installed once at the program start.
        Rotation.Install(retrace: false);
    }

    /// <summary>The palette rotation of the program run (unit 0C79).</summary>
    public PaletteRotation Rotation { get; } = new();

    /// <summary>The tones of the round and of the turns.</summary>
    public SoundRecorder Sound { get; } = new();

    /// <summary>The settings of the battle as the game builds them (BattleOptions, review P2-3 of the final check round 6).</summary>
    public BattleOptions BattleSettings { get; } = BattleOptions.From(OptionsSettings.FromConfig(Options),
        SoundOptionsSettings.ForConfig(Options), Options, Games);

    public BattleRecords Records { get; }

    /// <summary>Game number (DS:47E2).</summary>
    public int Game { get; private set; }

    /// <summary>RandSeed before O8:0984 of the current game.</summary>
    public uint SeedBeforeField { get; private set; }

    /// <summary>RandSeed now.</summary>
    public uint Seed => _random.Seed;

    public RoundGame Round => _game ?? throw new InvalidOperationException("No round.");

    public PlayfieldScreen Screen { get; private set; } = null!;

    public PlayfieldTurnView View { get; private set; } = null!;

    public Playfield Field => Round.Field;

    public IReadOnlyList<TurnPlayer> Players => Round.Players;

    /// <summary>Record number on turn.</summary>
    public int ToMove => _play!.ToMove;

    /// <summary>The control of the record on turn.</summary>
    public PlayerControl ControlToMove => Records[ToMove].Control;

    /// <summary>The round is over.</summary>
    public bool Over { get; private set; }

    /// <summary>
    /// Starts the next game: from game 2 on the shuffle O3:2417 on the running RandSeed (<paramref name="seed"/> null), then
    /// the round O4[0] up to its first turn start. <paramref name="seed"/> sets RandSeed before O8:0984 instead (game 1, or
    /// a game whose start is found from its picture).
    /// </summary>
    public void StartGame(uint? seed = null, Action<string>? screen = null)
    {
        Game++;
        if (Game > 1)
            Records.Shuffle(_random);
        if (seed is { } s)
            _random.SetSeed(s);
        SeedBeforeField = _random.Seed;
        var config = Options;
        var n = Records.Count;
        var options = BattleSettings;
        _game = RoundGame.Prepare(Records, options.Playfield(n), _random, _game?.Field);
        Screen = new PlayfieldScreen(_fonts, _game.Field, _game.Wind, _game.Players.Select(p => p.Name).ToArray(),
            rotation: Rotation, paletteSpeed: config.PaletteSpeed);
        View = new PlayfieldTurnView(Screen, _fonts, _game.Wind);
        var settings = options.Round(config, _game.Wind, options.SoundEffects, Sound, f => _frame?.Invoke(f));
        _session = new TurnSession(_game.Field, _game.Players, _input, options.Turn(config, options.SoundEffects), View,
            _random);
        _play = new RoundPlay(_game.Field, _game.Players, _session, settings, _random, _game.Start);
        _steps = _play.Steps().GetEnumerator();
        Over = false;
        screen?.Invoke("start");
        _frame = screen is null ? null : _ => screen("frame");
        NextPoint(p => screen?.Invoke(p.Kind.ToString()));
        _frame = null;
    }

    /// <summary>The whole screen now with the turn view refreshed.</summary>
    public byte[] Picture()
    {
        View.Refresh();
        return Screen.Screen.Pixels.ToArray();
    }

    /// <summary>The field screen now (inside the round loop).</summary>
    public byte[] ScreenNow() => Field.Screen.Pixels.ToArray();

    /// <summary>
    /// Plays the turns of the computers and the round loop after them until a human is on turn (started up to its first
    /// input poll) or the round ends; <paramref name="screen"/> sees the field at every frame point, point of the round loop
    /// and wait of a computer turn.
    /// </summary>
    public void ToHuman(Action<string>? screen = null)
    {
        while (!Over && ControlToMove == PlayerControl.Computer)
        {
            StartTurn(screen);
            while (NextWait())
            {
                _input.ReleaseAll();
                if (screen is not null)
                    SightLines(screen);
                screen?.Invoke("computer");
            }

            EndTurn();
            _frame = screen is null ? null : _ => screen("frame");
            NextPoint(p => screen?.Invoke(p.Kind.ToString()));
            _frame = null;
        }

        if (!Over)
            StartTurn(screen);
    }

    private readonly Dictionary<ISightLines, int> _plans = new(ReferenceEqualityComparer.Instance);

    /// <summary>
    /// The sight lines of a plan the Rifleman or the Twanger just made (PlayfieldComputerSicht: each drawing over the
    /// screen for a moment, then the screen back): <paramref name="screen"/> sees each drawing.
    /// </summary>
    private void SightLines(Action<string> screen)
    {
        foreach (var p in Players)
        {
            if (p.Computer is not ISightLines s || (_plans.TryGetValue(s, out var n) && n == s.Plans))
                continue;
            _plans[s] = s.Plans;
            var pixels = Field.Screen.Pixels;
            foreach (var drawing in s.Drawings.Where(d => d.Count > 0))
            {
                var old = drawing.Select(d => (d.Address, pixels[d.Address])).ToList();
                foreach (var (a, color) in drawing)
                    pixels[a] = color;
                screen("sight");
                for (var i = old.Count - 1; i >= 0; i--)
                    pixels[old[i].Address] = old[i].Item2;
            }
        }
    }

    /// <summary>A key in the turn of the keyboard player held for <paramref name="times"/> polls of the input routine, one step each.</summary>
    public void Key(int scancode, int times = 1)
    {
        for (var i = 0; i < times; i++)
        {
            _input[scancode] = true;
            Assert.True(NextWait());
            ToInputPoll();
        }
    }

    /// <summary>A click (press and release) of the mouse player at (x, y) in the turn.</summary>
    public void Click(int x, int y, int buttons)
    {
        (_input.MouseX, _input.MouseY, _input.MouseButtons) = (x, y, buttons);
        Assert.True(NextWait());
        while (!IsInputPoll())
        {
            _input.MouseButtons = 0;
            Assert.True(NextWait());
        }

        _input.MouseButtons = 0;
    }

    /// <summary>
    /// A press of the mouse player at (x, y) held over several polls of the input routine (the numbers of the header change by
    /// one per poll while a button is down): held until <paramref name="done"/> holds after a poll, at most
    /// <paramref name="maxPolls"/>; then released. Returns the polls it was held.
    /// </summary>
    public int HoldUntil(int x, int y, int buttons, Func<bool> done, int maxPolls = 1000)
    {
        (_input.MouseX, _input.MouseY) = (x, y);
        var polls = 0;
        while (polls < maxPolls)
        {
            _input.MouseButtons = buttons;
            Assert.True(NextWait());
            while (!IsInputPoll())
                Assert.True(NextWait());
            polls++;
            if (done())
                break;
        }

        _input.MouseButtons = 0;
        Assert.True(NextWait());
        ToInputPoll();
        return polls;
    }

    /// <summary>
    /// Fires (Space for the keyboard, both buttons at (x, y) for the mouse), plays the round loop and the computers to the next
    /// human turn or the round end; <paramref name="screen"/> as in <see cref="ToHuman"/>.
    /// </summary>
    public void Fire(Action<string>? screen = null, (int X, int Y)? mouse = null)
    {
        if (mouse is { } m)
            (_input.MouseX, _input.MouseY, _input.MouseButtons) = (m.X, m.Y, 3);
        else
            _input[Scancode.Space] = true;
        while (NextWait())
        {
            Assert.False(IsInputPoll(), "The turn did not fire.");
            Assert.NotEqual(TurnPollSite.InfoMouse, _turn.Current.Site);
            _input.ReleaseAll();
            _input.MouseButtons = 0;
        }

        _input.MouseButtons = 0;
        EndTurn();
        _frame = screen is null ? null : _ => screen("frame");
        NextPoint(p => screen?.Invoke(p.Kind.ToString()));
        _frame = null;
        ToHuman(screen);
    }

    /// <summary>
    /// After the round end: the round end for the records (RoundGame.Finish), the team bonus and the sort of the rating
    /// (the rating the recording shows and saves at).
    /// </summary>
    public void EndRound()
    {
        Assert.True(Over, "The round is not over.");
        Round.Finish();
        Records.AddTeamBonus(_play!.WinnerTeam);
        Records.SortForRating();
    }

    /// <summary>
    /// Ctrl+S as GameFlow does it: [ORIGINAL] UC02:03DF–03F7 "Effect" DS:E8B3 on → 0 and NoSound, off → 1; the round and
    /// the turns read it from their next step (RoundPlay.Sound, A142).
    /// </summary>
    public void SoundSwitch()
    {
        var on = _play!.Sound;
        _play.Sound = !on;
        if (on)
            Sound.Play(SoundCommand.NoSound);
    }

    /// <summary>"Effect" DS:E8B3 of the round.</summary>
    public bool SoundEffects => _play!.Sound;

    /// <summary>
    /// Ctrl+R as GameFlow does it: [ORIGINAL] U431:000C, nine Random(64) of the game generator into DAC 30..59 and the
    /// buffer of the running rotation.
    /// </summary>
    public void NewColors()
    {
        Backgrounds.NewColors(Field.Palette, Rotation, _random);
        Screen.TakeDac(Backgrounds.FirstColor, Backgrounds.FirstColor + 29);
    }

    /// <summary>
    /// Ctrl+P as GameFlow and KeyHelpKeyScreen do it: the status window U431:0F1B over the screen of the moment with the
    /// options, Effect, Fly, game of games, wall and wind of the round.
    /// </summary>
    public StatusWindow StatusWindow()
    {
        var options = BattleSettings;
        var data = new StatusWindowData(options.Settings(), _play!.Sound, options.FlySound, Game, Games,
            (WallSetting)(int)Field.Wall, (WindSetting)Round.Wind.Level);
        View.Refresh();
        return new StatusWindow(_fonts.Default, Screen.Screen, Screen.Dac, data, () => null);
    }

    /// <summary>Runs the rotation for <paramref name="ticks"/> interrupts of INT 1Ch into the DAC of the screen.</summary>
    public void RotationTicks(int ticks)
    {
        for (var i = 0; i < ticks; i++)
            Screen.RunPaletteRotation(PaletteRotation.TimerTick);
    }

    private void StartTurn(Action<string>? screen)
    {
        _turn = _session!.Play(ToMove, ControlToMove).GetEnumerator();
        _waits = 0;
        if (ControlToMove == PlayerControl.Computer)
            return;
        Assert.True(NextWait());
        ToInputPoll();
        screen?.Invoke("human");
    }

    private void EndTurn()
    {
        _turn!.Dispose();
        _turn = null;
        _play!.NextTurn = new TurnOutcome();
    }

    /// <summary>Runs the round loop to the next turn start or the end.</summary>
    private void NextPoint(Action<RoundPoint> point)
    {
        while (_steps!.MoveNext())
        {
            // PlayfieldRoundScreen: the name of the dying record goes into the header (O4:4BB8–4C07).
            if (_steps.Current.Kind == RoundPointKind.DeathStart)
                View.DeathStarted(Players[_steps.Current.Player - 1]);
            point(_steps.Current);
            if (_steps.Current.Kind == RoundPointKind.TurnStart)
                return;
            if (_steps.Current.Kind is RoundPointKind.End or RoundPointKind.Exhausted)
            {
                Over = true;
                return;
            }
        }

        Over = true;
    }

    private void ToInputPoll()
    {
        while (!IsInputPoll())
        {
            _input.ReleaseAll();
            Assert.True(NextWait());
        }

        _input.ReleaseAll();
    }

    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_turn))]
    private bool NextWait()
    {
        if (_turn is null)
            throw new InvalidOperationException("No turn started.");
        if (++_waits > 200_000)
            Assert.Fail($"The turn does not end: {_turn.Current.Kind} {_turn.Current.Site}");
        return _turn.MoveNext();
    }

    private bool IsInputPoll() => _turn!.Current.Kind == TurnWaitKind.Poll && _turn.Current.Site == TurnPollSite.Input;
}
