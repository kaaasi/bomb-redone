using System.Collections.Concurrent;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>Short presses that overlap (#493, decision R9-D10 = A): each counts once, in the order they went down.</summary>
public sealed partial class PlayfieldTurnTempoTests
{
    public enum ChainInput
    {
        Keyboard,

        /// <summary>The previous weapon on a key of its own, which holds Shift and Tab.</summary>
        ChangedKeys,
        Gamepad,
    }

    private enum Tapped
    {
        Direction,
        H,
        V,
        Next,
        Previous,
        PowerUp,
        PowerDown,
    }

    /// <summary>A press from frame <paramref name="Start"/> for <paramref name="Length"/> frames.</summary>
    private sealed record Press(Tapped What, int Start, int Length, MouseButtons Button = MouseButtons.None)
    {
        public int End => Start + Length;

        public bool Down(int frame) => frame >= Start && frame < End;
    }

    private sealed record Outcome(int Power, int Guidance, int Direction, int Weapon);

    private const double At144Hz = 1000.0 / 144;
    private const double At240Hz = 1000.0 / 240;

    private static readonly int[] Speeds = [3, 8, 20, 50, 101, 200];
    private static readonly double[] Frames = [At60Hz, At144Hz, At240Hz];

    private static readonly ConcurrentDictionary<int, int> Weapons = new();

    private static int[] Codes(Tapped what) => what switch
    {
        Tapped.Direction => [Scancode.I],
        Tapped.H => [Scancode.H],
        Tapped.V => [Scancode.V],
        Tapped.Next => [Scancode.Tab],
        Tapped.Previous => [Scancode.LeftShift, Scancode.Tab],
        Tapped.PowerUp => [Scancode.PageUp],
        _ => [Scancode.PageDown],
    };

    private static PadButtons Button(Tapped what) => PadBindings.Original[what switch
    {
        Tapped.Direction => PadAction.Direction,
        Tapped.H => PadAction.GuidanceH,
        Tapped.V => PadAction.GuidanceV,
        Tapped.Next => PadAction.NextWeapon,
        Tapped.Previous => PadAction.PreviousWeapon,
        Tapped.PowerUp => PadAction.FastPowerUp,
        _ => PadAction.FastPowerDown,
    }];

    /// <summary>The weapon <paramref name="steps"/> after the first one, back for less than 0, from single presses.</summary>
    private static int WeaponAt(int steps) => Weapons.GetOrAdd(steps, static n =>
    {
        var rig = new Rig(new TurnSettings(false));
        for (var i = 0; i < Math.Abs(n); i++)
        {
            rig.Tap(n < 0 ? [Scancode.LeftShift, Scancode.Tab] : [Scancode.Tab]);
            rig.Frames(20);
        }

        return rig.Tank.Weapon;
    });

    private static Outcome Expected(IReadOnlyCollection<Press> presses)
    {
        int Count(Tapped what) => presses.Count(p => p.What == what);
        return new Outcome(500 + 100 * (Count(Tapped.PowerUp) - Count(Tapped.PowerDown)),
            Count(Tapped.H) % 2 + 2 * (Count(Tapped.V) % 2), Direction(Count(Tapped.Direction)),
            WeaponAt(Count(Tapped.Next) - Count(Tapped.Previous)));
    }

    private static Outcome Result(Rig rig) => new(rig.Tank.Power, rig.Tank.Guidance, rig.Tank.Direction, rig.Tank.Weapon);

    /// <summary>
    /// 2 to 6 presses. With <paramref name="overlap"/> most begin 1 to 3 frames before the one before them ends, also within
    /// it or in the same frame. A key goes down again only after a frame in which it was up.
    /// </summary>
    private static List<Press> Chain(Random random, ChainInput input, bool overlap, bool power)
    {
        Tapped[] all = [Tapped.Direction, Tapped.H, Tapped.V, Tapped.Next, Tapped.Previous, Tapped.PowerUp, Tapped.PowerDown];
        var actions = all.Where(a => (power || a < Tapped.PowerUp) && (a != Tapped.Previous || input != ChainInput.Keyboard)).ToArray();
        List<Press> chain = [];
        var sum = 0;
        for (var n = random.Next(2, 7); n > 0; n--)
        {
            var what = actions[random.Next(actions.Length)];
            var step = what == Tapped.PowerUp ? 1 : what == Tapped.PowerDown ? -1 : 0;
            if (Math.Abs(sum + step) > 4)
                continue;
            sum += step;
            var start = 1;
            if (chain is [.., var last])
            {
                start = overlap && random.Next(4) > 0
                    ? Math.Max(last.Start, last.End - random.Next(1, 4))
                    : chain.Max(p => p.End) + random.Next(0, 4);
            }

            // Two keys that hold the same scancode are one key in the table; the gamepad tells its buttons apart.
            foreach (var p in chain)
            {
                if (input == ChainInput.Gamepad ? p.What == what : Codes(p.What).Intersect(Codes(what)).Any())
                    start = Math.Max(start, p.End + 1);
            }

            // PageUp and PageDown repeat while they are held.
            chain.Add(new Press(what, start, step == 0 ? random.Next(1, 10) : 1));
        }

        return chain;
    }

    /// <summary>Plays the presses of the keyboard or gamepad; the changes it sees are added to <paramref name="order"/>.</summary>
    private static Outcome Play(IReadOnlyCollection<Press> chain, ChainInput input, TurnSettings turn, double frameMs, int idle = 20,
        List<Tapped>? order = null)
    {
        var pad = input == ChainInput.Gamepad;
        var rig = new Rig(turn, pad ? PlayerControl.Gamepad : PlayerControl.Keyboard, frameMs);
        rig.Tank.Aim(45, 500);
        rig.Tank.Herbs = rig.Tank.Vicks = 1;
        ScreenInput Pad(PadButtons buttons, PadButtons before) =>
            pad ? new ScreenInput { Pad = new PadInput(buttons) { Pressed = buttons & ~before } } : default;
        rig.Frames(idle, Pad(default, default));
        // Each press takes at most two delays, with the tones of the longest command.
        var frames = chain.Max(p => p.End) + 10 + (int)((chain.Count + 2) * 2 * (turn.Delay + 40) / frameMs);
        var buttons = PadButtons.None;
        for (var frame = 0; frame < frames; frame++)
        {
            var (before, seen) = (buttons, Result(rig));
            buttons = PadButtons.None;
            Array.Clear(rig.Held);
            foreach (var p in chain.Where(p => p.Down(frame)))
            {
                buttons |= Button(p.What);
                foreach (var code in Codes(p.What))
                    rig.Held[code] = !pad;
            }

            rig.Frame(Pad(buttons, before));
            var now = Result(rig);
            if (now.Direction != seen.Direction)
                order?.Add(Tapped.Direction);
            if (((now.Guidance ^ seen.Guidance) & 1) != 0)
                order?.Add(Tapped.H);
            if (((now.Guidance ^ seen.Guidance) & 2) != 0)
                order?.Add(Tapped.V);
            if (now.Weapon != seen.Weapon)
                order?.Add(Tapped.Next);
            // 99 at the poll, 1 after the delay.
            if (Math.Abs(now.Power - seen.Power) > 1)
                order?.Add(now.Power > seen.Power ? Tapped.PowerUp : Tapped.PowerDown);
        }

        return Result(rig);
    }

    /// <summary>One random chain; null: each press counted once and in its order, otherwise what went wrong.</summary>
    private static string? Check(int seed, ChainInput input, bool overlap)
    {
        var random = new Random(seed);
        var turn = new TurnSettings(random.Next(2) == 0, Speeds[random.Next(Speeds.Length)]);
        var frameMs = Frames[random.Next(Frames.Length)];
        // Longer than a frame: a poll at most per frame.
        var slow = turn.Delay + (turn.Sound ? 10 : 0) > frameMs;
        var chain = Chain(random, input, overlap, slow);
        List<Tapped> order = [];
        var (expected, result) = (Expected(chain), Play(chain, input, turn, frameMs, random.Next(20, 60), order));
        var text = $"seed {seed}, {turn}, {frameMs:0.0} ms: {string.Join(", ", chain.Select(p => $"{p.What} {p.Start}–{p.End - 1}"))}: ";
        if (expected != result)
            return $"{text}{expected}, but {result}";
        // Presses of the same frame have no order; the weapon does not tell its direction.
        var wanted = chain.OrderBy(p => p.Start).Select(p => p.What == Tapped.Previous ? Tapped.Next : p.What).ToList();
        return turn.Delay <= frameMs || chain.Select(p => p.Start).Distinct().Count() < chain.Count || wanted.SequenceEqual(order)
            ? null
            : $"{text}order {string.Join(", ", order)}";
    }

    /// <summary>The example of #493: I twice, then Tab while I is still down.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_key_pressed_before_the_last_one_is_let_go_is_not_lost(bool sound)
    {
        var rig = new Rig(new TurnSettings(sound, 20), frameMs: At240Hz);
        var (weapon, direction) = (WeaponAt(1), rig.Tank.Direction);
        rig.Frames(50);
        rig.Tap(Scancode.I);
        rig.Frames(2);
        rig.Hold(Scancode.I);
        rig.Hold(Scancode.I, Scancode.Tab);
        for (var i = 0; i < 7; i++)
            rig.Hold(Scancode.Tab);
        rig.Hold();
        rig.Frames(200);
        Assert.Equal((direction, weapon), (rig.Tank.Direction, rig.Tank.Weapon));
    }

    /// <summary>#491: H, then PageUp as well, both let go within a delay.</summary>
    [Fact]
    public void H_and_PageUp_overlapping_in_a_long_delay_count_once_each()
    {
        for (var idle = 0; idle < 8; idle++)
        {
            List<Press> chain = [new(Tapped.PowerDown, 0, 1), new(Tapped.H, 2, 2), new(Tapped.PowerUp, 3, 1)];
            Assert.Equal(Expected(chain), Play(chain, ChainInput.Keyboard, new TurnSettings(true, 101), At60Hz, 20 + idle));
        }
    }

    /// <summary>Review #492: right before #466 by chance only.</summary>
    [Fact]
    public void I_twice_and_an_overlapping_Tab_count_once_each()
    {
        for (var idle = 20; idle < 40; idle++)
        {
            List<Press> chain = [new(Tapped.Direction, 1, 2), new(Tapped.Direction, 4, 2), new(Tapped.Next, 5, 8)];
            Assert.Equal(Expected(chain), Play(chain, ChainInput.Keyboard, new TurnSettings(true, 20), At240Hz, idle));
            chain = [new(Tapped.Direction, 1, 2), new(Tapped.Direction, 4, 2), new(Tapped.Next, 4, 9)];
            Assert.Equal(Expected(chain), Play(chain, ChainInput.Keyboard, new TurnSettings(true, 20), At240Hz, idle));
        }
    }

    /// <summary>
    /// The buttons for the next and the previous weapon hold Tab both: the second one counts also while the first is down or
    /// goes down as the first comes up.
    /// </summary>
    [Theory]
    [InlineData(1, 3, 3, 3)]
    [InlineData(1, 3, 4, 3)]
    [InlineData(1, 9, 3, 2)]
    [InlineData(1, 2, 1, 4)]
    public void Both_weapon_buttons_of_the_gamepad_count(int start, int length, int secondStart, int secondLength)
    {
        foreach (var turretSpeed in Speeds)
        {
            foreach (var (first, second) in ((Tapped, Tapped)[])[(Tapped.Next, Tapped.Previous), (Tapped.Previous, Tapped.Next)])
            {
                List<Press> chain = [new(first, start, length), new(second, secondStart, secondLength), new(first, 20, 2)];
                Assert.Equal(Expected(chain), Play(chain, ChainInput.Gamepad, new TurnSettings(true, turretSpeed), At60Hz));
            }
        }
    }

    /// <summary>
    /// A key that is still down at the poll acts as in the original: the routine keeps the last command, so the arrow for more
    /// power hides a Tab or an arrow for the angle pressed with it.
    /// </summary>
    [Theory]
    [InlineData(8, Scancode.Tab)]
    [InlineData(101, Scancode.Tab)]
    [InlineData(8, Scancode.Left)]
    [InlineData(101, Scancode.Left)]
    public void A_held_arrow_hides_a_tap_as_in_the_original(int turretSpeed, int tap)
    {
        var rig = new Rig(new TurnSettings(true, turretSpeed));
        rig.Tank.Aim(20, 300);
        var weapon = rig.Tank.Weapon;
        for (var i = 0; i < 60; i++)
            rig.Hold(i is 30 or 31 ? [Scancode.Up, tap] : [Scancode.Up]);
        Assert.Equal((weapon, 20), (rig.Tank.Weapon, rig.Tank.Angle));
        Assert.True(rig.Tank.Power > 305);
    }

    private static ScreenInput Click(MouseButtons buttons) => new(Mouse: buttons) { MouseX = 2 * 299, MouseY = 4 };

    /// <summary>
    /// Both mouse buttons together fire. The second one pressed within a delay is seen after the first, whose command counts
    /// once, also if both are still down then; pressed while the turn waits for the first one it does nothing, as in the original.
    /// </summary>
    [Theory]
    [InlineData(200, 1, true)]
    [InlineData(200, 40, true)]
    [InlineData(3, 5, false)]
    public void The_second_mouse_button_within_a_delay_fires(int turretSpeed, int frames, bool fires)
    {
        var rig = new Rig(new TurnSettings(false, turretSpeed), PlayerControl.Mouse);
        rig.Tank.Aim(45, 300);
        rig.Frames(5);
        // A step of the angle, whose delay runs during the clicks.
        rig.Frame(new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 120, MouseY = 4 });
        rig.Frame(Click(MouseButtons.None));
        rig.Frames(2, Click(MouseButtons.Left));
        var fired = false;
        for (var i = 0; i < frames + 60 && !fired; i++)
        {
            var input = Click(i < frames ? MouseButtons.Left | MouseButtons.Right : MouseButtons.None);
            fired = rig.Screen.Update(TimeSpan.FromMilliseconds(At60Hz), input) != rig.Screen;
        }

        Assert.Equal((fires, Direction(1)), (fired, rig.Tank.Direction));
    }

    /// <summary>Keys mean nothing to a mouse player and clicks nothing to the keyboard: they repeat no command either.</summary>
    [Fact]
    public void Keys_and_clicks_do_not_repeat_each_other()
    {
        var mouse = new Rig(new TurnSettings(true, 101), PlayerControl.Mouse);
        var keyboard = new Rig(new TurnSettings(true, 101));
        foreach (var rig in (Rig[])[mouse, keyboard])
        {
            rig.Frames(10);
            rig.Frame(Click(MouseButtons.Left) with { MouseX = 120 });
            rig.Hold(Scancode.PageUp);
            rig.Hold();
            rig.Frame();
        }

        mouse.Frame(Click(MouseButtons.Left));
        mouse.Held[Scancode.H] = true;
        mouse.Frame(Click(MouseButtons.Left));
        keyboard.Held[Scancode.I] = true;
        keyboard.Frame();
        keyboard.Frame(Click(MouseButtons.Left));
        foreach (var rig in (Rig[])[mouse, keyboard])
        {
            Array.Clear(rig.Held);
            rig.Frames(60, Click(MouseButtons.None));
            Assert.Equal(Direction(1), rig.Tank.Direction);
        }
    }

    /// <summary>A small part of the random chains of #493 (TS 3 to 200, 60, 144 and 240 Hz, with and without sound).</summary>
    [Theory]
    [InlineData(ChainInput.Keyboard)]
    [InlineData(ChainInput.ChangedKeys)]
    [InlineData(ChainInput.Gamepad)]
    public void Overlapping_presses_count_once_each(ChainInput input)
    {
        var wrong = Enumerable.Range(0, 300).Select(seed => Check(seed, input, true)).OfType<string>().ToList();
        Assert.True(wrong.Count == 0, $"{wrong.Count} wrong, first: {wrong.FirstOrDefault()}");
    }
}
