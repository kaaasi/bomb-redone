using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>The turn of a gamepad player (E4, R9-D5 = C): it reads the gamepad alone, without one the keyboard.</summary>
public sealed class PadTurnTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    /// <summary>One turn on <see cref="PlayfieldTurnScreen"/>, which drives it like the round; the gamepad goes in as <see cref="KeyHelpKeyScreen"/> hands it over.</summary>
    private sealed class Rig
    {
        private readonly bool[] _held = new bool[Scancode.Count];
        private readonly PlayfieldTurnScreen _screen;
        private readonly Playfield _field;
        private PadButtons _before;

        public Rig(PlayerControl control, PadBindings? bindings = null, int players = 3)
        {
            var random = new TurboPascalRandom(0x12345678);
            var field = _field = Playfield.Build(new PlayfieldOptions(players, 0, 0, 0xFFFF, 2, false), random);
            var wind = Wind.Choose(2, random);
            var playfield = new PlayfieldScreen(Fonts, field, wind, [.. Enumerable.Range(1, players).Select(n => "Player " + n)]);
            Players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
            foreach (var p in Players)
                p.SetDefaultStocks();
            _screen = new PlayfieldTurnScreen(playfield, new PlayfieldTurnView(playfield, Fonts, wind), Players,
                [control, .. Enumerable.Repeat(PlayerControl.Keyboard, players - 1)], 1, 1, () => [.. _held],
                new ShotSettings(10, wind.Value, false, false), 0, false, random,
                new ShotTiming(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero), new TurnSettings(), () => null)
            {
                PadBindings = bindings ?? PadBindings.Original,
            };
        }

        public List<TurnPlayer> Players { get; }

        public PlayfieldTank Tank => Players[0].Tank;

        /// <summary>The shot has been fired.</summary>
        public bool Over { get; private set; }

        /// <summary>The line chosen in the MIRV dialog: its colour is red.</summary>
        public int MirvLine => Enumerable.Range(0, 5).Single(i =>
            _field.Palette.Rgb.Slice(3 * (MirvSetupDialog.ColorBase + i), 3).SequenceEqual((byte[])[63, 22, 22]));

        /// <summary>One frame of 16 ms with these keys and buttons down; null: no gamepad.</summary>
        public void Frame(PadButtons? pad = PadButtons.None, MouseButtons mouse = MouseButtons.None, params int[] keys)
        {
            Array.Clear(_held);
            foreach (var key in keys)
                _held[key] = true;
            PadInput? input = pad is { } b ? new PadInput(b) { Pressed = b & ~_before } : null;
            _before = pad ?? PadButtons.None;
            if (!Over)
                Over = _screen.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(Mouse: mouse) { Pad = input }) != _screen;
        }

        /// <summary>Down for some frames and up for some.</summary>
        public void Press(params PadButtons[] buttons)
        {
            foreach (var button in buttons)
            {
                for (var i = 0; i < 4; i++)
                    Frame(button);
                for (var i = 0; i < 4; i++)
                    Frame();
            }
        }
    }

    [Fact]
    public void Each_button_does_what_the_table_of_the_original_buttons_says()
    {
        var rig = new Rig(PlayerControl.Gamepad);
        rig.Tank.Aim(45, 300);
        rig.Tank.Herbs = rig.Tank.Vicks = 1;
        void Changes(PadButtons button, Func<int> value, int sign)
        {
            var before = value();
            rig.Press(button);
            Assert.Equal(sign, Math.Sign(value() - before));
        }

        var direction = rig.Tank.Direction;
        Changes(PadButtons.Left, () => rig.Tank.Angle, direction);
        Changes(PadButtons.Right, () => rig.Tank.Angle, -direction);
        Changes(PadButtons.Up, () => rig.Tank.Power, 1);
        Changes(PadButtons.Down, () => rig.Tank.Power, -1);
        Changes(PadButtons.RightTrigger, () => rig.Tank.Power, 1);
        Changes(PadButtons.LeftTrigger, () => rig.Tank.Power, -1);
        rig.Press(PadButtons.X);
        Assert.Equal(-direction, rig.Tank.Direction);
        rig.Press(PadButtons.Y);
        Assert.Equal(1, rig.Tank.Guidance);
        rig.Press(PadButtons.Y, PadButtons.B);
        Assert.Equal(2, rig.Tank.Guidance);
        rig.Press(PadButtons.B, PadButtons.Back, PadButtons.Start);
        Assert.Equal(0, rig.Tank.Guidance);

        rig.Tank.Stock[3] = 1;
        rig.Tank.Weapon = 1;
        rig.Press(PadButtons.RightShoulder);
        var next = rig.Tank.Weapon;
        Assert.NotEqual(1, next);
        rig.Press(PadButtons.LeftShoulder);
        Assert.Equal(1, rig.Tank.Weapon);
        Assert.False(rig.Over);
        rig.Press(PadButtons.A);
        Assert.True(rig.Over);
    }

    [Fact]
    public void Changed_buttons_replace_the_others()
    {
        var rig = new Rig(PlayerControl.Gamepad, PadBindings.Original.With(PadAction.Fire, PadButtons.Start).With(PadAction.PowerUp, PadButtons.A));
        rig.Tank.Aim(45, 300);
        rig.Press(PadButtons.A);
        Assert.True(rig.Tank.Power > 300);
        Assert.False(rig.Over);
        rig.Press(PadButtons.Start);
        Assert.True(rig.Over);
    }

    [Fact]
    public void A_keyboard_player_does_not_react_to_the_gamepad()
    {
        var rig = new Rig(PlayerControl.Keyboard);
        rig.Tank.Aim(45, 300);
        foreach (var action in PadBindings.Actions)
            rig.Press(PadBindings.Original[action]);
        Assert.Equal((45, 300, 0, false), (rig.Tank.Angle, rig.Tank.Power, rig.Tank.Guidance, rig.Over));
        rig.Frame(PadButtons.None, MouseButtons.None, Scancode.Space);
        rig.Frame();
        Assert.True(rig.Over);
    }

    [Fact]
    public void A_gamepad_player_does_not_react_to_keyboard_and_mouse()
    {
        var rig = new Rig(PlayerControl.Gamepad);
        rig.Tank.Aim(45, 300);
        foreach (var key in new[] { Scancode.Left, Scancode.Up, Scancode.PageUp, Scancode.Tab, Scancode.Space, Scancode.Enter, Scancode.I })
        {
            for (var i = 0; i < 4; i++)
                rig.Frame(PadButtons.None, MouseButtons.Left | MouseButtons.Right, key);
        }

        Assert.Equal((45, 300, false), (rig.Tank.Angle, rig.Tank.Power, rig.Over));
        // A mouse button held down does not hold the shot up either.
        rig.Frame(PadButtons.A, MouseButtons.Left);
        rig.Frame(PadButtons.None, MouseButtons.Left);
        Assert.True(rig.Over);
    }

    /// <summary>Pulled out in the middle of the turn with a button down: it counts as up, the keyboard goes on.</summary>
    [Fact]
    public void Without_a_gamepad_the_keyboard_steers()
    {
        var rig = new Rig(PlayerControl.Gamepad);
        rig.Tank.Aim(45, 300);
        for (var i = 0; i < 4; i++)
            rig.Frame(PadButtons.X | PadButtons.Up);
        rig.Frame(null);
        var (direction, power) = (rig.Tank.Direction, rig.Tank.Power);
        for (var i = 0; i < 6; i++)
            rig.Frame(null);
        Assert.Equal(power, rig.Tank.Power);
        for (var i = 0; i < 4; i++)
            rig.Frame(null, MouseButtons.None, Scancode.Down);
        Assert.True(rig.Tank.Power < power);
        Assert.Equal(direction, rig.Tank.Direction);
        // Plugged in again.
        rig.Press(PadButtons.RightTrigger);
        Assert.True(rig.Tank.Power > power);
        rig.Frame(null, MouseButtons.None, Scancode.Space);
        rig.Frame(null);
        Assert.True(rig.Over);
    }

    /// <summary>The target selection reads typed keys: D-pad and A, whatever the buttons of the turn are.</summary>
    [Fact]
    public void The_target_of_the_guidance_is_chosen_with_the_D_pad_and_A()
    {
        var rig = new Rig(PlayerControl.Gamepad, PadBindings.Original.With(PadAction.Fire, PadButtons.RightTrigger)
            .With(PadAction.TurretLeft, PadButtons.LeftShoulder));
        rig.Tank.Herbs = 1;
        rig.Press(PadButtons.Y, PadButtons.RightTrigger);
        Assert.Equal((1, 2), (rig.Tank.Guidance, rig.Tank.GuidanceTarget));
        rig.Press(PadButtons.Right);
        Assert.Equal(3, rig.Tank.GuidanceTarget);
        rig.Press(PadButtons.Left, PadButtons.Left);
        Assert.Equal(3, rig.Tank.GuidanceTarget);
        rig.Press(PadButtons.RightTrigger, PadButtons.B);
        Assert.False(rig.Over);
        rig.Press(PadButtons.A);
        Assert.True(rig.Over);
    }

    /// <summary>The dialog has the buttons of the menus; those held from the shot do not end its first page.</summary>
    [Theory]
    [InlineData(PadButtons.A)]
    [InlineData(PadButtons.X)]
    [InlineData(PadButtons.Down)]
    [InlineData(PadButtons.RightTrigger)]
    public void The_MIRV_dialog_has_the_buttons_of_the_menus(PadButtons fire)
    {
        var rig = new Rig(PlayerControl.Gamepad, PadBindings.Original.With(PadAction.Fire, fire));
        rig.Tank.Stock[TurnPlayer.Mirv] = 1;
        rig.Tank.Weapon = TurnPlayer.Mirv;
        for (var i = 0; i < 10; i++)
            rig.Frame(fire);
        Assert.Equal(0, rig.MirvLine);
        for (var i = 0; i < 4; i++)
            rig.Frame();
        rig.Press(PadButtons.Down, PadButtons.Down, PadButtons.Up, PadButtons.Down);
        Assert.Equal(2, rig.MirvLine);
        rig.Press(PadButtons.A);
        // B goes back from the second page, X ends a page like A.
        Assert.Equal(0, rig.MirvLine);
        rig.Press(PadButtons.B, PadButtons.Down, PadButtons.Down, PadButtons.Down);
        Assert.Equal(3, rig.MirvLine);
        rig.Press(PadButtons.X, PadButtons.Down);
        Assert.Equal((1, false), (rig.MirvLine, rig.Over));
        rig.Press(PadButtons.A);
        Assert.True(rig.Over);
    }
}
