using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Presses that go down in the same frame, keys of a mouse player, and presses still open when the MIRV dialog or the target
/// selection of the guidance opens (#496, decisions R9-D11 = A and R9-D13 = A).
/// </summary>
public sealed partial class PlayfieldTurnTempoTests
{
    /// <summary>The keys of the commands in the order of the routine O7:0EF7; the shot ends the turn, so it is the last.</summary>
    private static readonly TurnKey[] Commands =
    [
        TurnKey.Direction, TurnKey.GuidanceH, TurnKey.GuidanceV, TurnKey.NextWeapon, TurnKey.TurretLeft, TurnKey.TurretRight,
        TurnKey.PowerDown, TurnKey.PowerUp, TurnKey.FastPowerUp, TurnKey.FastPowerDown, TurnKey.Fire,
    ];

    /// <summary>One frame of a turn with these actions down on the keyboard or the gamepad; true when the turn is over.</summary>
    private static bool Step(Rig rig, bool pad, double frameMs, TurnKey[] down, TurnKey[] before)
    {
        Array.Clear(rig.Held);
        foreach (var code in pad ? [] : down.SelectMany(TurnKeys.Scancodes))
            rig.Held[code] = true;
        PadButtons Buttons(TurnKey[] keys) => keys.Aggregate(PadButtons.None, (all, k) => all | PadBindings.Original[(PadAction)k]);
        var input = pad ? new ScreenInput { Pad = new PadInput(Buttons(down)) { Pressed = Buttons(down) & ~Buttons(before) } } : default;
        return rig.Screen.Update(TimeSpan.FromMilliseconds(frameMs), input) != rig.Screen;
    }

    private static Rig SameFrameRig(TurnSettings turn, bool pad, double frameMs)
    {
        var rig = new Rig(turn, pad ? PlayerControl.Gamepad : PlayerControl.Keyboard, frameMs);
        rig.Tank.Aim(45, 500);
        rig.Tank.Herbs = rig.Tank.Vicks = 1;
        return rig;
    }

    /// <summary>
    /// PageDown, then <paramref name="groups"/>, each down for one frame: the first one within the delay, the others long after.
    /// </summary>
    private static (Outcome Result, int Angle, bool Fired) PlayGroups(TurnSettings turn, bool pad, double frameMs, params TurnKey[][] groups)
    {
        var rig = SameFrameRig(turn, pad, frameMs);
        var fired = false;
        void Play(TurnKey[] down, int idle)
        {
            for (var i = 0; i <= idle && !fired; i++)
                fired = Step(rig, pad, frameMs, i == 0 ? down : [], i == 1 ? down : []);
        }

        var gap = (int)(4 * (turn.Delay + 40) / frameMs) + 2;
        Play([], 10);
        Play([TurnKey.FastPowerDown], 2);
        foreach (var group in groups)
            Play(group, gap);
        // With guidance the target selection follows the shot; typed Enter ends it and means nothing in the turn itself.
        fired = fired || rig.Screen.Update(TimeSpan.FromMilliseconds(frameMs), pad
            ? new ScreenInput { Pad = new PadInput(PadButtons.None) { Pressed = PadButtons.A } }
            : new ScreenInput(true) { Keys = [BiosKey.Enter] }) != rig.Screen;
        return (Result(rig), rig.Tank.Angle, fired);
    }

    /// <summary>
    /// Two keys that go down in the same frame and are up again at the next poll do the same as one after the other. Before #496
    /// two arrows, or an arrow and the shot, had one poll, of which the routine keeps the last command.
    /// </summary>
    [Theory]
    [InlineData(false, 20)]
    [InlineData(false, 101)]
    [InlineData(true, 20)]
    [InlineData(true, 101)]
    public void Two_presses_in_the_same_frame_count_both(bool pad, int turretSpeed)
    {
        List<string> wrong = [];
        foreach (var frameMs in Frames)
        {
            foreach (var sound in (bool[])[false, true])
            {
                var turn = new TurnSettings(sound, turretSpeed);
                for (var i = 0; i < Commands.Length; i++)
                {
                    for (var j = i + 1; j < Commands.Length; j++)
                    {
                        var expected = PlayGroups(turn, pad, frameMs, [Commands[i]], [Commands[j]]);
                        var result = PlayGroups(turn, pad, frameMs, [Commands[i], Commands[j]]);
                        if (expected != result)
                            wrong.Add($"{Commands[i]} and {Commands[j]}, {turn}, {frameMs:0.0} ms: {expected}, but {result}");
                    }
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong: {string.Join("; ", wrong.Take(5))}");
    }

    /// <summary>An arrow or page key that stays down does not hide the shot pressed in the same frame; it counts before it.</summary>
    [Theory]
    [InlineData(TurnKey.TurretLeft, false)]
    [InlineData(TurnKey.PowerUp, false)]
    [InlineData(TurnKey.FastPowerDown, false)]
    [InlineData(TurnKey.TurretLeft, true)]
    [InlineData(TurnKey.PowerUp, true)]
    [InlineData(TurnKey.FastPowerDown, true)]
    public void The_shot_is_not_lost_to_a_key_of_the_same_frame_that_stays_down(TurnKey key, bool pad)
    {
        foreach (var turretSpeed in Speeds)
        {
            var rig = SameFrameRig(new TurnSettings(true, turretSpeed), pad, At60Hz);
            var fired = false;
            for (var i = 0; i < 60 && !fired; i++)
                fired = Step(rig, pad, At60Hz, i < 10 ? [] : i == 10 ? [key, TurnKey.Fire] : [key], i == 10 ? [] : [key, TurnKey.Fire]);
            Assert.True(fired, $"TS {turretSpeed}");
            Assert.NotEqual((45, 500), (rig.Tank.Angle, rig.Tank.Power));
        }
    }

    // ---------------------------------------------------------------- a mouse player with keys

    /// <summary>
    /// Keys mean nothing to a mouse player but have polls of their own. The button held during such a press is not shown to it
    /// if it was let go since and is down again for a click whose poll is still to come: that click would count twice.
    /// </summary>
    [Fact]
    public void A_click_after_a_key_counts_once_for_a_mouse_player()
    {
        foreach (var turretSpeed in Speeds.Where(ts => ts >= 100))
        {
            var rig = new Rig(new TurnSettings(true, turretSpeed), PlayerControl.Mouse);
            rig.Tank.Aim(45, 300);
            var angle = new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 2 * 60, MouseY = 4 };
            rig.Frames(10, angle with { Mouse = MouseButtons.None });
            rig.Frame(angle);
            rig.Held[Scancode.H] = true;
            rig.Frame(angle);
            Array.Clear(rig.Held);
            rig.Frame(angle with { Mouse = MouseButtons.None });
            // Down until the key has had its poll, up before the one after the click.
            rig.Frames((int)((turretSpeed + 16) / At60Hz) + 1, angle);
            rig.Frames(60, angle with { Mouse = MouseButtons.None });
            Assert.Equal(47, rig.Tank.Angle);
        }
    }

    // ---------------------------------------------------------------- the MIRV dialog

    public enum FireInput
    {
        Space,
        Enter,
        PadEnter,
        Gamepad,

        /// <summary>The shot on another button, which means nothing in the dialog; there A counts.</summary>
        GamepadTrigger,
        Mouse,
    }

    /// <summary>The shot of a player, and what ends a page of the dialog.</summary>
    private sealed class Trigger(Rig rig, FireInput input)
    {
        private PadButtons _button;
        private bool _down;

        /// <summary>Where the mouse is, in the coordinates of its driver.</summary>
        public (int X, int Y) Mouse { get; set; } = (20, 60);

        /// <summary>One frame with it down or up, and with these keys; true when the turn is over.</summary>
        public bool Frame(bool down, params int[] keys)
        {
            Array.Clear(rig.Held);
            foreach (var key in keys)
                rig.Held[key] = true;
            // A button stays the same while it is down, also when the dialog opens.
            var before = _button;
            if (!down)
                _button = PadButtons.None;
            else if (before == PadButtons.None)
                _button = input == FireInput.GamepadTrigger && !rig.DialogOpen && !rig.TargetOpen ? PadButtons.RightTrigger : PadButtons.A;
            ScreenInput frame = default;
            switch (input)
            {
                case FireInput.Mouse:
                    frame = Click(down ? MouseButtons.Left | MouseButtons.Right : MouseButtons.None) with { MouseX = Mouse.X, MouseY = Mouse.Y };
                    break;
                case FireInput.Gamepad or FireInput.GamepadTrigger:
                    frame = new ScreenInput { Pad = new PadInput(_button) { Pressed = _button & ~before } };
                    break;
                default:
                    rig.Held[input == FireInput.Space ? Scancode.Space : input == FireInput.Enter ? Scancode.Enter : Scancode.PadEnter] |= down;
                    // The window types a key once, when it goes down.
                    if (down && !_down)
                        frame = new ScreenInput(true) { Keys = [input == FireInput.Space ? BiosKey.Space : BiosKey.Enter] };
                    break;
            }

            _down = down;
            return rig.Screen.Update(TimeSpan.FromMilliseconds(At60Hz), frame) != rig.Screen;
        }
    }

    private static Rig MirvRig(FireInput input, TurnSettings turn)
    {
        var control = input switch
        {
            FireInput.Mouse => PlayerControl.Mouse,
            FireInput.Gamepad or FireInput.GamepadTrigger => PlayerControl.Gamepad,
            _ => PlayerControl.Keyboard,
        };
        var rig = new Rig(turn, control, pad: input == FireInput.GamepadTrigger
            ? PadBindings.Original.With(PadAction.Fire, PadButtons.RightTrigger)
            : null);
        rig.Tank.Aim(45, 300);
        rig.Tank.Stock[TurnPlayer.Mirv] = 1;
        rig.Tank.Weapon = TurnPlayer.Mirv;
        return rig;
    }

    /// <summary>
    /// The shot, then a second press at any time after it for a short or a long while. Before the dialog shows it is gone, also
    /// while it lasts; after that it ends the first page. The player ends the other pages.
    /// </summary>
    [Theory]
    [InlineData(FireInput.Space)]
    [InlineData(FireInput.Enter)]
    [InlineData(FireInput.PadEnter)]
    [InlineData(FireInput.Gamepad)]
    [InlineData(FireInput.GamepadTrigger)]
    [InlineData(FireInput.Mouse)]
    public void A_press_before_the_MIRV_dialog_does_not_end_a_page(FireInput input)
    {
        List<string> wrong = [];
        foreach (var turretSpeed in Speeds)
        {
            foreach (var length in (int[])[1, 2, 30])
            {
                for (var second = 13; second < 40; second++)
                {
                    var rig = MirvRig(input, new TurnSettings(true, turretSpeed));
                    var trigger = new Trigger(rig, input);
                    var opened = int.MaxValue;
                    for (var i = 0; i < 90; i++)
                    {
                        Assert.False(trigger.Frame(i is 10 or 11 || (i >= second && i < second + length)));
                        if (rig.DialogOpen)
                            opened = Math.Min(opened, i);
                    }

                    var pages = 0;
                    for (var over = false; !over; pages++)
                    {
                        over = trigger.Frame(true);
                        for (var i = 0; i < 5 && !over; i++)
                            over = trigger.Frame(false);
                    }

                    if (pages != (second > opened ? 1 : 2))
                        wrong.Add($"TS {turretSpeed}, press {second} for {length}, dialog {opened}: {pages} pages left");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong: {string.Join("; ", wrong.Take(5))}");
    }

    /// <summary>
    /// The example of review #495: I held, the shot tapped three times; also with a last press on another key that lasts into
    /// the dialog, which the dialog itself does not clear. An open arrow does not change the pattern either.
    /// </summary>
    [Theory]
    [InlineData(null)]
    [InlineData(Scancode.Enter)]
    [InlineData(Scancode.Down)]
    public void Impatient_presses_while_a_key_is_held_leave_the_MIRV_dialog_alone(int? last)
    {
        foreach (var turretSpeed in (int[])[8, 20, 101])
        {
            var rig = MirvRig(FireInput.Space, new TurnSettings(true, turretSpeed));
            var trigger = new Trigger(rig, FireInput.Space);
            for (var i = 0; i < 80; i++)
            {
                List<int> keys = i is >= 1 and <= 20 ? [Scancode.I] : [];
                if (last is { } key && i is >= 17 and < 60)
                    keys.Add(key);
                Assert.False(trigger.Frame(i is 5 or 6 or 10 or 11 or 14 or 15, [.. keys]));
            }

            Assert.Equal((true, 0), (rig.DialogOpen, rig.DialogLine));
            // From now on every key counts, the last one too.
            foreach (var line in (int[])[1, 2])
            {
                trigger.Frame(false, Scancode.Down);
                trigger.Frame(false);
                trigger.Frame(false);
                Assert.Equal(line, rig.DialogLine);
            }

            Assert.False(trigger.Frame(true));
            Assert.False(trigger.Frame(false));
            trigger.Frame(false);
            Assert.Equal(0, rig.DialogLine);
            Assert.True(trigger.Frame(true));
        }
    }

    // ---------------------------------------------------------------- the target selection

    private static Rig TargetRig(FireInput input, TurnSettings turn, bool mirv)
    {
        var rig = MirvRig(input, turn);
        rig.Tank.Herbs = 1;
        rig.Tank.Guidance = 1;
        if (!mirv)
            rig.Tank.Weapon = 1;
        return rig;
    }

    /// <summary>
    /// The same for the target selection, alone and with the MIRV dialog after it: a press before the bar shows is gone, also
    /// while it lasts; after that it chooses the target. The mouse is on a tank from the second press on.
    /// </summary>
    [Theory]
    [InlineData(FireInput.Space, false)]
    [InlineData(FireInput.Space, true)]
    [InlineData(FireInput.Enter, false)]
    [InlineData(FireInput.Enter, true)]
    [InlineData(FireInput.PadEnter, false)]
    [InlineData(FireInput.PadEnter, true)]
    [InlineData(FireInput.Gamepad, false)]
    [InlineData(FireInput.Gamepad, true)]
    [InlineData(FireInput.GamepadTrigger, false)]
    [InlineData(FireInput.GamepadTrigger, true)]
    [InlineData(FireInput.Mouse, false)]
    [InlineData(FireInput.Mouse, true)]
    public void A_press_before_the_target_selection_does_not_choose(FireInput input, bool mirv)
    {
        List<string> wrong = [];
        foreach (var turretSpeed in Speeds)
        {
            foreach (var length in (int[])[1, 2, 30])
            {
                for (var second = 13; second < 40; second++)
                {
                    var rig = TargetRig(input, new TurnSettings(true, turretSpeed), mirv);
                    var trigger = new Trigger(rig, input);
                    var opened = int.MaxValue;
                    var over = false;
                    Assert.False(rig.TargetOpen);
                    for (var i = 0; i < 90 && !over; i++)
                    {
                        if (i == 12)
                            trigger.Mouse = rig.PointOf(rig.SecondTank);
                        over = trigger.Frame(i is 10 or 11 || (i >= second && i < second + length));
                        if (rig.TargetOpen)
                            opened = Math.Min(opened, i);
                    }

                    var presses = 0;
                    for (; !over; presses++)
                    {
                        over = trigger.Frame(true);
                        for (var i = 0; i < 5 && !over; i++)
                            over = trigger.Frame(false);
                    }

                    if (opened == int.MaxValue || presses != (mirv ? 3 : 1) - (second > opened ? 1 : 0) || rig.Tank.GuidanceTarget != 2)
                        wrong.Add($"TS {turretSpeed}, press {second} for {length}, bar {opened}: {presses} presses left");
                }
            }
        }

        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong: {string.Join("; ", wrong.Take(5))}");
    }

    /// <summary>
    /// An arrow before the bar shows does not change the target, one after it does. That is also the second press of a shot the
    /// player has put on an arrow: it holds Space in the table, but the selection reads the key itself.
    /// </summary>
    [Theory]
    [InlineData(false, Scancode.Right)]
    [InlineData(false, Scancode.Space)]
    [InlineData(true, Scancode.Right)]
    public void An_arrow_before_the_target_selection_does_not_change_the_target(bool pad, int code)
    {
        foreach (var turretSpeed in (int[])[20, 101, 200])
        {
            var rig = new Rig(new TurnSettings(true, turretSpeed), pad ? PlayerControl.Gamepad : PlayerControl.Keyboard, tanks: 3);
            rig.Tank.Herbs = rig.Tank.Guidance = 1;
            var before = PadButtons.None;
            void Frame(PadButtons button, int? held, ushort? typed)
            {
                Array.Clear(rig.Held);
                if (!pad && held is { } key)
                    rig.Held[key] = true;
                rig.Frame(pad ? new ScreenInput { Pad = new PadInput(button) { Pressed = button & ~before } }
                    : typed is { } word ? new ScreenInput(true) { Keys = [word] } : default);
                before = button;
            }

            void Arrow()
            {
                Frame(PadButtons.Right, code, BiosKey.Right);
                Frame(PadButtons.None, null, null);
            }

            for (var i = 0; i < 10; i++)
                Frame(PadButtons.None, null, null);
            // Until the shot has had its poll; from then on the turn waits for the delay after it.
            Frame(PadButtons.A, Scancode.Space, code == Scancode.Space ? BiosKey.Right : BiosKey.Space);
            Frame(PadButtons.None, null, null);
            Assert.False(rig.TargetOpen);
            Arrow();
            while (!rig.TargetOpen)
                Frame(PadButtons.None, null, null);
            for (var i = 0; i < 5; i++)
                Frame(PadButtons.None, null, null);
            Assert.Equal(2, rig.Tank.GuidanceTarget);
            Arrow();
            Assert.Equal(3, rig.Tank.GuidanceTarget);
        }
    }

    /// <summary>
    /// A mouse button down since before the bar shows does not choose the tank it is moved over; the other button does, and it
    /// does itself once it has been up.
    /// </summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_mouse_button_held_into_the_target_selection_counts_after_it_was_up(bool other)
    {
        var rig = TargetRig(FireInput.Mouse, new TurnSettings(true, 101), false);
        var (x, y) = rig.PointOf(rig.SecondTank);
        ScreenInput At(MouseButtons buttons, bool tank) => Click(buttons) with { MouseX = tank ? x : 20, MouseY = tank ? y : 60 };
        rig.Frames(10, At(MouseButtons.None, false));
        rig.Frames(2, At(MouseButtons.Left | MouseButtons.Right, false));
        rig.Frame(At(MouseButtons.None, false));
        Assert.False(rig.TargetOpen);
        rig.Frames(30, At(MouseButtons.Left, false));
        Assert.True(rig.TargetOpen);
        rig.Frames(10, At(MouseButtons.Left, true));
        if (!other)
            rig.Frame(At(MouseButtons.None, true));
        Assert.NotSame(rig.Screen, rig.Screen.Update(TimeSpan.FromMilliseconds(At60Hz),
            At(other ? MouseButtons.Left | MouseButtons.Right : MouseButtons.Left, true)));
        Assert.Equal(2, rig.Tank.GuidanceTarget);
    }

    /// <summary>A key down since before the target selection does not move the line of the MIRV dialog after it either.</summary>
    [Fact]
    public void A_key_held_through_the_target_selection_leaves_the_MIRV_dialog_alone()
    {
        var rig = TargetRig(FireInput.Space, new TurnSettings(true, 101), true);
        var trigger = new Trigger(rig, FireInput.Space);
        for (var i = 0; i < 40; i++)
            Assert.False(trigger.Frame(i is 10 or 11, i >= 14 ? [Scancode.Down] : []));
        Assert.True(rig.TargetOpen);
        Assert.False(trigger.Frame(true, Scancode.Down));
        for (var i = 0; i < 10; i++)
            Assert.False(trigger.Frame(false, Scancode.Down));
        Assert.Equal((true, 0), (rig.DialogOpen, rig.DialogLine));
        trigger.Frame(false);
        trigger.Frame(false, Scancode.Down);
        trigger.Frame(false);
        Assert.Equal(1, rig.DialogLine);
    }
}
