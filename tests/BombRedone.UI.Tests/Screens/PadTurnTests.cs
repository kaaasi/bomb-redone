using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Text;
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
        private readonly BossKeyScreen? _boss;
        private PadButtons _before;

        /// <param name="anyTime">The turn runs behind the any-time keys (<see cref="Host"/>), as in the game.</param>
        public Rig(PlayerControl control, PadBindings? bindings = null, int players = 3, bool anyTime = false)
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
            if (!anyTime)
                return;
            _boss = new BossKeyScreen(_screen, BossFont.FromBitmapFont(BitmapFontSubstitute.Create()), () => null);
            var status = new StatusWindowData(OptionsSettings.ForConfig(null), true, true, 1, 2, WallSetting.None, WindSetting.None);
            Host = new KeyHelpKeyScreen(_boss, BitmapFontSubstitute.Create(), () => [.. _held], () => control, status: () => status,
                padBindings: () => _screen.PadBindings) { Enabled = true };
            Frame();
        }

        /// <summary>The any-time keys around the turn, if asked for.</summary>
        public KeyHelpKeyScreen? Host { get; }

        /// <summary>The overview or the status window is open.</summary>
        public bool WindowOpen => Host is { Help: not null } or { Status: not null };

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
            if (Host is not null && !Over)
            {
                Host.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(Mouse: mouse) { Pad = pad is { } raw ? new PadInput(raw) : null });
                Over = _boss!.Inner != _screen;
            }
            else if (!Over)
                Over = _screen.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(Mouse: mouse) { Pad = input }) != _screen;
        }

        /// <summary>F1 on the keyboard, behind the any-time keys.</summary>
        public void F1(bool pad = true) =>
            Host!.Update(TimeSpan.FromMilliseconds(16), new ScreenInput(true) { Keys = [KeyHelpKeyScreen.F1], Pad = pad ? new PadInput() : null });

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

    // ---------------------------------------------------------------- the windows on the buttons of the dialogs

    /// <summary>
    /// The buttons of the target selection and the MIRV dialog are fixed, those of the overview and the status window are not:
    /// on the same button the window would come each time and the turn never end (review P2-1 of #489).
    /// </summary>
    [Theory]
    [InlineData(PadAction.KeyList, PadButtons.A)]
    [InlineData(PadAction.Status, PadButtons.A)]
    [InlineData(PadAction.KeyList, PadButtons.Left)]
    [InlineData(PadAction.Status, PadButtons.Right)]
    public void A_window_on_a_button_of_the_target_selection_does_not_open_there(PadAction window, PadButtons button)
    {
        var bindings = PadBindings.Original.With(window, button);
        var rig = new Rig(PlayerControl.Gamepad, bindings, anyTime: true);
        rig.Tank.Herbs = 1;
        // In the turn itself it opens, and a button closes it.
        rig.Press(button);
        Assert.True(rig.WindowOpen);
        rig.Press(PadButtons.Y);
        Assert.False(rig.WindowOpen);

        rig.Press(bindings[PadAction.GuidanceH], bindings[PadAction.Fire]);
        Assert.Equal((1, 2, false), (rig.Tank.Guidance, rig.Tank.GuidanceTarget, rig.Over));
        rig.Press(PadButtons.Right);
        Assert.Equal((3, false), (rig.Tank.GuidanceTarget, rig.WindowOpen));
        rig.Press(PadButtons.Left);
        Assert.Equal((2, false), (rig.Tank.GuidanceTarget, rig.WindowOpen));
        rig.Press(PadButtons.A);
        Assert.Equal((true, false), (rig.Over, rig.WindowOpen));
    }

    [Theory]
    [InlineData(PadButtons.A, PadButtons.X)]
    [InlineData(PadButtons.B, PadButtons.A)]
    [InlineData(PadButtons.Up, PadButtons.Down)]
    public void Windows_on_the_buttons_of_the_MIRV_dialog_do_not_open_there(PadButtons list, PadButtons status)
    {
        var bindings = PadBindings.Original.With(PadAction.KeyList, list).With(PadAction.Status, status);
        var rig = new Rig(PlayerControl.Gamepad, bindings, anyTime: true);
        rig.Tank.Stock[TurnPlayer.Mirv] = 1;
        rig.Tank.Weapon = TurnPlayer.Mirv;
        rig.Press(bindings[PadAction.Fire]);
        rig.Press(PadButtons.Down, PadButtons.Down, PadButtons.Up);
        Assert.Equal((1, false), (rig.MirvLine, rig.WindowOpen));
        rig.Press(PadButtons.X, PadButtons.Down);
        Assert.Equal((1, false), (rig.MirvLine, rig.WindowOpen));
        rig.Press(PadButtons.B);
        Assert.Equal((0, false, false), (rig.MirvLine, rig.WindowOpen, rig.Over));
        rig.Press(PadButtons.A, PadButtons.A);
        Assert.Equal((true, false), (rig.Over, rig.WindowOpen));
    }

    /// <summary>Only the buttons of the dialog are taken: the windows on others open over it, and the dialog goes on.</summary>
    [Fact]
    public void Windows_on_other_buttons_open_in_the_dialogs_too()
    {
        // X means something in the MIRV dialog only.
        var bindings = PadBindings.Original.With(PadAction.KeyList, PadButtons.X);
        var rig = new Rig(PlayerControl.Gamepad, bindings, anyTime: true);
        rig.Tank.Herbs = 1;
        rig.Tank.Stock[TurnPlayer.Mirv] = 1;
        rig.Tank.Weapon = TurnPlayer.Mirv;
        rig.Press(PadButtons.Y, PadButtons.A);
        foreach (var button in new[] { PadButtons.X, PadButtons.Start })
        {
            rig.Press(button);
            Assert.True(rig.WindowOpen);
            rig.Press(PadButtons.A);
            Assert.Equal((false, false), (rig.WindowOpen, rig.Over));
        }

        rig.Press(PadButtons.A);
        Assert.Equal(0, rig.MirvLine);
        rig.Press(PadButtons.Start);
        Assert.True(rig.WindowOpen);
        rig.Press(PadButtons.A);
        Assert.Equal((false, 0), (rig.WindowOpen, rig.MirvLine));
        rig.Press(PadButtons.X, PadButtons.X);
        Assert.True(rig.Over);
    }

    /// <summary>Two keys of the dialog in one frame: it reads both in one poll, Up first.</summary>
    [Fact]
    public void Up_and_Down_together_in_the_MIRV_dialog_act_in_one_poll()
    {
        var rig = new Rig(PlayerControl.Gamepad);
        rig.Tank.Stock[TurnPlayer.Mirv] = 1;
        rig.Tank.Weapon = TurnPlayer.Mirv;
        rig.Press(PadButtons.A);
        rig.Frame(PadButtons.Up | PadButtons.Down);
        for (var i = 0; i < 4; i++)
            rig.Frame();
        Assert.Equal(1, rig.MirvLine);
    }

    // ---------------------------------------------------------------- the overview in the dialogs (#496)

    /// <summary>The overview F1 opens now, closed again with Y, which no dialog has.</summary>
    private static byte[] Overview(Rig rig)
    {
        rig.F1();
        Assert.Equal(PlayerControl.Gamepad, rig.Host!.Help!.Control);
        var pixels = rig.Host.Help.Screen.Pixels.ToArray();
        rig.Press(PadButtons.Y);
        Assert.False(rig.WindowOpen);
        return pixels;
    }

    /// <summary>The text drawn like the overview at <paramref name="x"/> and the line <paramref name="y"/> stands there, and nothing after it.</summary>
    private static void AssertLine(byte[] pixels, int x, int y, params string[] labelsAndKeys)
    {
        var expected = new Surface();
        var text = new GraphText(BitmapFontSubstitute.Create());
        text.SetTextJustify(HorizontalJustify.Left, VerticalJustify.Center);
        var at = x;
        for (var i = 0; i < labelsAndKeys.Length; i++)
        {
            text.Color = i % 2 == 0 ? KeyHelpScreen.LabelColor : KeyHelpScreen.KeyColor;
            text.OutTextXY(expected, at, y, labelsAndKeys[i]);
            at += 8 * labelsAndKeys[i].Length;
        }

        for (var row = y - 4; row < y + 4; row++)
            Assert.Equal(expected.Pixels.AsSpan(row * 320 + x, 314 - x).ToArray(), pixels.AsSpan(row * 320 + x, 314 - x).ToArray());
    }

    /// <summary>
    /// The example of the review: "Control List" on A, the shot on Back. In the target selection A ends it, Back does nothing,
    /// and A opens no window.
    /// </summary>
    [Fact]
    public void The_overview_shows_the_buttons_of_the_target_selection()
    {
        var bindings = PadBindings.Original.With(PadAction.KeyList, PadButtons.A);
        var rig = new Rig(PlayerControl.Gamepad, bindings, anyTime: true);
        rig.Tank.Herbs = 1;
        var turn = Overview(rig);
        AssertLine(turn, 83, 21, "Help: ", "A ", "Status: ", "Start");
        AssertLine(turn, 43, 31, "Fire:", "Back");

        rig.Press(PadButtons.Y, PadButtons.Back);
        Assert.Equal(2, rig.Tank.GuidanceTarget);
        var target = Overview(rig);
        AssertLine(target, 83, 21, "Status: ", "Start");
        AssertLine(target, 43, 31, "Previous Target:", "Left");
        AssertLine(target, 43, 41, "Next Target:", "Right");
        AssertLine(target, 43, 51, "Select Target:", "A");
        for (var y = 61; y <= 121; y += 10)
            AssertLine(target, 43, y);
        // Title, frame and "Any Time:" stay.
        foreach (var y in Enumerable.Range(1, 16).Concat(Enumerable.Range(126, 74)))
            Assert.Equal(turn.AsSpan(y * 320 + 1, 319).ToArray(), target.AsSpan(y * 320 + 1, 319).ToArray());

        // What it says holds.
        rig.Press(PadButtons.Right);
        Assert.Equal(3, rig.Tank.GuidanceTarget);
        rig.Press(PadButtons.Left, PadButtons.Back);
        Assert.Equal((2, false), (rig.Tank.GuidanceTarget, rig.Over));
        rig.Press(PadButtons.A);
        Assert.True(rig.Over);
    }

    /// <summary>Both pages of the MIRV dialog; B goes back from the second one only.</summary>
    [Fact]
    public void The_overview_shows_the_buttons_of_the_MIRV_dialog()
    {
        var bindings = PadBindings.Original.With(PadAction.Fire, PadButtons.RightTrigger).With(PadAction.Status, PadButtons.B);
        var rig = new Rig(PlayerControl.Gamepad, bindings, anyTime: true);
        rig.Tank.Stock[TurnPlayer.Mirv] = 1;
        rig.Tank.Weapon = TurnPlayer.Mirv;
        rig.Press(PadButtons.RightTrigger);
        for (var page = 1; page <= 2; page++)
        {
            var pixels = Overview(rig);
            AssertLine(pixels, 83, 21, "Help: ", "Back");
            AssertLine(pixels, 43, 31, "Previous Line:", "Up");
            AssertLine(pixels, 43, 41, "Next Line:", "Down");
            AssertLine(pixels, 43, 51, "Select Line:", "A or X");
            AssertLine(pixels, 43, 61, page == 1 ? [] : ["Go Back:", "B"]);
            for (var y = 71; y <= 121; y += 10)
                AssertLine(pixels, 43, y);
            Assert.Equal((0, false), (rig.MirvLine, rig.Over));
            rig.Press(PadButtons.A);
        }

        Assert.True(rig.Over);
    }

    /// <summary>Without a gamepad the keyboard steers the player in the dialogs too: the overview lists the keys as before.</summary>
    [Fact]
    public void Without_a_gamepad_the_overview_in_a_dialog_lists_the_keys()
    {
        var rig = new Rig(PlayerControl.Gamepad, anyTime: true);
        rig.Tank.Herbs = 1;
        rig.Press(PadButtons.Y, PadButtons.A);
        rig.F1(pad: false);
        Assert.Equal(PlayerControl.Keyboard, rig.Host!.Help!.Control);
        var expected = new KeyHelpScreen(BitmapFontSubstitute.Create(), rig.Host.Help.Saved, PlayerControl.Keyboard, () => [], () => null);
        Assert.Equal(expected.Screen.Pixels, rig.Host.Help.Screen.Pixels);
    }
}
