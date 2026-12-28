using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>
/// A whole round (spur runde): the loop of Core (<see cref="RoundPlay"/>, O4:44A7) with the turns of the players over the
/// frames (<see cref="PlayfieldTurnDriver"/>, spur zug); everything between two turns – shot, crumble, falling, deaths
/// with their pictures, lightning – runs in Core at once and is played back as the frames Core reports
/// (<see cref="RoundSettings.Frame"/>), like <see cref="PlayfieldShotScreen"/>. At the round end the winning team goes to
/// <c>roundOver</c>.
/// </summary>
/// <remarks>
/// Computer players play their turn with their intelligence (<see cref="TurnPlayer.Computer"/>, Core/Computer).
/// The sound comes from Core through <see cref="RoundSettings.Output"/> (docs/analyse/ton.md).
/// [APPROX] The flight has no delay in the original (speed of the machine), here 15 ms per frame
/// (<see cref="ShotTiming"/>). Where Core gives out delays, the picture stands as long as they take
/// (<see cref="ShotTiming.Hold(ShotFrame?, int?)"/>, #420, #422).
/// </remarks>
public sealed class PlayfieldRoundScreen : IScreen, IPadTurnScreen
{
    private readonly PlayfieldScreen _playfield;
    private readonly PlayfieldTurnView _view;
    private readonly IReadOnlyList<TurnPlayer> _players;
    private readonly IReadOnlyList<PlayerControl> _controls;
    private readonly PlayfieldTurnDriver _driver;
    private readonly RoundPlay _round;
    private readonly IEnumerator<RoundPoint> _steps;
    private readonly ShotTiming _timing;
    private readonly Func<int, IScreen?> _roundOver;
    private readonly List<(byte[] Pixels, byte[] Dac, ShotFrame? Kind, TimeSpan Hold)> _frames = [];
    private readonly PlayfieldComputerSicht _sightLines;
    private bool _turnDone;
    private int? _delays;                        // Crt.Delay since the last frame, ms; null: none
    private int _frame;
    private TimeSpan _shown;
    private TimeSpan _played;                    // holds of the frames of this playback already shown
    private bool _over;
    private bool _ctrlM;

    /// <param name="players">Records 1..N on the tanks of the playfield (<see cref="RoundGame.Players"/>).</param>
    /// <param name="start">Start player and pass (<see cref="RoundGame.Start"/>).</param>
    /// <param name="roundOver">Called with the winning team (DS:47E0) after the round end.</param>
    public PlayfieldRoundScreen(PlayfieldScreen playfield, PlayfieldTurnView view, IReadOnlyList<TurnPlayer> players,
        IReadOnlyList<PlayerControl> controls, StartPlayer start, Func<bool[]> heldKeys, RoundSettings settings,
        TurboPascalRandom random, ShotTiming timing, TurnSettings turn, Func<int, IScreen?> roundOver)
    {
        ArgumentNullException.ThrowIfNull(playfield);
        ArgumentNullException.ThrowIfNull(view);
        ArgumentNullException.ThrowIfNull(players);
        ArgumentNullException.ThrowIfNull(controls);
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(timing);
        ArgumentNullException.ThrowIfNull(turn);
        ArgumentNullException.ThrowIfNull(roundOver);
        _playfield = playfield;
        _view = view;
        _players = players;
        _controls = controls;
        _timing = timing;
        _roundOver = roundOver;
        var input = new TurnInput { MousePresent = true };
        var session = new TurnSession(playfield.Field, players, input, turn, view, random);
        _driver = new PlayfieldTurnDriver(session, input, heldKeys) { Output = settings.Output };
        _sightLines = new PlayfieldComputerSicht(players);
        _round = new RoundPlay(playfield.Field, players, session,
            settings with { Frame = kind => Capture(kind), Output = new DelayTap(settings.Output, Delay) }, random, start);
        _steps = _round.Steps().GetEnumerator();
        Advance();
    }

    /// <summary>The round loop (state of the round, shot log).</summary>
    public RoundPlay Round => _round;

    /// <summary>The playfield screen of the round.</summary>
    public PlayfieldScreen Playfield => _playfield;

    /// <summary>"Effect" DS:E8B3 for the rest of the round (Ctrl+S, <see cref="RoundPlay.Sound"/>).</summary>
    public bool SoundEffects
    {
        get => _round.Sound;
        set => _round.Sound = value;
    }

    /// <summary>Whether frames between two turns are being shown.</summary>
    public bool PlayingBack => _frame < _frames.Count;

    /// <summary>
    /// Time of the picture shown now since the first one of the playback, null outside a playback: the clock the sound of
    /// the shot follows (#411). It stands while the screen gets no updates.
    /// </summary>
    public TimeSpan? PlaybackPosition => PlayingBack ? _played + _shown : null;

    /// <summary>
    /// Called when the turn of a player is over, with the control of that player, and again in each update until it returns
    /// zero: how long the shot and its pictures wait for the last tone of the turn. Not set: they never wait. In the original
    /// sound and program run one after another (Crt.Delay holds the program until the tone is over).
    /// </summary>
    public Func<PlayerControl, TimeSpan>? TurnEnded { get; init; }

    /// <summary>The buttons of the gamepad players in their turns (only in the remake).</summary>
    public PadBindings PadBindings
    {
        get => _driver.PadBindings;
        init => _driver.PadBindings = value;
    }

    /// <inheritdoc/>
    public PadButtons DialogButtons => _driver.DialogButtons;

    public IScreen? Update(TimeSpan elapsed, ScreenInput input)
    {
        // [ORIGINAL] The rotation is an interrupt: it goes on during turns and between them (docs/analyse/feld.md §10).
        _playfield.RunPaletteRotation(elapsed);
        _sightLines.Restore(_playfield.Screen);    // the screen is Core's buffer (decision R4-B3)
        if (MassKillQuery(input.Pad?.Pressed ?? PadButtons.None))
            return this;
        if (PlayingBack)
        {
            _shown += elapsed;
            while (_frame < _frames.Count && _shown >= _frames[_frame].Hold)
            {
                _shown -= _frames[_frame].Hold;
                _played += _frames[_frame].Hold;
                _frame++;
            }

            if (PlayingBack)
                return this;
            _frames.Clear();
            _frame = 0;
            _played = TimeSpan.Zero;
            _view.Refresh();
            return _over ? _roundOver(_round.WinnerTeam) : this;
        }

        if (_over)
            return _roundOver(_round.WinnerTeam);

        var done = _turnDone || _driver.Update(elapsed, input, _driver.Held());
        _turnDone = false;
        _view.Refresh();
        if (_sightLines.Overlay(_playfield.Screen) && done)
        {
            _turnDone = true;                    // a plan's sight lines get their frame before the shot (computer-sicht)
            return this;
        }

        if (!done)
            return this;
        if (TurnEnded?.Invoke(_controls[_round.ToMove - 1]) > TimeSpan.Zero)
        {
            _turnDone = true;
            return this;
        }

        var choice = _driver.MirvChoice;
        _round.NextTurn = choice is { } c
            ? new TurnOutcome((MirvPattern)c.Pattern, (MirvDetonation)c.Detonation)
            : new TurnOutcome();
        Advance();
        return this;
    }

    public void Draw(Surface surface)
    {
        ArgumentNullException.ThrowIfNull(surface);
        if (!PlayingBack)
        {
            _playfield.Draw(surface);
            return;
        }

        var (pixels, recorded, _, _) = _frames[_frame];
        if (surface.Width != Surface.OriginalWidth || surface.Pixels.Length != pixels.Length)
            throw new ArgumentException("The playfield draws into a 320 x 200 surface only.", nameof(surface));
        pixels.CopyTo(surface.Pixels, 0);
        var dac = (byte[])recorded.Clone();
        _playfield.OverlayRotation(dac);
        MenuGraphics.ApplyDac(dac, surface);
    }

    /// <summary>
    /// Ctrl+M: the Mass Kill query (<see cref="PlayfieldMassKillQuery"/>); while it is open the round waits, Y kills
    /// everybody (<see cref="RoundPlay.MassKill"/>), N closes it. True while the query takes the update.
    /// </summary>
    /// <remarks>
    /// [ORIGINAL] The keyboard handler calls UC02:0349 for every key (installed at BOMB.EXE 0x019D7); UC02:03F9 clears the
    /// M of the key table and opens the query whenever Ctrl is held. [APPROX] Here the query opens on the update in which
    /// Ctrl+M becomes held and only during a turn: between two turns Core has already played the loop to the next turn
    /// start, the frames only show it. In menus and the shop (where the original opens it too) it is not offered.
    /// </remarks>
    /// <param name="pad">Buttons of the gamepad that went down: A is Y, B is N (only in the remake).</param>
    private bool MassKillQuery(PadButtons pad)
    {
        var held = _driver.Held();
        if (_view.MassKillOpen)
        {
            // [ORIGINAL] U431:0BB0–0BCE: Y (DS:453F) → U431:0A04 and close; N (DS:455B) → close.
            if (held[Scancode.Y] || (pad & PadButtons.A) != 0)
            {
                _round.MassKill();
                _view.CloseMassKill();
            }
            else if (held[Scancode.N] || (pad & PadButtons.B) != 0)
            {
                _view.CloseMassKill();
            }

            return true;
        }

        var ctrlM = (held[Scancode.Ctrl] || held[Scancode.RightCtrl]) && held[Scancode.M];
        var pressed = ctrlM && !_ctrlM;
        _ctrlM = ctrlM;
        if (!pressed || PlayingBack || _over)
            return false;
        _view.Refresh();
        _view.ShowMassKill();
        return true;
    }

    /// <summary>Runs the loop of Core to the next turn start or the round end.</summary>
    private void Advance()
    {
        while (_steps.MoveNext())
        {
            var point = _steps.Current;
            switch (point.Kind)
            {
                case RoundPointKind.TurnStart:
                    Capture(ShotFrame.Flight);
                    _driver.Start(_round.ToMove, _controls[_round.ToMove - 1], _players[_round.ToMove - 1]);
                    return;
                case RoundPointKind.DeathStart:
                    _view.DeathStarted(_players[point.Player - 1]);
                    Capture(ShotFrame.Palette);
                    break;
                case RoundPointKind.End or RoundPointKind.Exhausted:
                    Capture(ShotFrame.Flight);
                    _over = true;
                    return;
            }
        }

        _over = true;
    }

    /// <remarks>The picture before it stands longer by the time the original computes first (<see cref="ShotTiming.Before"/>).</remarks>
    /// <param name="frame">The picture Core reports; null: the screen as it is before the first one of a shot.</param>
    private void Capture(ShotFrame? frame)
    {
        _playfield.RefreshField();
        _delays = null;
        if (frame is { } next && ShotTiming.Before(next) is var before && before > TimeSpan.Zero)
        {
            if (_frames.Count == 0)
                Capture(null);
            _frames[^1] = _frames[^1] with { Hold = _frames[^1].Hold + before };
        }

        _frames.Add(([.. _playfield.Screen.Pixels], [.. _playfield.Dac], frame, _timing.Hold(frame, null)));
    }

    /// <summary>
    /// Crt.Delay holds the program: the picture on screen stands that long (#420, #422). Before the first picture of a
    /// shot (firing tone) that is the screen as the turn left it.
    /// </summary>
    private void Delay(int ms)
    {
        if (_frames.Count == 0)
            Capture(null);
        _delays = (_delays ?? 0) + ms;
        _frames[^1] = _frames[^1] with { Hold = _timing.Hold(_frames[^1].Kind, _delays) };
    }

    /// <summary>Passes the sound commands of the round on and tells the screen the delays among them.</summary>
    private sealed class DelayTap(ISoundOutput? inner, Action<int> delay) : IFrameSoundOutput
    {
        private readonly IFrameSoundOutput? _frames = inner as IFrameSoundOutput;

        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Delay)
                delay(command.Value);
            inner?.Play(command);
        }

        public void BeginPlayback() => _frames?.BeginPlayback();

        public void Frame(ShotFrame kind) => _frames?.Frame(kind);

        public void EndPlayback() => _frames?.EndPlayback();
    }
}
