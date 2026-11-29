using BombRedone.Core.Battle;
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

/// <summary>A shot of a turn: record, angle 0..90, direction ±1, power, weapon (1 = Incinerator, chosen in a new record).</summary>
internal readonly record struct S4Shot(int Record, int Angle, int Direction, int Power, int Weapon = 1);

/// <summary>
/// A round of DOSBox session 4 (spur bilder-s4-zug, docs/analyse/zug.md section 8): a new program run with two human
/// players, options of standard.CFG (= BOMBCFG defaults) with the wall and background 0 (None) changed, RandSeed before
/// the shuffle from <c>bombtool seed</c>.
/// </summary>
internal sealed record S4Round(WallSetting Wall, uint SeedBeforeShuffle, int Wind, int Start, string[] Names)
{
    public GameConfig Config => GameConfig.BombCfgDefaults with { Wall = Wall, Background = 0 };
}

/// <summary>
/// Plays a round of session 4 like the original from the battle on: <see cref="BattleSequence"/> shuffles,
/// <see cref="RoundGame.Prepare"/> builds the round, <see cref="RoundPlay"/> runs the turns, and each turn is played by
/// <see cref="TurnSession"/> with keys (I flips the direction, the arrows turn the barrel, PageUp/PageDown and the
/// arrows set the power, Tab the weapon, Space fires) as the player did. Field compared: frame and field x 8..312,
/// y 28..192 (as the session 3 tests). Pictures are never committed (AGENTS.md 2.1).
/// </summary>
internal sealed class S4Session
{
    private readonly S4Round _round;
    private readonly TurboPascalRandom _random;
    private readonly RoundGame _game;
    private readonly TurnInput _input = new();
    private readonly TurnSession _session;
    private readonly RoundPlay _play;
    private readonly IEnumerator<RoundPoint> _steps;
    private IEnumerator<TurnWait>? _turn;
    private Action<ShotFrame>? _frame;

    public S4Session(S4Round round)
    {
        _round = round;
        var config = round.Config;
        _random = new TurboPascalRandom(round.SeedBeforeShuffle);
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        var battle = new BattleSequence(records, config.GamesToPlay, false, _random, null, ItemCatalog.Original);
        Assert.Equal(BattleStepKind.Round, battle.Start().Kind);
        _game = RoundGame.Prepare(records, PlayfieldOptions.FromConfig(config, 2), _random);
        Assert.Equal(round.Wind, _game.Wind.Value);
        Assert.Equal(round.Start, _game.Start.Player);
        Assert.Equal(round.Names, _game.Players.Select(p => p.Name));
        Assert.Equal(0, _game.Field.BackgroundNumber);

        // Header, weapon bar and windows as on the screen of the original (O8:0984, O4:44A7, O7:040C, O9).
        var fontPath = BitmapFontSource.FindReference(BitmapFontSource.DefaultSearchDirectories())
            ?? throw new InvalidOperationException(
                "Reference font missing (tools/claude/fetch-reference.sh fetches schriften/ to ~/referenz).");
        var fonts = MenuFonts.Load(TestGameData.Load(), BitmapFontSource.ReadReference(fontPath));
        Screen = new PlayfieldScreen(fonts, _game.Field, _game.Wind, _game.Players.Select(p => p.Name).ToArray());
        View = new PlayfieldTurnView(Screen, fonts, _game.Wind);

        var settings = new RoundSettings(config.ShotSpeed, _game.Wind.Value, config.CrumblePercent, config.TanksFall,
            config.SoundEffects, config.ShotTrail, f => _frame?.Invoke(f));
        _session = new TurnSession(_game.Field, _game.Players, _input, new TurnSettings(), View);
        _play = new RoundPlay(_game.Field, _game.Players, _session, settings, _random, _game.Start);
        _steps = _play.Steps().GetEnumerator();
        NextTurnStart();
    }

    public Playfield Field => _game.Field;

    /// <summary>The whole screen (header, weapon bar, field, windows).</summary>
    public PlayfieldScreen Screen { get; }

    public PlayfieldTurnView View { get; }

    public IReadOnlyList<TurnPlayer> Players => _game.Players;

    public int ToMove => _play.ToMove;

    /// <summary>Settings of the weapon as <see cref="RoundPlay"/> passes them (ShotSettings of the round).</summary>
    public ShotSettings ShotSettings
    {
        get
        {
            var config = _round.Config;
            return new ShotSettings(config.ShotSpeed, _game.Wind.Value, config.ShotTrail, config.SoundEffects, null,
                config.CrumblePercent);
        }
    }

    /// <summary>The whole screen now: field and DAC taken from Core unless a window covers the field.</summary>
    public byte[] Picture()
    {
        View.Refresh();
        return Screen.Screen.Pixels.ToArray();
    }

    /// <summary>Plays the turn of <paramref name="shot"/> and the rest of the round loop up to the next turn start.</summary>
    /// <param name="frame">Called at every picture of the shot and after it (flight ticks, explosion, landslide, fall).</param>
    public void Fire(S4Shot shot, Action<ShotFrame>? frame = null)
    {
        Aim(shot);
        _input[Scancode.Space] = true;
        while (_turn!.MoveNext())
        {
            Assert.False(IsInputPoll(), "The turn did not fire.");
            _input.ReleaseAll();
        }

        _turn.Dispose();
        _turn = null;
        _play.NextTurn = new TurnOutcome();
        _frame = frame;
        NextTurnStart();
        _frame = null;
    }

    /// <summary>
    /// Plays the turn of <paramref name="shot"/> up to the key that fires; the shot itself is then fired with
    /// <see cref="BallisticShot.Fire"/> to watch each step at the head of the flight loop O4:060A (the screenshot of the
    /// emulator can fall between two ticks). The round cannot go on afterwards.
    /// </summary>
    public void FireWatched(S4Shot shot, Action<ShotStep> step)
    {
        Aim(shot);
        var tank = Players[shot.Record - 1].Tank;
        BallisticShot.Fire(Field, tank, ShotSettings, _random, step);
    }

    /// <summary>
    /// The turn of <paramref name="shot"/> without the last key: weapon, direction, angle and power are set as the player
    /// did with the keys; the turn coroutine stays at the poll of O7:0EF7 before the shot.
    /// </summary>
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
    /// Holds <paramref name="scancode"/> (← or →) step by step until the barrel stands at <paramref name="angle"/> in
    /// <paramref name="direction"/>: over 90° the direction flips and the angle counts down (O7:07D9, runde.md 6.2).
    /// </summary>
    public void Turn(int scancode, int angle, int direction)
    {
        var tank = Players[_play.ToMove - 1].Tank;
        Start();
        for (var polls = 0; polls < 400 && (tank.Angle, tank.Direction) != (angle, direction); polls++)
            Step(scancode);
        Assert.Equal((angle, direction), (tank.Angle, tank.Direction));
    }

    /// <summary>Key 1..9, 0 in the turn: the tank info O9:0040 opens and waits for a key (the screen shows the window).</summary>
    public void OpenTankInfo(int number)
    {
        Start();
        _input[number == 10 ? Scancode.Digit0 : Scancode.Digit1 + number - 1] = true;
        Assert.True(_turn!.MoveNext());
        while (!(_turn.Current.Kind == TurnWaitKind.Poll && _turn.Current.Site == TurnPollSite.InfoKey))
        {
            _input.ReleaseAll();
            Assert.True(_turn.MoveNext());
        }

        Assert.True(View.WindowOpen);
    }

    /// <summary>A key closes the tank info; the turn goes on to its next poll.</summary>
    public void CloseTankInfo()
    {
        _input.TypeKey((byte)' ', Scancode.Space);
        Assert.True(_turn!.MoveNext());
        ToInputPoll();
        Assert.False(View.WindowOpen);
    }

    /// <summary>
    /// Starts the turn of the player to move (O7:040C: weapon bar, frame, the four fields) up to its first poll of O7:0EF7;
    /// nothing if it runs.
    /// </summary>
    public void StartTurn() => Start();

    /// <summary>Starts the turn coroutine if needed; it stands at a poll of O7:0EF7 with all keys up.</summary>
    private void Start()
    {
        if (_turn is not null)
            return;
        _turn = _session.Play(_play.ToMove, PlayerControl.Keyboard).GetEnumerator();
        Assert.True(_turn.MoveNext());
        ToInputPoll();
    }

    /// <summary>One key at the poll: the turn reads it and runs on to its next poll of O7:0EF7.</summary>
    private void Step(int scancode)
    {
        _input[scancode] = true;
        Assert.True(_turn!.MoveNext());
        ToInputPoll();
    }

    /// <summary>Runs to the next poll of O7:0EF7; every wait on the way passes with all keys up.</summary>
    private void ToInputPoll()
    {
        while (!IsInputPoll())
        {
            _input.ReleaseAll();
            Assert.True(_turn!.MoveNext());
        }

        _input.ReleaseAll();
    }

    private bool IsInputPoll() => _turn!.Current.Kind == TurnWaitKind.Poll && _turn.Current.Site == TurnPollSite.Input;

    /// <summary>
    /// The key toward the aim; null when the aim is reached. The arrow ← is command 1 (angle + direction, runde.md 6.3),
    /// → command 2.
    /// </summary>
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

    /// <summary>Indices of frame and field (x 8..312, y 28..192).</summary>
    public static IEnumerable<int> FieldIndices()
    {
        for (var y = 28; y <= 192; y++)
        {
            for (var x = 8; x <= 312; x++)
                yield return y * 320 + x;
        }
    }

    /// <summary>Pixels of frame and field in which <paramref name="ours"/> differs from the picture.</summary>
    public static List<int> FieldDifferences(byte[] pixels, ReadOnlySpan<byte> ours)
    {
        var result = new List<int>();
        foreach (var i in FieldIndices())
        {
            if (pixels[i] != ours[i])
                result.Add(i);
        }

        return result;
    }
}
