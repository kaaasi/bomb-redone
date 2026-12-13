using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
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
/// A round of DOSBox session 5, blocks C and D (spur bilder-s5, docs/analyse/bildvergleich-s5.md): options of
/// standard.CFG (= BOMBCFG defaults), the records in the order of the round (account numbers left to right), the weapon
/// each record holds at the round start and RandSeed before the playfield O8:0984 (found from the picture of the round
/// start, see the report). The earlier rounds of the game are not replayed: what they leave in the records (stocks of
/// the cheat, weapon, start counters) is set here.
/// </summary>
/// <param name="Accounts">Account numbers of the records 1..N (left to right on the field).</param>
/// <param name="Weapons">Weapon of each record at the round start (0 = Lead Ball, field 1 of the weapon bar).</param>
/// <param name="RoundsStarted">Start counters +72h of the records before the round.</param>
/// <param name="CheatedStock">
/// Account numbers that used the cheat O7:0FA6 with W, G and D in an earlier round: all weapons 999, Herb and Vick 10,
/// shield, inertia and repulser 1000 (TurnSession.Cheat).
/// </param>
/// <param name="Shields">
/// Shield +4Eh left from earlier rounds for these account numbers (the cheat set 1000; hits of the earlier rounds took
/// an unknown part, the pictures bound it).
/// </param>
/// <param name="WeaponStocks">Weapon stocks (account number, weapon index) left from earlier rounds (shots fired).</param>
/// <param name="Scores">Score +06h of these account numbers from earlier rounds (status screen of the game; nothing spent).</param>
/// <param name="Sound">Receives the sound commands of the round loop (session 7, sound check); none by default.</param>
/// <param name="FlySound">Fly sound DS:E8B2 of the round (session 7); off by default.</param>
/// <param name="Loaded">
/// Records of a saved game or an earlier round (session 7, blocks B–E), already in the order of <paramref name="Accounts"/>:
/// they replace the new records, the cheat and the other values left from earlier rounds; null by default.
/// </param>
internal sealed record S5Round(
    uint SeedBeforeField,
    int[] Accounts,
    int[] Weapons,
    int[] RoundsStarted,
    int Wind,
    int Start,
    int[] CheatedStock,
    GameConfig? Options = null,
    IReadOnlyDictionary<int, int>? Shields = null,
    IReadOnlyDictionary<int, int>? Repulsers = null,
    IReadOnlyDictionary<int, int>? Scores = null,
    IReadOnlyDictionary<(int Account, int Weapon), int>? WeaponStocks = null,
    ISoundOutput? Sound = null,
    bool FlySound = false,
    BattleRecords? Loaded = null)
{
    public GameConfig Config => Options ?? GameConfig.BombCfgDefaults;

    public string[] Names => Loaded is null ? [.. Accounts.Select(PlayerSlot.DefaultName)] : [.. Loaded.InOrder.Select(r => r.Name)];
}

/// <summary>
/// Plays a round of session 5 like <see cref="S4Session"/> (turns with keys, the rest of the round loop between them),
/// but builds the round from <see cref="S5Round"/> instead of a new program run. Pictures are never committed
/// (AGENTS.md 2.1).
/// </summary>
internal sealed class S5Session
{
    private readonly S5Round _round;
    private readonly TurboPascalRandom _random;
    private readonly RoundGame _game;
    private readonly BattleRecords _records;
    private readonly TurnInput _input = new();
    private readonly TurnSession _session;
    private readonly RoundPlay _play;
    private readonly IEnumerator<RoundPoint> _steps;
    private IEnumerator<TurnWait>? _turn;
    private int _waits;
    private Action<ShotFrame>? _frame;

    public S5Session(S5Round round)
    {
        _round = round;
        var config = round.Config;
        var n = round.Accounts.Length;
        var records = round.Loaded ?? new BattleRecords(round.Accounts.Select(a =>
            new BattlePlayer(new PlayerAccount(a, PlayerSlot.DefaultName(a)), PlayerControl.Keyboard, null, a)));
        if (round.Loaded is null)
            RoundGame.InitializeRecords(records);
        for (var i = 0; i < n && round.Loaded is null; i++)
        {
            var r = records.InOrder[i];
            r.Weapon = round.Weapons[i];
            r.RoundsStarted = round.RoundsStarted[i];
            if (round.CheatedStock.Contains(round.Accounts[i]))
            {
                for (var w = 0; w < TurnPlayer.Weapons; w++)
                    r.Account.SetStock(ItemKind.Weapon, w, 999);
                for (var g = 0; g < 2; g++)
                    r.Account.SetStock(ItemKind.Guidance, g, 10);
                for (var d = 0; d < ItemCatalog.DefenseTable.Count; d++)
                    r.Account.SetStock(ItemKind.Defense, d, 1000);
            }

            if (round.Shields?.TryGetValue(round.Accounts[i], out var shield) == true)
                r.Account.SetStock(ItemKind.Defense, Damage.Shield, shield);
            if (round.Repulsers?.TryGetValue(round.Accounts[i], out var repulser) == true)
                r.Account.SetStock(ItemKind.Defense, Damage.Repulser, repulser);
            if (round.Scores?.TryGetValue(round.Accounts[i], out var score) == true)
                r.Account.Score = score;
            foreach (var ((account, weapon), stock) in round.WeaponStocks ?? new Dictionary<(int, int), int>())
            {
                if (account == round.Accounts[i])
                    r.Account.SetStock(ItemKind.Weapon, weapon, stock);
            }
        }

        _records = records;
        _random = new TurboPascalRandom(round.SeedBeforeField);
        _game = RoundGame.Prepare(records, PlayfieldOptions.FromConfig(config, n), _random);
        Assert.Equal(round.Wind, _game.Wind.Value);
        Assert.Equal(round.Start, _game.Start.Player);
        Assert.Equal(round.Names, _game.Players.Select(p => p.Name));

        var fontPath = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException(
                "Reference font missing (tools/claude/fetch-reference.sh fetches schriften/ to ~/referenz).");
        var fonts = MenuFonts.Load(TestGameData.Load(), BitmapFontSource.ReadReference(fontPath));
        Screen = new PlayfieldScreen(fonts, _game.Field, _game.Wind, _game.Players.Select(p => p.Name).ToArray());
        View = new PlayfieldTurnView(Screen, fonts, _game.Wind);

        var settings = new RoundSettings(config.ShotSpeed, _game.Wind.Value, config.CrumblePercent, config.TanksFall,
            config.SoundEffects, config.ShotTrail, f => _frame?.Invoke(f), Output: round.Sound, FlySound: round.FlySound);
        var turnSettings = new TurnSettings(Sound: round.Sound is not null && config.SoundEffects);
        _session = new TurnSession(_game.Field, _game.Players, _input, turnSettings, View, _random);
        _play = new RoundPlay(_game.Field, _game.Players, _session, settings, _random, _game.Start);
        _steps = _play.Steps().GetEnumerator();
        NextTurnStart();
    }

    public Playfield Field => _game.Field;

    public PlayfieldScreen Screen { get; }

    public PlayfieldTurnView View { get; }

    public IReadOnlyList<TurnPlayer> Players => _game.Players;

    public int ToMove => _play.ToMove;

    /// <summary>RandSeed now (DS:3AD6).</summary>
    public uint Seed => _random.Seed;

    /// <summary>Sets RandSeed (session 7: the part of a shot's sound that does not depend on it).</summary>
    public void Reseed(uint seed) => _random.SetSeed(seed);

    /// <summary>The whole screen now.</summary>
    public byte[] Picture()
    {
        View.Refresh();
        return Screen.Screen.Pixels.ToArray();
    }

    /// <summary>Plays the turn of <paramref name="shot"/> and the rest of the round loop up to the next turn start.</summary>
    public void Fire(S4Shot shot, Action<ShotFrame>? frame = null)
    {
        Shoot(shot);
        _frame = frame;
        NextTurnStart();
        _frame = null;
    }

    /// <summary>
    /// Plays the turn of <paramref name="shot"/> that ends the round and the round loop up to its end; returns the points
    /// of the loop after the shot (deaths, lightning).
    /// </summary>
    public List<RoundPointKind> FireToEnd(S4Shot shot, Action<ShotFrame>? frame = null) =>
        [.. FireUntil(shot, p => p.Kind is RoundPointKind.End or RoundPointKind.TurnStart, frame).Select(p => p.Kind)];

    /// <summary>
    /// Plays the turn of <paramref name="shot"/> and the round loop after it up to the first point for which
    /// <paramref name="stop"/> holds (included); returns the points after the shot.
    /// </summary>
    public List<RoundPoint> FireUntil(S4Shot shot, Func<RoundPoint, bool> stop, Action<ShotFrame>? frame = null)
    {
        Shoot(shot);
        return Continue(stop, frame);
    }

    /// <summary>The round loop after a turn up to the first point for which <paramref name="stop"/> holds (included).</summary>
    public List<RoundPoint> Continue(Func<RoundPoint, bool> stop, Action<ShotFrame>? frame = null)
    {
        _frame = frame;
        var points = new List<RoundPoint>();
        while (_steps.MoveNext())
        {
            points.Add(_steps.Current);
            if (stop(_steps.Current))
                break;
        }

        _frame = null;
        return points;
    }

    /// <summary>
    /// After <see cref="FireUntil"/> stopped inside the round loop: the rest of the loop up to the next turn start or the
    /// end of the round (included).
    /// </summary>
    public List<RoundPoint> Continue()
    {
        var points = new List<RoundPoint>();
        while (_steps.MoveNext())
        {
            points.Add(_steps.Current);
            if (_steps.Current.Kind is RoundPointKind.End or RoundPointKind.TurnStart)
                break;
        }

        return points;
    }

    /// <summary>The whole screen now without refreshing the turn view (inside the round loop, e.g. at a death).</summary>
    public byte[] ScreenNow() => Screen.Screen.Pixels.ToArray();

    /// <summary>
    /// Pattern and detonation for the next MIRV shot (MIRV dialog O4:13D4 with ↓ and Enter on both pages); the callback
    /// sees each page (1, 2) with the chosen line marked, before Enter.
    /// </summary>
    public (int Pattern, int Detonation, Action<int>? Page)? NextMirv { get; set; }

    /// <summary>Aims, fires with Space, ends the turn and, for the MIRV, runs its dialog (as PlayfieldTurnDriver).</summary>
    private void Shoot(S4Shot shot)
    {
        Aim(shot);
        _input[Scancode.Space] = true;
        while (NextWait())
        {
            Assert.False(IsInputPoll(), "The turn did not fire.");
            _input.ReleaseAll();
        }

        _turn.Dispose();
        _turn = null;
        _play.NextTurn = new TurnOutcome();
        if (shot.Weapon != TurnPlayer.Mirv)
            return;

        var (pattern, detonation, page) = NextMirv ?? throw new InvalidOperationException("MIRV without a choice.");
        NextMirv = null;
        using var dialog = _session.MirvSetup(shot.Record, PlayerControl.Keyboard).GetEnumerator();
        MirvPage(dialog, TurnPollSite.MirvKey1, pattern, 1, page);
        MirvPage(dialog, TurnPollSite.MirvKey2, detonation, 2, page);
        Assert.False(dialog.MoveNext());
        Assert.Equal((pattern, detonation), _session.MirvChoice);
        _play.NextTurn = new TurnOutcome((MirvPattern)pattern, (MirvDetonation)detonation);
    }

    private void MirvPage(IEnumerator<TurnWait> dialog, TurnPollSite site, int line, int number, Action<int>? page)
    {
        void ToPoll()
        {
            Assert.True(dialog.MoveNext());
            for (var waits = 0; !(dialog.Current.Kind == TurnWaitKind.Poll && dialog.Current.Site == site); waits++)
            {
                if (waits >= MaxTurnWaits)
                    Assert.Fail($"The MIRV dialog does not reach {site} after {MaxTurnWaits} waits.");
                _input.ReleaseAll();
                Assert.True(dialog.MoveNext());
            }

            _input.ReleaseAll();
        }

        ToPoll();
        for (var i = 0; i < line; i++)
        {
            _input[Scancode.Down] = true;
            ToPoll();
        }

        ToPoll();
        page?.Invoke(number);
        _input[Scancode.Enter] = true;
    }

    /// <summary>The turn of <paramref name="shot"/> without the key that fires (weapon, direction, angle, power by keys).</summary>
    public void Aim(S4Shot shot)
    {
        Assert.Equal(shot.Record, _play.ToMove);
        var tank = Players[shot.Record - 1].Tank;
        Start();
        for (var polls = 0; polls < 3000 && NextKey(tank, shot) is { } key; polls++)
            Step(key);

        Assert.Equal((shot.Weapon, shot.Direction, shot.Angle, shot.Power),
            (tank.Weapon, tank.Direction, tank.Angle, tank.Power));
    }

    /// <summary>
    /// The cheat O7:0F76 in the turn of the player to move: keypad Insert + Delete, the letters one after another (W, G,
    /// D), Insert + Delete again (README of the recording: F12 held = both keys).
    /// </summary>
    public void Cheat(params int[] letters)
    {
        Start();
        _input[Scancode.PadDelete] = true;
        _input[Scancode.PadInsert] = true;
        Assert.True(NextWait());
        foreach (var letter in letters)
        {
            Assert.Equal(TurnPollSite.Cheat, _turn.Current.Site);
            _input.ReleaseAll();
            _input[letter] = true;
            Assert.True(NextWait());
        }

        Assert.Equal(TurnPollSite.Cheat, _turn.Current.Site);
        _input.ReleaseAll();
        _input[Scancode.PadDelete] = true;
        _input[Scancode.PadInsert] = true;
        Assert.True(NextWait());
        ToInputPoll();
    }

    /// <summary>Key 1..9, 0 in the turn: the tank info O9:0040 opens and waits for a key (the screen shows the window).</summary>
    public void OpenTankInfo(int number)
    {
        Start();
        _input[number == 10 ? Scancode.Digit0 : Scancode.Digit1 + number - 1] = true;
        Assert.True(NextWait());
        while (!(_turn.Current.Kind == TurnWaitKind.Poll && _turn.Current.Site == TurnPollSite.InfoKey))
        {
            _input.ReleaseAll();
            Assert.True(NextWait());
        }

        Assert.True(View.WindowOpen);
    }

    /// <summary>A key closes the tank info; the turn goes on to its next poll.</summary>
    public void CloseTankInfo()
    {
        _input.TypeKey((byte)' ', Scancode.Space);
        Assert.True(NextWait());
        ToInputPoll();
        Assert.False(View.WindowOpen);
    }

    /// <summary>
    /// A shot with guidance: aims, toggles Herb / Vick with <paramref name="guidance"/> (H, V), fires with Space; at the
    /// target bar of O9:092E <paramref name="bar"/> sees the screen, Enter keeps the target; then the round loop up to the
    /// next turn start. <paramref name="arrows"/> (session 7: Scancode.Right / Left) are typed at the bar one per poll
    /// before Enter.
    /// </summary>
    public void FireGuided(S4Shot shot, int[] guidance, Action? bar = null, int[]? arrows = null)
    {
        TurnGuided(shot, guidance, bar, arrows);
        NextTurnStart();
    }

    /// <summary>
    /// The turn of <see cref="FireGuided"/> up to the shot (session 7); the round loop after it runs with
    /// <see cref="Continue(Func{RoundPoint, bool}, Action{ShotFrame}?)"/>.
    /// </summary>
    public void TurnGuided(S4Shot shot, int[] guidance, Action? bar = null, int[]? arrows = null)
    {
        Aim(shot);
        foreach (var key in guidance)
            Step(key);
        _input[Scancode.Space] = true;
        var shown = false;
        var typed = 0;
        while (NextWait())
        {
            Assert.False(IsInputPoll(), "The turn did not fire.");
            _input.ReleaseAll();
            if (_turn.Current is { Kind: TurnWaitKind.Poll, Site: TurnPollSite.TargetKey } && !shown && typed < (arrows?.Length ?? 0))
            {
                _input.TypeKey(0, (byte)arrows![typed++]);
            }
            else if (_turn.Current is { Kind: TurnWaitKind.Poll, Site: TurnPollSite.TargetKey } && !shown)
            {
                shown = true;
                bar?.Invoke();
                _input.TypeKey(13, Scancode.Enter);
            }
        }

        Assert.True(shown, "No target bar.");
        _turn.Dispose();
        _turn = null;
        _play.NextTurn = new TurnOutcome();
    }

    /// <summary>
    /// Ctrl+M and Y in the turn of the player to move: the query over the screen (<paramref name="query"/> sees it),
    /// then Mass Kill (RoundPlay.MassKill) and the screen back.
    /// </summary>
    public void MassKill(Action? query = null)
    {
        Start();
        View.ShowMassKill();
        query?.Invoke();
        _play.MassKill();
        View.CloseMassKill();
    }

    /// <summary>
    /// After the round end: the round end for the records (RoundGame.Finish), the bonus of the winning team and the sort
    /// before the status screen (BattleSequence).
    /// </summary>
    public BattleRecords FinishRound()
    {
        _game.Finish();
        _records.AddTeamBonus(_play.WinnerTeam);
        _records.SortForRating();
        return _records;
    }

    /// <summary>Starts the turn of the player to move up to its first poll of O7:0EF7.</summary>
    public void StartTurn() => Start();

    /// <summary>
    /// Session 7, block D: a click with <paramref name="buttons"/> at (x, y) in the turn of a mouse player (the control of
    /// <see cref="S5Round.Loaded"/>); the buttons go up at the next poll. Stops at the next poll of the input routine or of
    /// the tank info (O9:0875) the click opened.
    /// </summary>
    public void Click(int x, int y, int buttons = 1)
    {
        Start();
        _input.MouseX = x;
        _input.MouseY = y;
        _input.MouseButtons = buttons;
        Assert.True(NextWait());
        while (!(IsInputPoll() || _turn.Current is { Kind: TurnWaitKind.Poll, Site: TurnPollSite.InfoMouse }))
        {
            _input.MouseButtons = 0;
            Assert.True(NextWait());
        }

        _input.MouseButtons = 0;
    }

    /// <summary>Session 7, block D: in the open tank info a click closes it; the turn goes on to its next input poll.</summary>
    public void CloseTankInfoByClick()
    {
        Assert.Equal(TurnPollSite.InfoMouse, _turn?.Current.Site);
        _input.MouseButtons = 1;
        Assert.True(NextWait());
        ToInputPoll();
        Assert.False(View.WindowOpen);
    }

    /// <summary>
    /// Session 7, block D: both buttons at (160, 100) in the field fire (O7:0EF7; on a pixel of a player colour they would
    /// open the tank info first); at the mouse target bar of O9:092E <paramref name="bar"/> sees the screen, then a click
    /// at (x, y) chooses the target. The round loop after the shot runs with
    /// <see cref="Continue(Func{RoundPoint, bool}, Action{ShotFrame}?)"/> or <see cref="ToNextTurn"/>.
    /// </summary>
    public void TurnMouse(int x, int y, Action? bar = null)
    {
        Start();
        (_input.MouseX, _input.MouseY, _input.MouseButtons) = (160, 100, 3);
        var shown = false;
        while (NextWait())
        {
            Assert.False(IsInputPoll(), "The turn did not fire.");
            Assert.NotEqual(TurnPollSite.InfoMouse, _turn.Current.Site);
            _input.MouseButtons = 0;
            if (_turn.Current is { Kind: TurnWaitKind.Poll, Site: TurnPollSite.TargetMouse } && !shown)
            {
                shown = true;
                bar?.Invoke();
                (_input.MouseX, _input.MouseY, _input.MouseButtons) = (x, y, 1);
            }
        }

        Assert.True(shown, "No target bar.");
        _turn.Dispose();
        _turn = null;
        _play.NextTurn = new TurnOutcome();
    }

    /// <summary>The round loop after a turn up to the next turn start.</summary>
    public void ToNextTurn() => NextTurnStart();

    /// <summary>
    /// Session 7, block E: the turn of a computer (control of <see cref="S5Round.Loaded"/>) to its end; the round loop after
    /// it runs with <see cref="Continue(Func{RoundPoint, bool}, Action{ShotFrame}?)"/> or <see cref="ToNextTurn"/>.
    /// </summary>
    public void TurnComputer()
    {
        Assert.Equal(PlayerControl.Computer, _round.Loaded?.InOrder[_play.ToMove - 1].Control);
        Start();
        while (NextWait())
            _input.ReleaseAll();

        _turn.Dispose();
        _turn = null;
        _play.NextTurn = new TurnOutcome();
    }

    private void Start()
    {
        if (_turn is not null)
            return;
        var control = _round.Loaded?.InOrder[_play.ToMove - 1].Control ?? PlayerControl.Keyboard;
        _input.MousePresent = control == PlayerControl.Mouse;
        _turn = _session.Play(_play.ToMove, control).GetEnumerator();
        _waits = 0;
        Assert.True(NextWait());
        ToInputPoll();
    }

    private void Step(int scancode)
    {
        _input[scancode] = true;
        Assert.True(NextWait());
        ToInputPoll();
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

    /// <summary>
    /// The next wait of the turn; its Sound / NoSound / Delay go to <see cref="S5Round.Sound"/> (session 7). A turn with more
    /// than <see cref="MaxTurnWaits"/> waits fails instead of hanging every loop over it (issue #320).
    /// </summary>
    [System.Diagnostics.CodeAnalysis.MemberNotNull(nameof(_turn))]
    private bool NextWait()
    {
        if (_turn is null)
            throw new InvalidOperationException("No turn started.");
        if (++_waits > MaxTurnWaits)
        {
            var tank = Players[_play.ToMove - 1].Tank;
            Assert.Fail($"The turn does not end after {MaxTurnWaits} waits: {_turn.Current.Kind} {_turn.Current.Site}, " +
                $"{_session.Commands.Count} commands, last {string.Join(",", _session.Commands.TakeLast(20))}, " +
                $"angle {tank.Angle} power {tank.Power}");
        }

        if (!_turn.MoveNext())
            return false;
        var w = _turn.Current;
        switch (w.Kind)
        {
            case TurnWaitKind.Sound:
                _round.Sound?.Play(SoundCommand.Sound(w.Value));
                break;
            case TurnWaitKind.NoSound:
                _round.Sound?.Play(SoundCommand.NoSound);
                break;
            case TurnWaitKind.Delay:
                _round.Sound?.Play(SoundCommand.Delay(w.Value));
                break;
        }

        return true;
    }

    /// <summary>Upper bound of the waits of one turn (a computer turn of session 7 needs far fewer).</summary>
    private const int MaxTurnWaits = 200_000;

    private bool IsInputPoll() => _turn!.Current.Kind == TurnWaitKind.Poll && _turn.Current.Site == TurnPollSite.Input;

    private static int? NextKey(PlayfieldTank tank, S4Shot shot)
    {
        if (tank.Weapon != shot.Weapon)
            return Scancode.Tab;
        if (tank.Direction != shot.Direction)
            return Scancode.I;
        if (tank.Angle != shot.Angle)
            return (tank.Angle < shot.Angle) == (tank.Direction > 0) ? Scancode.Left : Scancode.Right;
        if (Math.Abs(tank.Power - shot.Power) >= 100)
            return tank.Power < shot.Power ? Scancode.PageUp : Scancode.PageDown;
        if (tank.Power != shot.Power)
            return tank.Power < shot.Power ? Scancode.Up : Scancode.Down;
        return null;
    }

    private void NextTurnStart()
    {
        while (_steps.MoveNext())
        {
            if (_steps.Current.Kind == RoundPointKind.TurnStart)
                return;
            Assert.NotEqual(RoundPointKind.End, _steps.Current.Kind);
        }

        Assert.Fail("The round ended.");
    }

    /// <summary>
    /// The colours of the picture whose DAC entry differs from ours, except the rotated entries 30..49 of Stars: those
    /// must be a rotation of ours (the rotor runs while the picture is taken; the picture fixes no step).
    /// </summary>
    public static List<int> DacDifferencesStars(byte[] pixels, byte[] palette, ReadOnlySpan<byte> dac)
    {
        var result = new List<int>();
        foreach (var c in pixels.Select(p => (int)p).Distinct().Order())
        {
            if (c is >= 30 and < 50)
                continue;
            if (!palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.Slice(3 * c, 3))))
                result.Add(c);
        }

        var ours = PlayfieldSession.Rgb8(dac.Slice(3 * 30, 60));
        var theirs = palette.AsSpan(3 * 30, 60).ToArray();
        if (!Enumerable.Range(0, 20).Any(k => Enumerable.Range(0, 60).All(i => theirs[i] == ours[(i + 3 * k) % 60])))
            result.Add(30);
        return result;
    }

    /// <summary>
    /// The colours of the picture whose DAC entry differs from ours, except the rotated entries 30..59 of a gradient
    /// background (U431:000C): those must be a window of the buffer the round starts the rotation with
    /// (<see cref="PlayfieldBackgroundPictureTests.Window"/>; the picture fixes no step of the rotor).
    /// </summary>
    public static List<int> DacDifferencesGradient(byte[] pixels, byte[] palette, ReadOnlySpan<byte> dac, byte[] buffer)
    {
        var result = new List<int>();
        foreach (var c in pixels.Select(p => (int)p).Distinct().Order())
        {
            if (c is >= 30 and < 60)
                continue;
            if (!palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.Slice(3 * c, 3))))
                result.Add(c);
        }

        if (PlayfieldBackgroundPictureTests.Window(buffer, PlayfieldBackgroundPictureTests.Entries(palette)) < 0)
            result.Add(30);
        return result;
    }
}
