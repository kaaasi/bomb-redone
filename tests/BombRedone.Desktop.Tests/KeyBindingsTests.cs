using BombRedone.Core.Turn;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop.Tests;

/// <summary>The keys of a turn the player sets (E3, R9-D4 = B): their choice and the held-key table.</summary>
public sealed class KeyBindingsTests
{
    private static int[] Codes(KeyBindings bindings, params Keys[] pressed) => Codes(new HeldKeyTable(), bindings, pressed);

    private static int[] Codes(HeldKeyTable table, KeyBindings bindings, params Keys[] pressed)
    {
        var held = table.Held(pressed, bindings);
        return [.. Enumerable.Range(0, held.Length).Where(i => held[i])];
    }

    private static KeyBindings With(params (TurnKey, Keys)[] keys) => KeyBindings.Of(keys);

    public static TheoryData<TurnKey, Keys[], int[]> Actions => new()
    {
        { TurnKey.TurretLeft, [Keys.Left, Keys.NumPad4], [Scancode.Left] },
        { TurnKey.TurretRight, [Keys.Right, Keys.NumPad6], [Scancode.Right] },
        { TurnKey.PowerUp, [Keys.Up, Keys.NumPad8], [Scancode.Up] },
        { TurnKey.PowerDown, [Keys.Down, Keys.NumPad2], [Scancode.Down] },
        { TurnKey.FastPowerUp, [Keys.PageUp, Keys.NumPad9], [Scancode.PageUp] },
        { TurnKey.FastPowerDown, [Keys.PageDown, Keys.NumPad3], [Scancode.PageDown] },
        { TurnKey.NextWeapon, [Keys.Tab], [Scancode.Tab] },
        { TurnKey.PreviousWeapon, [], [Scancode.Tab, Scancode.LeftShift] },
        { TurnKey.Fire, [Keys.Space], [Scancode.Space] },
        { TurnKey.Direction, [Keys.I], [Scancode.I] },
        { TurnKey.GuidanceH, [Keys.H], [Scancode.H] },
        { TurnKey.GuidanceV, [Keys.V], [Scancode.V] },
    };

    /// <summary>Every key alone and with Shift gives the table it gave before there were settings.</summary>
    [Fact]
    public void With_the_original_keys_the_table_is_the_same_as_before()
    {
        foreach (var key in Enum.GetValues<Keys>())
        {
            foreach (var pressed in new Keys[][] { [key], [key, Keys.RightShift], [key, Keys.LeftControl] })
                Assert.Equal(DesktopInput.HeldScancodes(pressed), new HeldKeyTable().Held(pressed, KeyBindings.Original));
        }
    }

    /// <summary>The new key holds what the original one held; that one and its keypad key hold nothing; all others stay.</summary>
    [Theory]
    [MemberData(nameof(Actions))]
    public void A_new_key_takes_the_place_of_the_original_one(TurnKey action, Keys[] original, int[] codes)
    {
        var bindings = KeyBindings.Original.With(action, Keys.K)!;

        Assert.Equal(codes, Codes(bindings, Keys.K));
        Assert.All(original, key => Assert.Empty(Codes(bindings, key)));
        foreach (var key in Enum.GetValues<Keys>().Except(original).Where(k => k != Keys.K))
            Assert.Equal(DesktopInput.HeldScancodes([key]), new HeldKeyTable().Held([key], bindings));
    }

    /// <summary>While Ctrl is held the original keys count, all of them.</summary>
    [Theory]
    [InlineData(Keys.LeftControl, Scancode.Ctrl)]
    [InlineData(Keys.RightControl, Scancode.RightCtrl)]
    public void With_Ctrl_the_original_keys_count(Keys ctrl, int code)
    {
        var bindings = With((TurnKey.Fire, Keys.S), (TurnKey.TurretLeft, Keys.Q));
        Assert.Equal(new[] { code, KeyHelpKeyScreen.ScanS, Scancode.Space, Scancode.Left }.Order(),
            Codes(bindings, ctrl, Keys.S, Keys.Space, Keys.Left));
        Assert.Equal([Scancode.Left, Scancode.Space], Codes(bindings, Keys.S, Keys.Q).Order().Reverse());
    }

    /// <summary>Ctrl+S with S as the key to fire: letting go of Ctrl first must not fire.</summary>
    [Fact]
    public void A_letter_pressed_with_Ctrl_does_not_act_until_it_is_pressed_again()
    {
        var table = new HeldKeyTable();
        var bindings = With((TurnKey.Fire, Keys.S));
        Codes(table, bindings, Keys.LeftControl, Keys.S);
        Assert.Empty(Codes(table, bindings, Keys.S));
        Assert.Empty(Codes(table, bindings, Keys.S));
        Codes(table, bindings);
        Assert.Equal([Scancode.Space], Codes(table, bindings, Keys.S));
    }

    [Fact]
    public void Enter_always_fires()
    {
        var bindings = With((TurnKey.Fire, Keys.F));
        Assert.Equal([Scancode.Enter], Codes(bindings, Keys.Enter));
        Assert.False(KeyBindings.CanBeChosen(Keys.Enter));
    }

    [Fact]
    public void Shift_with_the_key_for_the_next_weapon_always_goes_back()
    {
        int[] back = [Scancode.Tab, Scancode.LeftShift];
        Assert.Equal(back, Codes(With((TurnKey.NextWeapon, Keys.B)), Keys.LeftShift, Keys.B));
        Assert.Equal(back, Codes(With((TurnKey.PreviousWeapon, Keys.Q)), Keys.LeftShift, Keys.Tab));
        Assert.Equal(back, Codes(With((TurnKey.PreviousWeapon, Keys.Q)), Keys.Q));
        Assert.Equal([Scancode.Tab], Codes(With((TurnKey.PreviousWeapon, Keys.Q)), Keys.Tab));
        // With the next weapon on another key Tab is free, with Shift too, and can be chosen again.
        Assert.Equal([Scancode.LeftShift], Codes(With((TurnKey.NextWeapon, Keys.B)), Keys.LeftShift, Keys.Tab));
        Assert.Equal(back, Codes(With((TurnKey.NextWeapon, Keys.B), (TurnKey.PreviousWeapon, Keys.Tab)), Keys.Tab));
        Assert.Equal([Scancode.Space], Codes(With((TurnKey.NextWeapon, Keys.B), (TurnKey.Fire, Keys.Tab)), Keys.Tab));
    }

    [Theory]
    [InlineData(Keys.Escape)]
    [InlineData(Keys.Enter)]
    [InlineData(Keys.LeftControl)]
    [InlineData(Keys.RightControl)]
    [InlineData(Keys.LeftAlt)]
    [InlineData(Keys.RightAlt)]
    [InlineData(Keys.LeftShift)]
    [InlineData(Keys.RightShift)]
    [InlineData(Keys.F1)]
    [InlineData(Keys.F12)]
    [InlineData(Keys.D0)]
    [InlineData(Keys.D9)]
    [InlineData(Keys.Y)]
    [InlineData(Keys.N)]
    [InlineData(Keys.CapsLock)]
    [InlineData(Keys.LeftWindows)]
    public void Keys_with_a_meaning_of_their_own_cannot_be_chosen(Keys key)
    {
        Assert.False(KeyBindings.CanBeChosen(key));
        Assert.Throws<FormatException>(() => With((TurnKey.Fire, key)));
    }

    [Fact]
    public void Names_are_short_ASCII_and_differ()
    {
        var names = Enum.GetValues<Keys>().Distinct().Where(KeyBindings.CanBeChosen)
            .Select(k => With((TurnKey.PreviousWeapon, Keys.Q)).With(TurnKey.PreviousWeapon, k) ?? With((TurnKey.NextWeapon, Keys.A)))
            .SelectMany(b => b.Names.Values).ToList();
        Assert.All(names, n => Assert.InRange(n.Length, 1, TurnKeys.MaxNameLength));
        Assert.All(names, n => Assert.All(n, c => Assert.InRange(c, ' ', '~')));
        var all = Enum.GetValues<Keys>().Distinct().Where(k => KeyBindings.CanBeChosen(k) && KeyBindings.Original.ActionOf(k) is null)
            .Select(k => With((TurnKey.Fire, k)).Names[TurnKey.Fire]).ToList();
        Assert.True(all.Count > 40);
        Assert.Equal(all.Count, all.Distinct().Count());
    }

    [Fact]
    public void A_key_in_use_is_refused()
    {
        var bindings = KeyBindings.Original;
        Assert.Null(bindings.With(TurnKey.Fire, Keys.Left));
        Assert.Null(bindings.With(TurnKey.Fire, Keys.NumPad4));
        Assert.Null(bindings.With(TurnKey.Fire, Keys.Tab));
        bindings = bindings.With(TurnKey.TurretLeft, Keys.A)!;
        Assert.Null(bindings.With(TurnKey.Fire, Keys.A));
        // The original keys of the turret are free now.
        bindings = bindings.With(TurnKey.Fire, Keys.NumPad4)!;
        Assert.Equal([Scancode.Space], Codes(bindings, Keys.NumPad4));
        // The turret may have its first key back; the keypad key stays with the shot.
        bindings = bindings.With(TurnKey.TurretLeft, Keys.Left)!;
        Assert.Equal([(TurnKey.Fire, Keys.NumPad4)], bindings.Changed);
        Assert.Equal([Scancode.Space], Codes(bindings, Keys.NumPad4));
        Assert.Equal([Scancode.Left], Codes(bindings, Keys.Left));
        Assert.Equal(bindings.Changed, KeyBindings.Of(bindings.Changed).Changed);
    }

    [Fact]
    public void The_original_key_brings_the_original_back()
    {
        Assert.True(With((TurnKey.TurretLeft, Keys.A)).With(TurnKey.TurretLeft, Keys.Left)!.IsOriginal);
        Assert.True(With((TurnKey.Fire, Keys.F)).With(TurnKey.Fire, Keys.Space)!.IsOriginal);
        // Tab for the previous weapon means Shift+Tab as long as Tab is the next weapon.
        Assert.True(With((TurnKey.PreviousWeapon, Keys.Q)).With(TurnKey.PreviousWeapon, Keys.Tab)!.IsOriginal);
        // One key each: the keypad key alone.
        var pad = KeyBindings.Original.With(TurnKey.TurretLeft, Keys.NumPad4)!;
        Assert.Empty(Codes(pad, Keys.Left));
        Assert.Equal([Scancode.Left], Codes(pad, Keys.NumPad4));
    }
}
