using BombRedone.Core.Computer;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Speed of aiming (#444, R7-D13 = B): the time the original computes and draws per command (probe of zug.py and
/// computer.py, instructions divided by 3000 per millisecond, docs/analyse/zug.md section 9) on top of Delay(TS) and the
/// tones of 10 ms. The probe agrees with the recordings of the original: s7_01 (keyboard, sound), s7_113–s9_49 (computer,
/// sound) and s10_13 (computer, no sound).
/// </summary>
public sealed partial class PlayfieldTurnTempoTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private const double At60Hz = 1000.0 / 60;

    private sealed class Rig
    {
        public readonly bool[] Held = new bool[Scancode.Count];
        public readonly TurnPlayer Player;
        public readonly PlayfieldTank Tank;
        public readonly PlayfieldTank SecondTank;
        public readonly PlayfieldTurnScreen Screen;
        private readonly double _frameMs;
        private readonly PlayfieldTurnView _view;
        private readonly Playfield _field;

        public Rig(TurnSettings turn, PlayerControl control = PlayerControl.Keyboard, double frameMs = At60Hz,
            Intelligence? computer = null, Intelligence? second = null, PadBindings? pad = null, int tanks = 2)
        {
            _frameMs = frameMs;
            var random = new TurboPascalRandom(0x12345678);
            var field = _field = Playfield.Build(new PlayfieldOptions(tanks, 0, 0, 0xFFFF, 2, false), random);
            var wind = Wind.Choose(2, random);
            var playfield = new PlayfieldScreen(Fonts, field, wind, [.. Enumerable.Range(1, tanks).Select(n => "Player " + n)]);
            var view = _view = new PlayfieldTurnView(playfield, Fonts, wind);
            var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
            foreach (var p in players)
                p.SetDefaultStocks();
            players[0].Computer = computer;
            players[1].Computer = second;
            Player = players[0];
            Tank = players[0].Tank;
            SecondTank = players[1].Tank;
            Screen = new PlayfieldTurnScreen(playfield, view, players, [control, second is null ? PlayerControl.Keyboard : PlayerControl.Computer], 1, 1,
                () => (bool[])Held.Clone(), new ShotSettings(10, wind.Value, false, false), 0, false, random,
                new ShotTiming(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero), turn, () => null)
            {
                PadBindings = pad ?? PadBindings.Original,
            };
        }

        /// <summary>The MIRV dialog shows (no other window opens in these tests).</summary>
        public bool DialogOpen => _view.WindowOpen;

        /// <summary>The bar of the target selection shows: its colour 13 fills the top of the screen, which is black in the turn.</summary>
        public bool TargetOpen => _field.Screen[319, 1] == 13;

        /// <summary>A point of <paramref name="tank"/> for the mouse.</summary>
        public (int X, int Y) PointOf(PlayfieldTank tank)
        {
            var at = Enumerable.Range(28 * 320, 172 * 320).First(i => _field.Screen[i % 320, i / 320] == tank.Color);
            return (2 * (at % 320), at / 320);
        }

        /// <summary>The line chosen in the MIRV dialog: its colour is red.</summary>
        public int DialogLine => Enumerable.Range(0, 5).Single(i =>
            _field.Palette.Rgb.Slice(3 * (MirvSetupDialog.ColorBase + i), 3).SequenceEqual((byte[])[63, 22, 22]));

        public void Frame(ScreenInput input = default) =>
            Assert.Same(Screen, Screen.Update(TimeSpan.FromMilliseconds(_frameMs), input));

        /// <summary>Holds <paramref name="keys"/> (and nothing else) for one frame.</summary>
        public void Tap(params int[] keys)
        {
            Hold(keys);
            Hold();
        }

        /// <summary>The same without letting go afterwards.</summary>
        public void Hold(params int[] keys)
        {
            Array.Clear(Held);
            foreach (var key in keys)
                Held[key] = true;
            if (keys.Length > 0)
                Frame();
        }

        public void Frames(int count, ScreenInput input = default)
        {
            for (var i = 0; i < count; i++)
                Frame(input);
        }

        /// <summary>Mean time of a step in ms while <paramref name="value"/> changes at least <paramref name="steps"/> times.</summary>
        public double StepMs(Func<int> value, int steps, ScreenInput input = default)
        {
            Frame(input);
            var (last, done, frames) = (value(), 0, 0);
            while (done < steps)
            {
                Frame(input);
                frames++;
                done += Math.Abs(value() - last);
                last = value();
                Assert.True(frames < 100_000);
            }

            return frames * _frameMs / done;
        }

        /// <summary>The same for the angle, back and forth between 20 and 80 degrees.</summary>
        public double SwingMs(int steps) => StepMs(() =>
        {
            if (Tank.Angle is <= 20 or >= 80)
            {
                Held[Scancode.Left] = Tank.Angle <= 20;
                Held[Scancode.Right] = !Held[Scancode.Left];
            }

            return Tank.Angle;
        }, steps);
    }

    private static void AssertTempo(double original, double remake) =>
        Assert.InRange(remake, original * 0.98, original * 1.02);

    /// <summary>
    /// Probe, a step without Delay: angle 5.23 ms (4.4 with one digit), power 2.58 (1.82 with two digits); a tone takes 10 ms
    /// more. Frames of 1/60 s, 144 Hz and an even 5 ms.
    /// </summary>
    [Theory]
    [InlineData(Scancode.Left, false, 8, At60Hz, 5.23)]
    [InlineData(Scancode.Left, true, 8, At60Hz, 5.23)]
    [InlineData(Scancode.Left, true, 8, 1000.0 / 144, 5.23)]
    [InlineData(Scancode.Left, false, 3, At60Hz, 5.23)]
    [InlineData(Scancode.Left, true, 20, At60Hz, 5.23)]
    [InlineData(Scancode.Left, false, 0, 5, 5.23)]
    [InlineData(Scancode.Up, false, 8, At60Hz, 2.58)]
    [InlineData(Scancode.Up, true, 8, At60Hz, 2.58)]
    [InlineData(Scancode.Up, false, 3, At60Hz, 2.58)]
    [InlineData(Scancode.Up, true, 20, 1000.0 / 144, 2.58)]
    public void A_hundred_steps_take_as_long_as_in_the_original(int key, bool sound, int turretSpeed, double frameMs, double probe)
    {
        var rig = new Rig(new TurnSettings(sound, turretSpeed), frameMs: frameMs);
        rig.Tank.Aim(20, 300);
        rig.Held[Scancode.Up] = key == Scancode.Up;
        var ms = key == Scancode.Up ? rig.StepMs(() => rig.Tank.Power, 300) : rig.SwingMs(400);
        AssertTempo(turretSpeed + (sound ? 10 : 0) + probe, ms);
    }

    /// <summary>The number in the header is drawn digit by digit: probe, power 10 to 99 1.82 ms, 1 to 9 1.06 ms.</summary>
    [Fact]
    public void A_short_number_is_drawn_faster()
    {
        var rig = new Rig(new TurnSettings());
        rig.Tank.Aim(45, 10);
        rig.Held[Scancode.Up] = true;
        AssertTempo(8 + 1.82, rig.StepMs(() => rig.Tank.Power, 88));
    }

    /// <summary>The mouse button is polled more slowly than the keys: probe 5.42 ms per step of the angle.</summary>
    [Fact]
    public void A_held_mouse_button_turns_as_fast_as_in_the_original()
    {
        var rig = new Rig(new TurnSettings(), PlayerControl.Mouse);
        rig.Tank.Aim(10, 300);
        var click = new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 120, MouseY = 4 };
        AssertTempo(8 + 5.42, rig.StepMs(() => rig.Tank.Angle, 78, click));
    }

    /// <summary>
    /// The computer steers without Delay(TS) (O7:15AA). Recordings of the original: 15.36 ms per step of the angle (940 steps)
    /// with sound, 5.45 ms without (s10_13, 55 steps); probe 15.3–15.4 and 5.3–5.4.
    /// </summary>
    [Theory]
    [InlineData(true, 15.36)]
    [InlineData(false, 5.4)]
    public void A_computer_steers_as_fast_as_in_the_original(bool sound, double original)
    {
        var rig = new Rig(new TurnSettings(sound), PlayerControl.Computer,
            computer: Intelligence.Create(ComputerKind.MrStupid, 1, new TurboPascalRandom(0x12345678)));
        rig.Tank.Aim(89, 200);
        var (angle, first, last, frames) = (rig.Tank.Angle, -1, 0, 0);
        var turned = 0;
        for (; frames < 2000; frames++)
        {
            if (rig.Screen.Update(TimeSpan.FromMilliseconds(At60Hz), default) != rig.Screen)
                break;
            if (rig.Tank.Angle == angle)
                continue;
            if (first < 0)
                (first, angle) = (frames, rig.Tank.Angle);
            turned += Math.Abs(rig.Tank.Angle - angle);
            (last, angle) = (frames, rig.Tank.Angle);
        }

        Assert.True(turned > 30, $"{turned} steps");
        // Few steps: one frame more or less.
        Assert.InRange((last - first) * At60Hz, turned * original - At60Hz, turned * original + At60Hz);
    }

    /// <summary>
    /// The loop of the mouse without a button runs without Delay (O7:0EF7) and the wait for a key to be let go has none either:
    /// no time is saved up there that a click or key could use for many steps at once.
    /// </summary>
    [Fact]
    public void A_short_click_after_a_pause_does_not_turn_on()
    {
        var rig = new Rig(new TurnSettings(), PlayerControl.Mouse);
        rig.Tank.Aim(45, 300);
        var at = new ScreenInput { MouseX = 120, MouseY = 4 };
        for (var i = 0; i < 60; i++)
            rig.Frame(at);
        rig.Frame(at with { Mouse = MouseButtons.Left });
        for (var i = 0; i < 10; i++)
            rig.Frame(at);
        // 16.7 ms: a second poll after 13.4 ms still sees the button like in the original. Before #444 it made 13 steps.
        Assert.InRange(rig.Tank.Angle, 46, 47);
    }

    /// <summary>Taps of one frame each, whatever the turn is waiting for, count once each.</summary>
    [Theory]
    [InlineData(false, 8)]
    [InlineData(true, 8)]
    [InlineData(true, 20)]
    public void Short_key_presses_are_not_lost_and_count_once(bool sound, int turretSpeed)
    {
        for (var gap = 1; gap <= 6; gap++)
        {
            var rig = new Rig(new TurnSettings(sound, turretSpeed));
            rig.Tank.Aim(20, 300);
            for (var i = 0; i < 7; i++)
                rig.Frame();
            // Angle first, then power while the step of the angle still takes its time.
            for (var tap = 0; tap < 20; tap++)
            {
                rig.Held[Scancode.Left] = true;
                rig.Frame();
                rig.Held[Scancode.Left] = false;
                for (var i = 1; i < gap; i++)
                    rig.Frame();
                rig.Held[Scancode.Up] = true;
                rig.Frame();
                rig.Held[Scancode.Up] = false;
                for (var i = 0; i < 6; i++)
                    rig.Frame();
            }

            Assert.InRange(rig.Tank.Angle - 20, 20, sound ? 20 : 40);
            Assert.InRange(rig.Tank.Power - 300, 20, sound ? 20 : 40);
        }
    }

    /// <summary>
    /// #453 P3-4: also a delay longer than a stalled frame may add (100 ms) takes its time only, not the rest of the frame it
    /// ends in. TurretSpeed is a word in BOMB.CFG.
    /// </summary>
    [Theory]
    [InlineData(85, At60Hz)]
    [InlineData(101, At60Hz)]
    [InlineData(200, At60Hz)]
    [InlineData(255, 1000.0 / 144)]
    [InlineData(101, 70)]
    public void A_long_delay_loses_no_time(int turretSpeed, double frameMs)
    {
        var rig = new Rig(new TurnSettings(false, turretSpeed), frameMs: frameMs);
        rig.Tank.Aim(20, 300);
        AssertTempo(turretSpeed + 5.23, rig.SwingMs(100));
    }

    /// <summary>A stalled frame still counts as 100 ms at most, also while a long delay runs.</summary>
    [Fact]
    public void A_stalled_frame_does_not_catch_up()
    {
        var rig = new Rig(new TurnSettings(false, 20), frameMs: 10_000);
        rig.Tank.Aim(20, 300);
        rig.Held[Scancode.Left] = true;
        rig.Frame();
        rig.Frame();
        Assert.InRange(rig.Tank.Angle, 21, 20 + 2 * 4);
    }

    /// <summary>
    /// #453 P3-1: a key that goes down in the frame in which the key the turn waits for comes up counts once, and the first
    /// command is not lost.
    /// </summary>
    [Theory]
    [InlineData(Scancode.Tab, 1)]
    [InlineData(Scancode.Tab, 6)]
    [InlineData(Scancode.H, 1)]
    [InlineData(Scancode.H, 6)]
    [InlineData(Scancode.V, 6)]
    [InlineData(Scancode.I, 6)]
    public void A_key_pressed_as_the_last_one_is_let_go_counts_once(int first, int frames)
    {
        foreach (var turretSpeed in (int[])[8, 20, 101])
        {
            var rig = new Rig(new TurnSettings(true, turretSpeed));
            rig.Tank.Aim(45, 300);
            rig.Player.Tank.Herbs = rig.Player.Tank.Vicks = 1;
            var (weapon, direction) = (rig.Tank.Weapon, rig.Tank.Direction);
            rig.Frames(10);
            for (var i = 0; i < frames; i++)
                rig.Hold(first);
            rig.Tap(Scancode.PageUp);
            rig.Frames(60);

            Assert.Equal(400, rig.Tank.Power);
            Assert.Equal(first == Scancode.Tab, rig.Tank.Weapon != weapon);
            Assert.Equal(first == Scancode.I, rig.Tank.Direction != direction);
            Assert.Equal(first == Scancode.H ? 1 : first == Scancode.V ? 2 : 0, rig.Tank.Guidance);
        }
    }

    /// <summary>The same for the arrows, which wait with Alt only.</summary>
    [Fact]
    public void An_arrow_pressed_as_the_last_one_is_let_go_counts_once()
    {
        var rig = new Rig(new TurnSettings(true, 20));
        rig.Tank.Aim(45, 300);
        rig.Frames(10);
        for (var i = 0; i < 6; i++)
            rig.Hold(Scancode.Alt, Scancode.Left);
        rig.Tap(Scancode.Alt, Scancode.PageUp);
        rig.Frames(60);
        Assert.Equal((46, 400), (rig.Tank.Angle, rig.Tank.Power));
    }

    /// <summary>
    /// The routine tests H and V before Tab: a tap that begins as Tab comes up must wait for the next poll, not be taken as seen.
    /// </summary>
    [Fact]
    public void A_key_the_routine_has_passed_already_is_not_lost()
    {
        var rig = new Rig(new TurnSettings(true, 20));
        rig.Tank.Herbs = 1;
        var weapon = rig.Tank.Weapon;
        rig.Frames(10);
        for (var i = 0; i < 6; i++)
            rig.Hold(Scancode.Tab);
        rig.Tap(Scancode.H);
        rig.Frames(60);
        Assert.NotEqual(weapon, rig.Tank.Weapon);
        Assert.Equal(1, rig.Tank.Guidance);
    }

    /// <summary>Taps during a long delay: the one that waits for its release does not swallow those after it.</summary>
    [Fact]
    public void Taps_that_follow_a_tap_with_a_release_loop_are_not_lost()
    {
        var rig = new Rig(new TurnSettings(false, 200));
        rig.Tank.Aim(45, 300);
        var weapon = rig.Tank.Weapon;
        rig.Tap(Scancode.Tab);
        rig.Tap(Scancode.PageUp);
        rig.Frame();
        rig.Tap(Scancode.PageUp);
        rig.Frames(100);
        Assert.NotEqual(weapon, rig.Tank.Weapon);
        Assert.Equal(500, rig.Tank.Power);
    }

    /// <summary>
    /// #466 P3-1: the same key a second time while the delay before its first press still runs: it was up in between, so the
    /// turn does not wait for the second one, and what was pressed between them is not lost.
    /// </summary>
    [Theory]
    [InlineData(20, 1000.0 / 144, Scancode.H, 2, 12)]
    [InlineData(101, At60Hz, Scancode.H, 2, 12)]
    [InlineData(101, At60Hz, Scancode.V, 2, 12)]
    [InlineData(101, At60Hz, Scancode.I, 2, 12)]
    [InlineData(101, At60Hz, Scancode.Tab, 2, 12)]
    public void The_same_key_twice_within_a_delay_swallows_nothing(int turretSpeed, double frameMs, int key, int first, int second)
    {
        var rig = new Rig(new TurnSettings(true, turretSpeed), frameMs: frameMs);
        rig.Tank.Aim(45, 500);
        rig.Player.Tank.Herbs = rig.Player.Tank.Vicks = 1;
        rig.Frames(100);
        rig.Hold(Scancode.PageUp);
        for (var i = 0; i < first; i++)
            rig.Hold(key);
        rig.Hold(Scancode.PageDown);
        for (var i = 0; i < second; i++)
            rig.Hold(key);
        rig.Hold();
        rig.Frames(200);

        Assert.Equal(500, rig.Tank.Power);
        // Twice the same: switched on and off, turned and back; the weapon goes on by two.
        Assert.Equal(0, rig.Tank.Guidance);
        Assert.Equal(Direction(0), rig.Tank.Direction);
        Assert.Equal(WeaponAfter(key == Scancode.Tab ? 2 : 0), rig.Tank.Weapon);
    }

    private static int Direction(int turns) => new Rig(new TurnSettings()).Tank.Direction * (turns % 2 == 0 ? 1 : -1);

    /// <summary>The weapon after <paramref name="count"/> single Tab presses.</summary>
    private static int WeaponAfter(int count)
    {
        var rig = new Rig(new TurnSettings(false));
        for (var i = 0; i < count; i++)
        {
            rig.Tap(Scancode.Tab);
            rig.Frames(20);
        }

        return rig.Tank.Weapon;
    }

    /// <summary>
    /// Chains of 2 to 4 short presses without a pause as in the review of #464, the same key also twice: each counts once.
    /// </summary>
    [Theory]
    [InlineData(8, At60Hz)]
    [InlineData(8, 1000.0 / 144)]
    [InlineData(20, 1000.0 / 144)]
    [InlineData(101, At60Hz)]
    [InlineData(200, 1000.0 / 144)]
    public void Chains_of_short_presses_count_once_each(int turretSpeed, double frameMs)
    {
        int[] keys = [Scancode.Tab, Scancode.H, Scancode.V, Scancode.I, Scancode.PageUp, Scancode.PageDown];
        var weapons = Enumerable.Range(0, 5).Select(WeaponAfter).ToArray();
        var random = new Random(466);
        for (var chain = 0; chain < 200; chain++)
        {
            var rig = new Rig(new TurnSettings(true, turretSpeed), frameMs: frameMs);
            rig.Tank.Aim(45, 500);
            rig.Player.Tank.Herbs = rig.Player.Tank.Vicks = 1;
            rig.Frames(20);
            List<int> pressed = [];
            for (var n = random.Next(2, 5); n > 0; n--)
            {
                // The same key twice in a row without a pause would be one press.
                var key = keys[random.Next(keys.Length)];
                if (pressed is [.., var last] && last == key)
                    rig.Frame();
                pressed.Add(key);
                // PageUp and PageDown repeat while they are held.
                for (var frames = key is Scancode.PageUp or Scancode.PageDown ? 1 : random.Next(1, 10); frames > 0; frames--)
                    rig.Hold(key);
                Array.Clear(rig.Held);
            }

            rig.Frames(300);
            int Count(int key) => pressed.Count(k => k == key);
            var expected = (Power: 500 + 100 * (Count(Scancode.PageUp) - Count(Scancode.PageDown)),
                Guidance: Count(Scancode.H) % 2 + 2 * (Count(Scancode.V) % 2), Direction: Direction(Count(Scancode.I)),
                Weapon: weapons[Count(Scancode.Tab)]);
            Assert.True(expected == (rig.Tank.Power, rig.Tank.Guidance, rig.Tank.Direction, rig.Tank.Weapon),
                $"chain {chain}, scancodes {string.Join(", ", pressed)}: {expected}, but {(rig.Tank.Power, rig.Tank.Guidance, rig.Tank.Direction, rig.Tank.Weapon)}");
        }
    }

    /// <summary>The same for two clicks of the mouse on the arrow of the direction, during a long delay.</summary>
    [Fact]
    public void Two_clicks_within_a_delay_count_twice()
    {
        var rig = new Rig(new TurnSettings(false, 200), PlayerControl.Mouse);
        rig.Tank.Aim(45, 300);
        var direction = rig.Tank.Direction;
        var arrow = new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 2 * 299, MouseY = 4 };
        rig.Frame();
        rig.Frame(new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 120, MouseY = 4 });
        rig.Frame(arrow with { Mouse = MouseButtons.None });
        rig.Frame(arrow);
        rig.Frame(arrow with { Mouse = MouseButtons.None });
        rig.Frames(12, arrow);
        rig.Frames(60, arrow with { Mouse = MouseButtons.None });
        Assert.Equal(direction, rig.Tank.Direction);
        Assert.Equal(46, rig.Tank.Angle);
    }

    /// <summary>
    /// A key pressed while the turn waits for another one, and still held then, counts once and leaves the command of the first
    /// one (#493; the original keeps only the last command).
    /// </summary>
    [Fact]
    public void A_key_held_since_the_wait_is_seen_at_the_release()
    {
        var rig = new Rig(new TurnSettings(false, 101));
        rig.Tank.Aim(45, 300);
        rig.Tank.Herbs = 1;
        rig.Frames(10);
        rig.Hold(Scancode.H);
        rig.Frames(6);
        rig.Hold(Scancode.H, Scancode.PageUp);
        rig.Tap(Scancode.PageUp);
        rig.Frames(60);
        Assert.Equal((400, 1), (rig.Tank.Power, rig.Tank.Guidance));
    }

    /// <summary>No time is saved up while the turn waits for a key to be let go (#444, zug.md section 9).</summary>
    [Fact]
    public void Waiting_for_a_release_saves_no_time()
    {
        var rig = new Rig(new TurnSettings());
        rig.Tank.Aim(20, 300);
        rig.Hold(Scancode.H);
        rig.Frames(60);
        rig.Hold(Scancode.Left);
        rig.Frame();
        // Two frames, 33 ms, a step takes 13.2 ms.
        Assert.InRange(rig.Tank.Angle, 21, 23);
    }

    /// <summary>The time a computer's turn did not use is not spent at once by the next one.</summary>
    [Fact]
    public void A_computer_starts_its_turn_without_saved_time()
    {
        static Intelligence Computer(int player) =>
            Intelligence.Create(ComputerKind.MrStupid, player, new TurboPascalRandom(0x12345678));
        // A longer frame in the first turn leaves another rest when it fires.
        for (var frameMs = 90; frameMs <= 100; frameMs++)
        {
            var rig = new Rig(new TurnSettings(false), PlayerControl.Computer, computer: Computer(1), second: Computer(2));
            IScreen? shown = rig.Screen;
            while (shown == rig.Screen)
                shown = shown!.Update(TimeSpan.FromMilliseconds(frameMs), default);
            for (var i = 0; shown != rig.Screen; i++)
            {
                Assert.True(i < 10_000);
                shown = shown!.Update(TimeSpan.FromMilliseconds(frameMs), default);
            }

            var (angle, power) = (rig.SecondTank.Angle, rig.SecondTank.Power);

            // The first command comes at once, the second one after 2.7 ms; one makes at most 10 units of power.
            Assert.Same(rig.Screen, rig.Screen.Update(TimeSpan.FromMilliseconds(1), default));
            Assert.InRange(Math.Abs(rig.SecondTank.Angle - angle) + Math.Abs(rig.SecondTank.Power - power), 0, 10);
        }
    }

    /// <summary>
    /// The cheat loop clears Space while it is held; let go and pressed again within the delay after it, it fires.
    /// </summary>
    [Fact]
    public void A_key_the_turn_cleared_works_again_after_a_new_press()
    {
        var rig = new Rig(new TurnSettings(false, 200));
        rig.Frames(20);
        rig.Hold(Scancode.PadInsert, Scancode.PadDelete);
        rig.Frames(20);
        rig.Hold(Scancode.Space);
        rig.Frame();
        rig.Hold();
        rig.Frame();
        rig.Hold(Scancode.Space);
        rig.Hold();
        var fired = false;
        for (var i = 0; i < 30 && !fired; i++)
            fired = rig.Screen.Update(TimeSpan.FromMilliseconds(At60Hz), default) != rig.Screen;
        Assert.True(fired);
    }

    /// <summary>
    /// Probe, a whole command without Delay and tones: direction 4.2 ms at 45 degrees and 4.3 at 75 (#453 P3-2; 2.3 at 0 and
    /// 3.0 at 90), Tab 0.48 to 0.60, H 0.10. Measured up to the effect of a second key, whose own
    /// time (power, number after the tone) is taken off by a run without the first one.
    /// </summary>
    [Theory]
    [InlineData(Scancode.I, 4.1, 4.3)]
    [InlineData(Scancode.Tab, 0.45, 0.62)]
    [InlineData(Scancode.H, 0.08, 0.12)]
    public void A_single_command_takes_as_long_as_in_the_original(int key, double from, double to)
    {
        const double frameMs = 0.01;
        Assert.InRange((Frames(key) - Frames(Scancode.G)) * frameMs, from, to);

        static int Frames(int key)
        {
            var rig = new Rig(new TurnSettings(false, 1), frameMs: frameMs);
            rig.Tank.Aim(45, 300);
            rig.Tap(key);
            rig.Held[Scancode.PageUp] = true;
            var frames = 0;
            for (; rig.Tank.Power == 300; frames++)
            {
                Assert.True(frames < 10_000);
                rig.Frame();
            }

            return frames;
        }
    }

    /// <summary>Probe: the mouse takes 0.2 ms more per command than the keys, here for the power (2.58).</summary>
    [Fact]
    public void The_mouse_is_polled_as_slowly_as_in_the_original()
    {
        var rig = new Rig(new TurnSettings(false, 0), PlayerControl.Mouse, frameMs: 1);
        rig.Tank.Aim(45, 300);
        var click = new ScreenInput(Mouse: MouseButtons.Right) { MouseX = 140, MouseY = 12 };
        Assert.InRange(rig.StepMs(() => rig.Tank.Power, 300, click), 2.74, 2.84);
    }

    /// <summary>Probe: a computer's angle 5.3 to 5.4 ms, 5.23 without the command of its intelligence.</summary>
    [Fact]
    public void A_computer_is_polled_as_slowly_as_in_the_original()
    {
        const double frameMs = 0.01;
        var rig = new Rig(new TurnSettings(false), PlayerControl.Computer, frameMs: frameMs,
            computer: Intelligence.Create(ComputerKind.MrStupid, 1, new TurboPascalRandom(0x12345678)));
        rig.Tank.Aim(89, 200);
        var (angle, first, last, steps) = (rig.Tank.Angle, 0, 0, 0);
        for (var frames = 1; frames < 1_000_000 && rig.Screen.Update(TimeSpan.FromMilliseconds(frameMs), default) == rig.Screen; frames++)
        {
            if (rig.Tank.Angle == angle)
                continue;
            angle = rig.Tank.Angle;
            // Only numbers of two digits count.
            if (angle < 10)
                break;
            if (first == 0)
                first = frames;
            else
                steps++;
            last = frames;
        }

        Assert.True(steps > 20, $"{steps} steps");
        Assert.InRange((last - first) * frameMs / steps, 5.3, 5.4);
    }
}
