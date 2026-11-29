using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;
using BombRedone.Formats;

namespace BombRedone.UI.Tests.Screens;

/// <summary>A shot of a turn: record, angle 0..90, direction ±1, power, weapon (1 = Baby Missile).</summary>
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

        var settings = new RoundSettings(config.ShotSpeed, _game.Wind.Value, config.CrumblePercent, config.TanksFall,
            config.SoundEffects, config.ShotTrail, f => _frame?.Invoke(f));
        _session = new TurnSession(_game.Field, _game.Players, _input, new TurnSettings());
        _play = new RoundPlay(_game.Field, _game.Players, _session, settings, _random, _game.Start);
        _steps = _play.Steps().GetEnumerator();
        NextTurnStart();
    }

    public Playfield Field => _game.Field;

    public IReadOnlyList<TurnPlayer> Players => _game.Players;

    public int ToMove => _play.ToMove;

    public TurboPascalRandom Random => _random;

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

    /// <summary>Plays the turn of <paramref name="shot"/> and the rest of the round loop up to the next turn start.</summary>
    /// <param name="frame">Called at every picture of the shot and after it (flight ticks, explosion, landslide, fall).</param>
    public void Fire(S4Shot shot, Action<ShotFrame>? frame = null)
    {
        Aim(shot);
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
    /// did with the keys; the turn coroutine stays at the poll before the shot.
    /// </summary>
    public void Aim(S4Shot shot)
    {
        Assert.Equal(shot.Record, _play.ToMove);
        var tank = Players[shot.Record - 1].Tank;
        var polls = 0;
        foreach (var w in _session.Play(shot.Record, PlayerControl.Keyboard))
        {
            _input.ReleaseAll();
            if (w.Kind != TurnWaitKind.Poll || w.Site != TurnPollSite.Input)
                continue;
            var key = NextKey(tank, shot);
            if (key is null || ++polls > 3000)
                break;
            _input[key.Value] = true;
        }

        _input.ReleaseAll();
        Assert.Equal((shot.Weapon, shot.Direction, shot.Angle, shot.Power),
            (tank.Weapon, tank.Direction, tank.Angle, tank.Power));
    }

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

    /// <summary>Number of differing pixels of frame and field, stopping at <paramref name="limit"/>.</summary>
    public static int CountDifferences(byte[] pixels, ReadOnlySpan<byte> ours, int limit = int.MaxValue)
    {
        var n = 0;
        for (var y = 28; y <= 192; y++)
        {
            var row = y * 320;
            for (var x = 8; x <= 312; x++)
            {
                if (pixels[row + x] != ours[row + x] && ++n >= limit)
                    return n;
            }
        }

        return n;
    }

    /// <summary>
    /// The colours of frame and field in the picture whose DAC entry differs from <paramref name="dac"/> (6 bit). Colours
    /// the game never sets (terrain 2, frame 13: EGA colours of the VGA BIOS) are skipped, as in PlayfieldRoundSessionTests.
    /// </summary>
    public static List<int> DacDifferences(byte[] pixels, byte[] palette, ReadOnlySpan<byte> dac, VgaPalette defined)
    {
        var result = new List<int>();
        foreach (var c in FieldIndices().Select(i => (int)pixels[i]).Distinct().Order())
        {
            if (!defined.IsDefined(c))
            {
                Assert.InRange(c, 0, 15);
                continue;
            }

            if (!palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.Slice(3 * c, 3))))
                result.Add(c);
        }

        return result;
    }
}
