using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Presses that go down in the same frame, keys of a mouse player, and presses still open when the MIRV dialog opens (#496,
/// decision R9-D11 = A).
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
                _button = input == FireInput.GamepadTrigger && !rig.DialogOpen ? PadButtons.RightTrigger : PadButtons.A;
            ScreenInput frame = default;
            switch (input)
            {
                case FireInput.Mouse:
                    frame = Click(down ? MouseButtons.Left | MouseButtons.Right : MouseButtons.None) with { MouseX = 20, MouseY = 60 };
                    break;
                case FireInput.Gamepad or FireInput.GamepadTrigger:
                    frame = new ScreenInput { Pad = new PadInput(_button) { Pressed = _button & ~before } };
                    break;
                default:
                    rig.Held[input == FireInput.Space ? Scancode.Space : input == FireInput.Enter ? Scancode.Enter : Scancode.PadEnter] |= down;
                    break;
            }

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
}
