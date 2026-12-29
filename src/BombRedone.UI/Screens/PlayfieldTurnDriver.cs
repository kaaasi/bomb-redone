using BombRedone.Core.Setup;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;

namespace BombRedone.UI.Screens;

/// <summary>
/// Runs the turn coroutine of <see cref="TurnSession"/> over the frames of the window (spur zug): polls take the held keys,
/// typed keys and the mouse of the frame, delays wait for the elapsed time, wait-for-release loops for the player to let
/// go; after the turn the MIRV dialog for weapon 7. Shared by <see cref="PlayfieldTurnScreen"/> and
/// <see cref="PlayfieldRoundScreen"/>.
/// </summary>
internal sealed class PlayfieldTurnDriver
{
    /// <summary>[APPROX] Most time one frame adds to the budget (the original has no frames; Crt.Delay waits on).</summary>
    private const double MaxFrameMs = 100;

    /// <summary>
    /// Keys of which the routine keeps one command per poll, or that add 100 at once, in the order it tests them. Each gets a
    /// poll of its own, also when several go down in the same frame. The shot comes after them: it ends the turn.
    /// </summary>
    private static readonly int[] SingleKeys =
    [
        Scancode.I, Scancode.H, Scancode.V, Scancode.Tab, Scancode.PadLeft, Scancode.Left, Scancode.PadRight, Scancode.Right,
        Scancode.PadDown, Scancode.Down, Scancode.PadUp, Scancode.Up, Scancode.PadPageUp, Scancode.PageUp, Scancode.PadPageDown,
        Scancode.PageDown,
    ];

    /// <summary>Keys that only count together with another one: they are seen as they were when that one went down.</summary>
    private static readonly int[] Modifiers =
        [Scancode.LeftShift, Scancode.RightShift, Scancode.Alt, Scancode.RightAlt, Scancode.PadInsert, Scancode.PadDelete];

    /// <summary>
    /// <paramref name="Keys"/> or <paramref name="Buttons"/> of the mouse went down: the input of that frame and what was down
    /// before it.
    /// </summary>
    private sealed record Press(bool[] Held, ScreenInput Input, IReadOnlyList<int> Keys, MouseButtons Buttons, bool[] HeldBefore,
        MouseButtons ButtonsBefore);

    private readonly TurnSession _session;
    private readonly TurnInput _input;
    private readonly Func<bool[]> _heldKeys;
    private readonly HashSet<int> _blocked = [];
    private readonly List<ushort> _typed = [];
    private readonly Queue<Press> _presses = new();
    private bool[]? _heldBefore;
    private MouseButtons _buttonsBefore;
    private bool _atPoll;
    private TurnWait? _release;
    private IEnumerator<TurnWait>? _turn;
    private bool _mirvDone;
    private int _player;
    private PlayerControl _control;
    private TurnPlayer? _record;
    private double _budgetMs;
    private double _delayMs;

    /// <summary>Buttons down when the MIRV dialog opened, where they mean something else: they count again once they are up.</summary>
    private PadButtons _padHeldBack;

    /// <summary>The MIRV dialog opens in the next frame.</summary>
    private bool _mirvOpens;

    /// <summary>The target selection of this turn has opened.</summary>
    private bool _targetOpened;

    /// <summary>Mouse buttons down when the target selection opened: they count again once they are up.</summary>
    private MouseButtons _mouseHeldBack;

    public PlayfieldTurnDriver(TurnSession session, TurnInput input, Func<bool[]> heldKeys)
    {
        _session = session;
        _input = input;
        _heldKeys = heldKeys;
    }

    /// <summary>Receives the tones of the turn (Crt.Sound / NoSound / Delay of O7:040C, docs/analyse/ton.md), if set.</summary>
    public ISoundOutput? Output { get; init; }

    /// <summary>The buttons of the gamepad players (only in the remake).</summary>
    public PadBindings PadBindings { get; set; } = PadBindings.Original;

    /// <inheritdoc cref="IPadTurnScreen.Dialog"/>
    public PadDialog Dialog =>
        _turn is null ? PadDialog.None
        : _mirvDone ? _turn.Current is { Kind: TurnWaitKind.Poll, Site: TurnPollSite.MirvKey2 } ? PadDialog.MirvDetonation : PadDialog.MirvPattern
        : _turn.Current is { Kind: TurnWaitKind.Poll, Site: TurnPollSite.TargetKey } ? PadDialog.Target
        : PadDialog.None;

    /// <summary>The MIRV choice of the dialog of this turn, if it ran.</summary>
    public (int Pattern, int Detonation)? MirvChoice => _mirvDone ? _session.MirvChoice : null;

    /// <summary>
    /// Starts the turn of <paramref name="player"/> (after Z1). A computer runs the same turn: its intelligence gives one
    /// command per poll without Delay(TS) (O7:15AA). [APPROX] Those commands take the computing time of the original
    /// (<see cref="TurnTiming"/>, #444): 5.4 ms per step of the angle, 5.45 ms in the recording s10_13; the tones come on top.
    /// </summary>
    public void Start(int player, PlayerControl control, TurnPlayer record)
    {
        _player = player;
        _control = control;
        _mirvDone = _mirvOpens = false;
        _targetOpened = false;
        _mouseHeldBack = MouseButtons.None;
        _padHeldBack = PadButtons.None;
        _release = null;
        _heldBefore = null;
        _presses.Clear();
        // The turn of a computer may end within a frame; what was left of it would add up over the turns and be spent at once.
        // A person's idle polls use it up.
        if (control == PlayerControl.Computer)
            _budgetMs = 0;
        _turn = _session.Play(player, control).GetEnumerator();
        _record = record;
    }

    /// <summary>Runs the turn for one frame; true when it is over (the record has its angle, power and weapon).</summary>
    public bool Update(TimeSpan elapsed, ScreenInput input, bool[] held)
    {
        if (_control == PlayerControl.Gamepad && input.Pad is { } pad)
            (held, input) = FromPad(pad);
        _mouseHeldBack &= input.Mouse;
        input = input with { Mouse = input.Mouse & ~_mouseHeldBack };
        // A stalled frame (window moved, debugger) catches up at most MaxFrameMs. The budget itself needs no limit: a frame
        // ends only when it is less than the delay the turn waits for, and what a delay leaves of its last frame counts for
        // the next one (#453; TurretSpeed, BOMB.CFG offset 31, may be longer than several frames). Loops without a delay use
        // up the time themselves: nothing is saved there (#444).
        _budgetMs += Math.Min(elapsed.TotalMilliseconds, MaxFrameMs);
        _typed.AddRange(input.Keys);
        NotePress(held, input);
        if (_mirvOpens)
            DropPresses(input);
        var polled = false;
        var delayed = false;
        if (_atPoll)
        {
            Poll(held, input);
            _atPoll = false;
            polled = true;
        }

        while (_turn is not null)
        {
            if (_release is { } release)
            {
                if (!Released(release, held, input))
                {
                    _budgetMs = 0;
                    break;
                }

                _release = null;
                Sample(WithoutPresses(held), input);
            }

            if (_delayMs > 0)
            {
                if (_budgetMs < _delayMs)
                    break;
                _budgetMs -= _delayMs;
                _delayMs = 0;
                delayed = true;
            }

            var before = Snapshot();
            var more = _turn.MoveNext();
            Block(before);
            if (!more)
            {
                _turn = null;
                break;
            }

            var w = _turn.Current;
            if (w.Kind == TurnWaitKind.Delay)
            {
                Output?.Play(SoundCommand.Delay(w.Value));
                _delayMs = w.Value;
                continue;
            }

            if (w.Kind == TurnWaitKind.Work)
            {
                var time = TurnTiming.Time(w);
                Output?.Pause(time);
                _delayMs = time.TotalMilliseconds;
                continue;
            }

            if (w.Kind == TurnWaitKind.Sound)
            {
                Output?.Play(SoundCommand.Sound(w.Value));
                continue;
            }

            if (w.Kind == TurnWaitKind.NoSound)
            {
                Output?.Play(SoundCommand.NoSound);
                continue;
            }

            if (w.Kind is TurnWaitKind.ReleaseKeys or TurnWaitKind.ReleaseButtons)
            {
                _release = w;
                continue;
            }

            if (w.Kind != TurnWaitKind.Poll)
                continue;

            if (!_targetOpened && w.Site is (TurnPollSite.TargetKey or TurnPollSite.TargetMouse))
                input = OpenTarget(input);

            // A poll without a delay since the previous one in this frame waits for the next frame (busy loops).
            if (polled && !delayed)
            {
                _atPoll = true;
                _budgetMs = 0;
                break;
            }

            Poll(held, input);
            polled = true;
            delayed = false;
        }

        if (_turn is not null)
            return false;

        // [ORIGINAL] O4:13D4: for a computer the dialog skips its loops (O4:15B4, O4:18DE): pattern 0, detonation 0.
        if (_record?.Tank.Weapon == TurnPlayer.Mirv && !_mirvDone)
        {
            _mirvDone = _mirvOpens = true;
            _padHeldBack = input.Pad?.Buttons ?? PadButtons.None;
            _turn = _session.MirvSetup(_player, _control).GetEnumerator();
            return false;
        }

        return true;
    }

    /// <summary>
    /// [APPROX] The turn of a gamepad player reads the gamepad alone (only in the remake, E4): the table has the keys of the
    /// actions, in the MIRV dialog the arrows, Enter, Esc and Space as in the menus. The typed keys are those of the target
    /// selection, always the D-pad and A.
    /// </summary>
    private (bool[] Held, ScreenInput Input) FromPad(PadInput pad)
    {
        _padHeldBack &= pad.Buttons;
        var buttons = pad.Buttons & ~_padHeldBack;
        bool[] held;
        if (_mirvDone)
        {
            held = new bool[Scancode.Count];
            held[Scancode.Up] = (buttons & PadButtons.Up) != 0;
            held[Scancode.Down] = (buttons & PadButtons.Down) != 0;
            held[Scancode.Enter] = (buttons & PadButtons.A) != 0;
            held[Scancode.Esc] = (buttons & PadButtons.B) != 0;
            held[Scancode.Space] = (buttons & PadButtons.X) != 0;
        }
        else
        {
            held = PadBindings.Held(buttons);
        }

        var typed = new List<ushort>();
        if ((pad.Pressed & PadButtons.Left) != 0)
            typed.Add(BiosKey.Left);
        if ((pad.Pressed & PadButtons.Right) != 0)
            typed.Add(BiosKey.Right);
        if ((pad.Pressed & PadButtons.A) != 0)
            typed.Add(BiosKey.Enter);
        return (held, new ScreenInput(typed.Count > 0) { Keys = typed, Pad = pad });
    }

    /// <summary>The held-key table of the window.</summary>
    public bool[] Held() => _heldKeys();

    /// <summary>Keys held before the coroutine ran on (to see which ones it cleared).</summary>
    private bool[] Snapshot()
    {
        var keys = new bool[Scancode.Count];
        for (var i = 0; i < Scancode.Count; i++)
            keys[i] = _input[i];
        return keys;
    }

    /// <summary>
    /// The player has let go of what a wait-for-release loop of Core waits for: now, or before a press no poll has seen yet.
    /// The same key may be down again by now; that is the next press (#466).
    /// </summary>
    private bool Released(TurnWait wait, bool[] held, ScreenInput input) =>
        IsUp(wait, held, input.Mouse) || _presses.Any(p => IsUp(wait, p.HeldBefore, p.ButtonsBefore));

    private static bool IsUp(TurnWait wait, bool[] held, MouseButtons buttons) =>
        wait.Kind == TurnWaitKind.ReleaseButtons ? buttons == MouseButtons.None : !wait.Keys!.Any(k => held[k]);

    /// <summary>
    /// A key the turn cleared without waiting (MIRV dialog, cheat loop) stays up until the player lets go of it: the
    /// keyboard handler sends no new make code while it is held. [APPROX] The typematic repeat of the keyboard (new make
    /// codes while held) is not reproduced.
    /// </summary>
    private void Block(bool[] before)
    {
        for (var i = 0; i < Scancode.Count; i++)
        {
            if (before[i] && !_input[i])
                _blocked.Add(i);
        }
    }

    /// <summary>
    /// [APPROX] Notes a key or button pressed in this frame together with the whole table of that moment. A step with sound
    /// takes longer than a frame of 1/60 s, so a key pressed and let go again within its delays would miss the polls before
    /// and after it; the polls get these presses first, one each, then the table as it is. The original has no frames, but
    /// misses such a key as well (it reads DS:452A only at its polls).
    /// </summary>
    private void NotePress(bool[] held, ScreenInput input)
    {
        // [ORIGINAL] O7:13EB ff.: a loop that waits for the mouse ends once both buttons are up, whatever goes down meanwhile.
        if (_heldBefore is { } before && _release?.Kind != TurnWaitKind.ReleaseButtons)
        {
            var keys = Enumerable.Range(0, Scancode.Count).Where(i => held[i] && !before[i]).ToList();
            var weapons = WeaponButtons(input);
            // The MIRV dialog reads all its keys in one poll.
            int[] single = _mirvDone ? [] : SingleKeys;
            var singles = single.Where(k => keys.Contains(k) && (k != Scancode.Tab || weapons.Count == 0)).ToList();
            var modifiers = keys.Where(Modifiers.Contains).ToList();
            var others = keys.Except(single).ToList();
            var alone = singles.Count + weapons.Count > 0;
            bool[] down = [.. before];
            foreach (var key in singles)
            {
                _presses.Enqueue(new Press([.. held], input, [key, .. modifiers], MouseButtons.None, [.. down], _buttonsBefore));
                down[key] = true;
            }

            foreach (var previous in weapons)
            {
                bool[] table = [.. held];
                table[Scancode.LeftShift] = previous;
                down[Scancode.Tab] = false;      // up as far as the button before is concerned
                _presses.Enqueue(new Press(table, input, [Scancode.Tab, .. modifiers], MouseButtons.None, [.. down], _buttonsBefore));
                down[Scancode.Tab] = true;
            }

            if (alone)
                others = [.. others.Except(modifiers)];
            var buttons = input.Mouse & ~_buttonsBefore;
            if (others.Count > 0 || buttons != MouseButtons.None)
            {
                // An arrow that stays down would hide the shot of the same frame.
                bool[] table = [.. held];
                foreach (var key in singles)
                    table[key] = false;
                _presses.Enqueue(new Press(table, input, others, buttons, down, _buttonsBefore));
            }
        }

        _heldBefore = [.. held];
        _buttonsBefore = input.Mouse;
    }

    /// <summary>
    /// [APPROX] The MIRV dialog opens now (decision R9-D11 = A, #496): the presses no poll has seen yet were meant for the turn
    /// and are gone. What is still down of them counts again once it is up, as in the original a mouse button does (O4:13D4).
    /// </summary>
    private void DropPresses(ScreenInput input)
    {
        _mirvOpens = false;
        DropPresses();
        if (_control == PlayerControl.Mouse)
            _input.MouseButtons |= (int)input.Mouse;     // Core waits for the release before the first page
    }

    /// <summary>
    /// [APPROX] The same for the target selection of the guidance (decision R9-D13 = A), which reads typed keys or the mouse. It
    /// shows from this frame on, so the input of the frame came before it. The original empties its keyboard buffer here too
    /// (O9:0935), but takes a mouse button that is down. Returns the input of the frame without the buttons.
    /// </summary>
    private ScreenInput OpenTarget(ScreenInput input)
    {
        _targetOpened = true;
        DropPresses();
        _typed.Clear();
        if (_control != PlayerControl.Mouse)
            return input;
        _mouseHeldBack = input.Mouse;
        return input with { Mouse = MouseButtons.None };
    }

    private void DropPresses()
    {
        _blocked.UnionWith(_presses.SelectMany(p => p.Keys));
        _presses.Clear();
    }

    /// <summary>
    /// The gamepad buttons for the weapons that went down in this frame, true for the previous one. Both hold Tab in the table,
    /// which does not show the second one while the first is down.
    /// </summary>
    private List<bool> WeaponButtons(ScreenInput input)
    {
        if (_control != PlayerControl.Gamepad || _mirvDone || input.Pad is not { } pad)
            return [];
        List<bool> weapons = [];
        if ((pad.Pressed & PadBindings[PadAction.PreviousWeapon]) != 0)
            weapons.Add(true);
        if ((pad.Pressed & PadBindings[PadAction.NextWeapon]) != 0)
            weapons.Add(false);
        return weapons;
    }

    /// <summary>
    /// The input for a poll: the oldest press no poll has seen yet, otherwise that of the frame. With the press go the keys and
    /// buttons that are down since before it; one let go by now has had its own poll and would count twice (#493).
    /// </summary>
    private void Poll(bool[] held, ScreenInput input)
    {
        if (!_presses.TryDequeue(out var press))
        {
            Sample(held, input);
            return;
        }

        _blocked.ExceptWith(press.Keys);         // they were up in between
        var still = WithoutPresses(held);
        var table = new bool[Scancode.Count];
        for (var i = 0; i < table.Length; i++)
            table[i] = press.Held[i] && press.HeldBefore[i] && still[i];
        foreach (var key in press.Keys)
            table[key] = true;
        foreach (var key in Modifiers)
            table[key] = press.Held[key];

        // Both buttons of the mouse together are a command of their own (fire).
        var buttons = press.Input.Mouse;
        if (press.Buttons == MouseButtons.None)
            buttons &= _presses.Aggregate(input.Mouse, (now, p) => now & ~p.Buttons);
        Sample(table, press.Input with { Mouse = buttons });
    }

    /// <summary>
    /// The held keys as the rest of the routine sees them after a wait for a release: without those whose press the next
    /// polls still get (<see cref="NotePress"/>), which would count twice (#453). A key that went down in the frame of the
    /// release or during the wait is taken as pressed after it (#493); the original sees it only if it is still held then.
    /// </summary>
    private bool[] WithoutPresses(bool[] held)
    {
        if (_presses.Count == 0)
            return held;
        bool[] keys = [.. held];
        foreach (var key in _presses.SelectMany(p => p.Keys))
            keys[key] = false;
        return keys;
    }

    private void Sample(bool[] held, ScreenInput input)
    {
        _blocked.RemoveWhere(k => !held[k]);
        for (var i = 0; i < Scancode.Count; i++)
            _input[i] = held[i] && !_blocked.Contains(i);
        foreach (var word in _typed)
            _input.TypeKey((byte)word, (byte)(word >> 8));
        _typed.Clear();

        _input.MouseButtons = (int)input.Mouse;
        _input.MouseX = input.MouseX / 2;
        _input.MouseY = input.MouseY;
    }
}
