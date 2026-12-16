using BombRedone.Core.Turn;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>
/// The translation of the window's keyboard and mouse into what the screens read (rest of #328): the BIOS key words and
/// flags of one update (<see cref="ScreenInput"/>) and the held-key table DS:452A. Everything comes in as values, so the
/// translation runs without a window (tests/BombRedone.Desktop.Tests); <see cref="DesktopGame"/> passes the MonoGame state.
/// </summary>
/// <remarks>Moved unchanged from <see cref="DesktopGame"/> (p3-runde-6); only the window state became parameters.</remarks>
public static class DesktopInput
{
    /// <summary>Keys the window keeps for itself (F11 full screen, F12 4:3 correction).</summary>
    public static IReadOnlyList<Keys> WindowKeys { get; } = [Keys.F11, Keys.F12];

    /// <summary>Keys that put nothing into the BIOS keyboard buffer when pressed alone.</summary>
    public static IReadOnlyList<Keys> ModifierKeys { get; } =
    [
        Keys.LeftShift, Keys.RightShift, Keys.LeftControl, Keys.RightControl, Keys.LeftAlt, Keys.RightAlt,
        Keys.LeftWindows, Keys.RightWindows, Keys.CapsLock, Keys.NumLock, Keys.Scroll,
    ];

    /// <summary>
    /// The input of one update.
    /// </summary>
    /// <param name="pressed">Keys down now, in the order the keyboard state lists them.</param>
    /// <param name="previous">Keys down at the previous update.</param>
    /// <param name="typed">BIOS key words of the characters typed since the previous update (text input of the window).</param>
    /// <param name="active">The window has the focus (mouse buttons count only then).</param>
    /// <param name="leftButton">Left mouse button down.</param>
    /// <param name="rightButton">Right mouse button down.</param>
    /// <param name="mouseX">Mouse position in the window (pixels of the back buffer).</param>
    /// <param name="mouseY">See <paramref name="mouseX"/>.</param>
    /// <param name="windowWidth">Size of the window's viewport.</param>
    /// <param name="windowHeight">See <paramref name="windowWidth"/>.</param>
    /// <param name="surfaceWidth">Size of the picture the screens draw (320 × 200).</param>
    /// <param name="surfaceHeight">See <paramref name="surfaceWidth"/>.</param>
    /// <param name="aspectCorrection">The 4:3 correction is on (<see cref="Presentation.Fit"/>).</param>
    public static ScreenInput Read(IReadOnlyCollection<Keys> pressed, IReadOnlyCollection<Keys> previous,
        IReadOnlyList<ushort> typed, bool active, bool leftButton, bool rightButton, int mouseX, int mouseY,
        int windowWidth, int windowHeight, int surfaceWidth, int surfaceHeight, bool aspectCorrection)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        ArgumentNullException.ThrowIfNull(previous);
        ArgumentNullException.ThrowIfNull(typed);
        var newKeys = pressed
            .Where(k => !previous.Contains(k) && !WindowKeys.Contains(k) && !ModifierKeys.Contains(k))
            .ToList();
        var keyPressed = newKeys.Count > 0;
        var bothShifts = pressed.Contains(Keys.LeftShift) && pressed.Contains(Keys.RightShift);
        var buttons = MouseButtons.None;
        if (active && leftButton)
            buttons |= MouseButtons.Left;
        if (active && rightButton)
            buttons |= MouseButtons.Right;
        // [APPROX] Mouse driver coordinates from the window position: horizontal 0..639, vertical 0..199.
        var rect = Presentation.Fit(windowWidth, windowHeight, surfaceWidth, surfaceHeight, aspectCorrection);
        var x = rect.Width > 0 ? Math.Clamp((mouseX - rect.X) * 640 / rect.Width, 0, 639) : 0;
        var y = rect.Height > 0 ? Math.Clamp((mouseY - rect.Y) * 200 / rect.Height, 0, 199) : 0;
        // [APPROX] Keys without a character first, then the typed characters of this frame; the order between the two
        // within one frame is not known (the BIOS buffer would hold them in typing order).
        var words = newKeys.Select(ToBiosKey).Where(k => k != 0).Concat(typed).ToList();
        return new ScreenInput(keyPressed || words.Count > 0, bothShifts, buttons)
        {
            Keys = words,
            MouseX = x,
            MouseY = y,
        };
    }

    /// <summary>
    /// The held-key table DS:452A of the keyboard handler U0C48:0008 from the keys down (scancodes, E0 keys + 100h).
    /// [APPROX] The window layer does not tell the keypad Enter from Enter. MonoGame maps SDL key codes, not scancodes
    /// (KeyboardUtil: SDLK_KP_0 → NumPad0, SDLK_KP_PERIOD → Decimal, SDLK_INSERT/SDLK_DELETE → Insert/Delete; read by
    /// reflection, docs/analyse/zug.md section 7, #160). Whether SDL reports the keypad keys with NumLock off as SDLK_KP_* or
    /// as SDLK_INSERT/SDLK_DELETE is up to SDL: in the latter case the cheat key (keypad Ins + Del, 52h/53h) does not work,
    /// like the grey keys in the original. Mass Kill (Ctrl+M, then Y or N; UC02:0349, U431:0A6F) reads the letters by key
    /// code as well: on a German layout Y is the key labelled Y, where the original's scancode 15h is the one labelled Z.
    /// </summary>
    public static bool[] HeldScancodes(IEnumerable<Keys> pressed)
    {
        ArgumentNullException.ThrowIfNull(pressed);
        var held = new bool[Scancode.Count];
        foreach (var key in pressed)
        {
            var code = ToScancode(key);
            if (code > 0)
                held[code] = true;
        }

        return held;
    }

    /// <summary>Scancode of <paramref name="key"/> in the held-key table (E0 keys + 100h); 0 for keys the game does not read.</summary>
    public static int ToScancode(Keys key) => key switch
    {
        Keys.Escape => Scancode.Esc,
        >= Keys.D1 and <= Keys.D9 => Scancode.Digit1 + (key - Keys.D1),
        Keys.D0 => Scancode.Digit0,
        Keys.Tab => Scancode.Tab,
        Keys.W => Scancode.W,
        Keys.I => Scancode.I,
        Keys.Enter => Scancode.Enter,
        Keys.LeftControl => Scancode.Ctrl,
        Keys.RightControl => Scancode.RightCtrl,
        Keys.M => Scancode.M,
        Keys.Q => KeyHelpKeyScreen.ScanQ,
        Keys.S => KeyHelpKeyScreen.ScanS,
        Keys.P => KeyHelpKeyScreen.ScanP,
        Keys.R => KeyHelpKeyScreen.ScanR,
        Keys.Y => Scancode.Y,
        Keys.N => Scancode.N,
        Keys.D => Scancode.D,
        Keys.G => Scancode.G,
        Keys.H => Scancode.H,
        Keys.LeftShift => Scancode.LeftShift,
        Keys.C => Scancode.C,
        Keys.V => Scancode.V,
        Keys.RightShift => Scancode.RightShift,
        Keys.LeftAlt => Scancode.Alt,
        Keys.RightAlt => Scancode.RightAlt,
        Keys.Space => Scancode.Space,
        Keys.NumPad8 => Scancode.PadUp,
        Keys.NumPad9 => Scancode.PadPageUp,
        Keys.NumPad4 => Scancode.PadLeft,
        Keys.NumPad6 => Scancode.PadRight,
        Keys.NumPad2 => Scancode.PadDown,
        Keys.NumPad3 => Scancode.PadPageDown,
        Keys.NumPad0 => Scancode.PadInsert,
        Keys.Decimal => Scancode.PadDelete,
        Keys.Up => Scancode.Up,
        Keys.PageUp => Scancode.PageUp,
        Keys.Left => Scancode.Left,
        Keys.Right => Scancode.Right,
        Keys.Down => Scancode.Down,
        Keys.PageDown => Scancode.PageDown,
        Keys.Insert => Scancode.Insert,
        Keys.Delete => Scancode.Delete,
        _ => 0,
    };

    /// <summary>
    /// BIOS key word of a key without a printable character, as far as the screens use it; 0 for other keys (printable
    /// characters arrive through the text input of the window, <see cref="BiosKey.FromTypedCharacter"/>).
    /// </summary>
    public static ushort ToBiosKey(Keys key) => key switch
    {
        Keys.Escape => BiosKey.Escape,
        Keys.Enter => BiosKey.Enter,
        Keys.Space => BiosKey.Space,
        Keys.Up => BiosKey.Up,
        Keys.Down => BiosKey.Down,
        Keys.Left => BiosKey.Left,
        Keys.Right => BiosKey.Right,
        Keys.Back => 0x0E08,
        Keys.Home => 0x4700,
        Keys.End => 0x4F00,
        Keys.Delete => 0x5300,
        Keys.F1 => KeyHelpKeyScreen.F1,
        Keys.F3 => KeyHelpKeyScreen.F3,
        Keys.F4 => KeyHelpKeyScreen.F4,
        Keys.F10 => BossKeyScreen.F10,
        _ => 0,
    };
}
