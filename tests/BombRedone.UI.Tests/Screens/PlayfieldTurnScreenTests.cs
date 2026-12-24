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
/// The host of the turn (Desktop) with synthetic fonts: frames of 16 ms, held keys as the keyboard handler's table.
/// Checks the timing of the polls (delay TS per poll), the waits for release, the shot and the next player.
/// </summary>
public sealed class PlayfieldTurnScreenTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    private sealed class Rig
    {
        public readonly bool[] Held = new bool[Scancode.Count];
        public readonly List<TurnPlayer> Players;
        public readonly PlayfieldTurnScreen Screen;
        public readonly Playfield Field;
        public int NextRounds;

        public Rig(params PlayerControl[] controls)
            : this(new TurnSettings(), controls)
        {
        }

        public Rig(TurnSettings turn, params PlayerControl[] controls)
        {
            var random = new TurboPascalRandom(0x12345678);
            var field = Field = Playfield.Build(new PlayfieldOptions(controls.Length, 0, 0, 0xFFFF, 2, false), random);
            var wind = Wind.Choose(2, random);
            var names = Enumerable.Range(1, controls.Length).Select(n => "Player " + n).ToArray();
            var playfield = new PlayfieldScreen(Fonts, field, wind, names);
            var view = new PlayfieldTurnView(playfield, Fonts, wind);
            Players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
            foreach (var p in Players)
                p.SetDefaultStocks();
            Screen = new PlayfieldTurnScreen(playfield, view, Players, controls, 1, 1, () => (bool[])Held.Clone(),
                new ShotSettings(10, wind.Value, false, false), 0, false, random,
                new ShotTiming(TimeSpan.Zero, TimeSpan.Zero, TimeSpan.Zero), turn, () =>
                {
                    NextRounds++;
                    return null;
                });
        }

        public IScreen? Run(int frames, ScreenInput input = default)
        {
            IScreen? current = Screen;
            for (var i = 0; i < frames && current is not null; i++)
                current = current.Update(Frame, input);
            return current;
        }
    }

    [Fact]
    public void A_held_arrow_repeats_about_every_delay()
    {
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Angle;
        rig.Held[Scancode.Right] = true;
        rig.Run(10);
        var turned = start - rig.Players[0].Tank.Angle;

        // 160 ms at TS = 8 ms and 5.2 ms of computing per step (#444): about 12 steps.
        Assert.InRange(turned, 11, 13);
    }

    [Fact]
    public void The_delay_is_the_turret_speed_of_the_settings()
    {
        var rig = new Rig(new TurnSettings(Delay: 16), PlayerControl.Keyboard, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Angle;
        rig.Held[Scancode.Right] = true;
        rig.Run(10);
        var turned = start - rig.Players[0].Tank.Angle;

        // 160 ms at TS = 16 ms and 5.2 ms of computing per step (#444): 7 or 8 steps.
        Assert.InRange(turned, 7, 8);
    }

    [Fact]
    public void A_turret_speed_above_100_ms_still_turns()
    {
        // Gesamtreview runde 3, R3-G1: the original waits Delay(101) per poll (zug.py run with TS 101: delays 101, 101).
        var rig = new Rig(new TurnSettings(Delay: 101), PlayerControl.Keyboard, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Angle;
        rig.Held[Scancode.Right] = true;
        rig.Run(100);
        var turned = start - rig.Players[0].Tank.Angle;

        // 1600 ms at TS = 101 ms and 5.2 ms of computing per step: about 15 steps.
        Assert.InRange(turned, 14, 17);
    }

    [Fact]
    public void A_long_frame_does_not_catch_up_more_than_100_ms()
    {
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Angle;
        rig.Held[Scancode.Right] = true;
        IScreen? current = rig.Screen;
        current = current.Update(TimeSpan.FromSeconds(2), default);
        var turned = start - rig.Players[0].Tank.Angle;

        // A stalled frame of 2 s counts as 100 ms: at TS = 8 ms about 8 steps, not 150.
        Assert.NotNull(current);
        Assert.InRange(turned, 1, 14);
    }

    [Fact]
    public void With_Alt_an_arrow_turns_once_after_it_is_released()
    {
        // O7:1203: with Alt the routine waits until the arrow is up; O7:040C turns only after it returns.
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Angle;
        rig.Held[Scancode.Alt] = true;
        rig.Held[Scancode.Left] = true;
        rig.Run(10);
        Assert.Equal(start, rig.Players[0].Tank.Angle);
        rig.Held[Scancode.Left] = false;
        rig.Run(1);
        Assert.Equal(start + 1, rig.Players[0].Tank.Angle);
        rig.Held[Scancode.Left] = true;
        rig.Run(5);
        Assert.Equal(start + 1, rig.Players[0].Tank.Angle);
        rig.Held[Scancode.Left] = false;
        rig.Run(1);
        Assert.Equal(start + 2, rig.Players[0].Tank.Angle);
    }

    [Fact]
    public void Tab_changes_the_weapon_only_after_it_is_released()
    {
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Weapon;
        rig.Held[Scancode.Tab] = true;
        rig.Run(10);
        Assert.Equal(start, rig.Players[0].Tank.Weapon);
        rig.Held[Scancode.Tab] = false;
        rig.Run(1);
        Assert.NotEqual(start, rig.Players[0].Tank.Weapon);
    }

    [Fact]
    public void A_key_pressed_while_another_is_waited_for_counts_after_the_release()
    {
        // O7:10F1 waits for Tab, then the routine reads I (O7:1104) from the live table.
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        var direction = rig.Players[0].Tank.Direction;
        rig.Held[Scancode.Tab] = true;
        rig.Run(2);
        rig.Held[Scancode.I] = true;
        rig.Run(2);
        Assert.Equal(direction, rig.Players[0].Tank.Direction);
        rig.Held[Scancode.Tab] = false;
        rig.Run(2);
        rig.Held[Scancode.I] = false;
        rig.Run(2);
        Assert.Equal(-direction, rig.Players[0].Tank.Direction);
    }

    [Fact]
    public void A_held_click_on_the_weapon_bar_changes_the_weapon_once()
    {
        var rig = new Rig(PlayerControl.Mouse, PlayerControl.Keyboard);
        foreach (var p in rig.Players)
            Array.Fill(p.Tank.Stock, 999);
        var start = rig.Players[0].Tank.Weapon;
        var click = new ScreenInput(Mouse: MouseButtons.Right) { MouseX = 2 * WeaponBar.FieldLeft(8), MouseY = 20 };
        rig.Run(10, click);
        Assert.Equal(start, rig.Players[0].Tank.Weapon);
        rig.Run(2);
        Assert.Equal(start + 1, rig.Players[0].Tank.Weapon);
    }

    [Fact]
    public void The_mouse_shot_starts_only_after_both_buttons_are_up()
    {
        var rig = new Rig(PlayerControl.Mouse, PlayerControl.Keyboard);
        var both = new ScreenInput(Mouse: MouseButtons.Left | MouseButtons.Right) { MouseX = 320, MouseY = 100 };
        Assert.Same(rig.Screen, rig.Run(10, both));
        Assert.Equal(30, rig.Players[0].Tank.Stock[1]);
        Assert.IsType<PlayfieldShotScreen>(rig.Run(1));
        Assert.Equal(29, rig.Players[0].Tank.Stock[1]);
    }

    [Fact]
    public void Fire_shoots_and_passes_the_turn()
    {
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        rig.Held[Scancode.Space] = true;
        var screen = rig.Run(1);
        Assert.IsType<PlayfieldShotScreen>(screen);
        Assert.Equal(29, rig.Players[0].Tank.Stock[1]);
        rig.Held[Scancode.Space] = false;
        var after = rig.Run(1000, default);
        Assert.Equal(1, rig.Players[1].Turns);
        Assert.Equal(0, rig.NextRounds);
        _ = after;
    }

    [Fact]
    public void One_shot_takes_one_from_the_tank_stock()
    {
        // Review zug P2-3: the stock lives in PlayfieldTank only (spur waffen); Core/Shot (O4:01B7) takes one per shot and
        // the host takes nothing, so the turn and the shot see the same count.
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        var tank = rig.Players[0].Tank;
        var before = tank.Stock[tank.Weapon];
        Assert.Equal(30, before);
        rig.Held[Scancode.Space] = true;
        Assert.IsType<PlayfieldShotScreen>(rig.Run(1));
        Assert.Equal(before - 1, tank.Stock[tank.Weapon]);
    }

    [Fact]
    public void The_mirv_fires_with_the_choice_of_its_dialog()
    {
        // Same field and seed, the dialog differs only in the detonation: Impact explodes the parts, None does not
        // (O4:13D4 through WeaponShot.Fire); the stock drops by one either way.
        var impact = MirvShotThroughDialog(detonationY: 80);
        var none = MirvShotThroughDialog(detonationY: 120);
        Assert.Equal((4, 4), (impact.Stock, none.Stock));
        Assert.NotEqual(impact.Screen, none.Screen);
    }

    private static (int Stock, byte[] Screen) MirvShotThroughDialog(int detonationY)
    {
        var rig = new Rig(PlayerControl.Mouse, PlayerControl.Keyboard);
        var tank = rig.Players[0].Tank;
        tank.Stock[TurnPlayer.Mirv] = 5;
        tank.Weapon = TurnPlayer.Mirv;
        IScreen? Until(int frames, ScreenInput input)
        {
            IScreen? current = rig.Screen;
            for (var i = 0; i < frames && current == rig.Screen; i++)
                current = rig.Screen.Update(Frame, input);
            return current;
        }

        var at = new ScreenInput { MouseX = 320, MouseY = 100 };
        Assert.Same(rig.Screen, Until(10, at with { Mouse = MouseButtons.Left | MouseButtons.Right }));
        Assert.Same(rig.Screen, Until(5, at));                                                 // dialog page 1
        Assert.Same(rig.Screen, Until(5, at with { Mouse = MouseButtons.Left, MouseY = 95 }));  // pattern Horizontal
        Assert.Same(rig.Screen, Until(5, at with { MouseY = detonationY }));                    // page 2
        Assert.IsType<PlayfieldShotScreen>(Until(5, at with { Mouse = MouseButtons.Left, MouseY = detonationY }));
        return (tank.Stock[TurnPlayer.Mirv], rig.Field.Screen.Pixels.ToArray());
    }

    [Fact]
    public void F2_asks_for_the_next_round()
    {
        var rig = new Rig(PlayerControl.Keyboard, PlayerControl.Keyboard);
        rig.Held[PlayfieldTurnScreen.NextRoundKey] = true;
        Assert.Null(rig.Run(1));
        Assert.Equal(1, rig.NextRounds);
    }

    [Fact]
    public void A_mouse_click_on_the_angle_field_turns_once_per_poll()
    {
        var rig = new Rig(PlayerControl.Mouse, PlayerControl.Keyboard);
        var start = rig.Players[0].Tank.Angle;
        rig.Run(1, new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 120, MouseY = 4 });
        Assert.True(rig.Players[0].Tank.Angle > start);
    }
}
