using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The acceptance game of DOSBox session 9 (spur abgleich-s9, docs/analyse/bildvergleich-s9.md): five players (Player 1
/// keyboard, Player 2 mouse, Lobber, Rifleman, Twanger), three games, standard.CFG with background Stars. Unlike
/// <see cref="S5Session"/> the whole battle runs on one random generator as the game sequence O3[0] does
/// (<see cref="BattleSequence"/>): per game the shuffle, the round with every turn of the computers, the round end for the
/// records, the sort of the rating and the shop of the computers (no Random between two shuffles). Only RandSeed before
/// the playfield of game 1 is set from the picture (the program start, menus and the player selection before it are not
/// replayed). The rounds run on Core as in <see cref="S5Session"/>; of PlayfieldRoundScreen the driver takes what the
/// pictures show: the name of a dying record in the header and the sight lines of the Rifleman and the Twanger. Pictures
/// are never committed (AGENTS.md 2.1).
/// </summary>
internal sealed class S9Battle
{
    /// <summary>standard.CFG with background Stars (Game Options s9_02).</summary>
    public static GameConfig Options => GameConfig.BombCfgDefaults with { Background = 1 };

    /// <summary>Games of the battle (main menu s9_01).</summary>
    public const int Games = 3;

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

    /// <param name="seedBeforeField">RandSeed before O8:0984 of game 1 (from the stars of its first picture).</param>
    /// <param name="fieldOrder">Player numbers of game 1 from left to right (the shuffle before game 1 is not replayed).</param>
    /// <param name="decisions">Shop decisions +0Eh of Lobber, Rifleman and Twanger (Random(4) of the init, not replayed).</param>
    public S9Battle(uint seedBeforeField, int[] fieldOrder, (int Lobber, int Rifleman, int Twanger) decisions)
    {
        var players = new[]
        {
            Player(1, "Player 1", PlayerControl.Keyboard, null, 0),
            Player(2, "Player 2", PlayerControl.Mouse, null, 0),
            Player(3, "Lobber", PlayerControl.Computer, ComputerKind.Lobber, decisions.Lobber),
            Player(4, "Rifleman", PlayerControl.Computer, ComputerKind.Rifleman, decisions.Rifleman),
            Player(5, "Twanger", PlayerControl.Computer, ComputerKind.Twanger, decisions.Twanger),
        };
        Records = new BattleRecords(fieldOrder.Select(n => players[n - 1]));
        for (var i = 1; i <= Records.Count; i++)
        {
            if (Records[i].Computer is { } computer)
                computer.Player = i;
        }

        RoundGame.InitializeRecords(Records);
        _random = new TurboPascalRandom(seedBeforeField);
        var fontPath = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException("Reference font missing (tools/claude/fetch-reference.sh).");
        _fonts = MenuFonts.Load(TestGameData.Load(), BitmapFontSource.ReadReference(fontPath));
    }

    private static BattlePlayer Player(int number, string name, PlayerControl control, ComputerKind? kind, int decision)
    {
        Intelligence? computer = null;
        if (kind is { } k)
        {
            // The init draws Random(4) until the decision lies in the set of the kind; the wanted one comes first here.
            computer = Intelligence.Create(k, number, _ => decision - 1);
        }

        return new BattlePlayer(new PlayerAccount(number, name), control, kind is null ? null : (int)kind, number)
        {
            Computer = computer,
        };
    }

    public BattleRecords Records { get; }

    /// <summary>Game number 1..3 (DS:47E2).</summary>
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
        // The settings as the game builds them (BattleOptions, review P2-3 of the final check round 6): from the options
        // the menus start with for this BOMB.CFG and the games of the main menu.
        var options = BattleOptions.From(OptionsSettings.FromConfig(config), SoundOptionsSettings.ForConfig(config), config,
            Games);
        _game = RoundGame.Prepare(Records, options.Playfield(n), _random, _game?.Field);
        Screen = new PlayfieldScreen(_fonts, _game.Field, _game.Wind, _game.Players.Select(p => p.Name).ToArray());
        View = new PlayfieldTurnView(Screen, _fonts, _game.Wind);
        var settings = options.Round(config, _game.Wind, options.SoundEffects, frame: f => _frame?.Invoke(f));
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
    /// The shop after the rating, except after the last game: the computers buy by their decision (ComputerShopping, no
    /// Random), the humans leave with "Done" (no purchase in the recording).
    /// </summary>
    public void Shop()
    {
        Assert.NotEqual(Games, Game);
        foreach (var next in Records.ShopVisits(ItemCatalog.Original, computersCanBuy: true).ToList())
        {
            var player = Records[next];
            if (player.Control == PlayerControl.Computer)
                ComputerShopping.Visit(new Shop(player.Account, ItemCatalog.Original), player.Computer!.Decision);
        }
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
