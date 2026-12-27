using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The button "Settings" of the main menu, which only the remake has (decision R9-D2 = B). Comparisons with the original take
/// it out: its rectangle gets the background of the menu back, everything else stays as drawn.
/// </summary>
internal static class SettingsButton
{
    /// <summary>The button with its bevel of two pixels.</summary>
    public const int Left = MenuScreen.SettingsLeft - 2, Top = MenuScreen.SettingsTop - 2,
        Right = MenuScreen.SettingsRight + 2, Bottom = MenuScreen.SettingsBottom + 2;

    public static byte[] Without(byte[] pixels, MenuScreen menu)
    {
        byte[] rest = [.. pixels];
        for (var y = Top; y <= Bottom; y++)
            menu.Saved.Pixels.AsSpan(y * 320 + Left, Right - Left + 1).CopyTo(rest.AsSpan(y * 320 + Left));
        return rest;
    }

    /// <summary>The same for what <paramref name="screen"/> has drawn; screens that do not show the menu stay as they are.</summary>
    public static void TakeOut(Surface drawn, IScreen screen)
    {
        var menu = screen as MenuScreen ?? (screen as OptionsScreen)?.Menu ?? (screen as SoundOptionsScreen)?.Menu;
        if (menu is not null)
            Without(drawn.Pixels, menu).CopyTo(drawn.Pixels, 0);
    }
}
