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
public sealed class PlayfieldTurnTempoTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private const double At60Hz = 1000.0 / 60;

    private sealed class Rig
    {
        public readonly bool[] Held = new bool[Scancode.Count];
        public readonly PlayfieldTank Tank;
        public readonly PlayfieldTurnScreen Screen;
        private readonly double _frameMs;

        public Rig(TurnSettings turn, PlayerControl control = PlayerControl.Keyboard, double frameMs = At60Hz,
            Intelligence? computer = null)
        {
            _frameMs = frameMs;
            var random = new TurboPascalRandom(0x12345678);
            var field = Playfield.Build(new PlayfieldOptions(2, 0, 0, 0xFFFF, 2, false), random);
            var wind = Wind.Choose(2, random);
            var playfield = new PlayfieldScreen(Fonts, field, wind, ["Player 1", "Player 2"]);
            var view = new PlayfieldTurnView(playfield, Fonts, wind);
            var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
            foreach (var p in players)
                p.SetDefaultStocks();
            players[0].Computer = computer;
            Tank = players[0].Tank;
            Screen = new PlayfieldTurnScreen(playfield, view, players, [control, PlayerControl.Keyboard], 1, 1,
                () => (bool[])Held.Clone(), new ShotSettings(10, wind.Value, false, false), 0, false, random,
                new ShotTiming(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero), turn, () => null);
        }

        public void Frame(ScreenInput input = default) =>
            Assert.Same(Screen, Screen.Update(TimeSpan.FromMilliseconds(_frameMs), input));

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
}
