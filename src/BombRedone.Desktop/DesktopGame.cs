using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace BombRedone.Desktop;

/// <summary>
/// Window of the game: feeds time and input to the current screen and shows its palette frame buffer scaled by whole
/// numbers. F11 toggles full screen, F12 toggles the 4:3 correction; these keys are not passed to the screens. F10 is the
/// boss key of the original (<see cref="BossKeyScreen"/>, decision B1 = A of the user, 11.12.2026: F10 as in the original,
/// the 4:3 correction moved from F10 to F12, a key the original does not use). Esc goes to the screens like any other key
/// (START, Random, Done, leaving dialogs); the window is closed with its close button (or Alt+F4) or when the screens end.
/// </summary>
public sealed class DesktopGame : Game
{
    private const int DefaultScale = 3;

    /// <summary>Keys the window keeps for itself.</summary>
    private static readonly Keys[] WindowKeys = [Keys.F11, Keys.F12];

    /// <summary>Keys that put nothing into the BIOS keyboard buffer when pressed alone.</summary>
    private static readonly Keys[] ModifierKeys =
    [
        Keys.LeftShift, Keys.RightShift, Keys.LeftControl, Keys.RightControl, Keys.LeftAlt, Keys.RightAlt,
        Keys.LeftWindows, Keys.RightWindows, Keys.CapsLock, Keys.NumLock, Keys.Scroll,
    ];

    private readonly GraphicsDeviceManager _graphics;
    private readonly Surface _surface = new();
    private readonly Surface _textSurface = new(BossScreen.Width, BossScreen.Height);
    private readonly uint[] _rgba;
    private readonly uint[] _textRgba;
    private readonly BossKeyScreen _bossKey;
    private readonly ScreenHost _screens;
    private SpriteBatch? _batch;
    private Texture2D? _texture;
    private Texture2D? _textTexture;
    private KeyboardState _previousKeys;
    private readonly List<ushort> _typed = [];
    private bool _aspectCorrection = true;

    /// <summary>The screens of the program run (title, menu, battles, saving, boss key) without MonoGame types.</summary>
    private readonly GameFlow _flow;

    /// <summary>Tone output of the program run (docs/analyse/ton.md); created with the main menu.</summary>
    private SpeakerOutput? _speaker;

    /// <summary>
    /// The end result of the last battle (O3[1], <see cref="ScoreResults"/>), printed when the program ends like the original
    /// in text mode; here on the console.
    /// </summary>
    public IReadOnlyList<TextLine> Results => _flow.Results;

    public DesktopGame()
    {
        _rgba = new uint[_surface.Width * _surface.Height];
        _textRgba = new uint[_textSurface.Width * _textSurface.Height];
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = _surface.Width * DefaultScale,
            PreferredBackBufferHeight = _surface.Height * DefaultScale * Presentation.AspectNumerator
                                        / Presentation.AspectDenominator,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        Window.Title = "Bomb Redone";
        // The saved games lie in the folder of the original files (GameFlow.CreateMenu, docs/analyse/speichern.md SP13).
        _flow = new GameFlow(() => GameData.Locate(), () => DateTime.Now, () => _speaker ??= new SpeakerOutput(), HeldScancodes,
            gameData => gameData.RootDirectory, GameFlow.CurrentDrive(), Console.Error);
        _bossKey = _flow.BossKey;
        _screens = new ScreenHost(_flow.KeyHelp);
        // Printable characters come from the text input (keyboard layout and Shift applied: "?", punctuation, letters).
        Window.TextInput += (_, e) =>
        {
            var word = BiosKey.FromTypedCharacter(e.Character);
            if (word != 0)
                _typed.Add(word);
        };
    }

    protected override void LoadContent()
    {
        _batch = new SpriteBatch(GraphicsDevice);
        _texture = new Texture2D(GraphicsDevice, _surface.Width, _surface.Height);
        _textTexture = new Texture2D(GraphicsDevice, _textSurface.Width, _textSurface.Height);
    }

    protected override void Update(GameTime gameTime)
    {
        var keys = Keyboard.GetState();
        if (Pressed(keys, Keys.F11))
            _graphics.ToggleFullScreen();
        if (Pressed(keys, Keys.F12))
            _aspectCorrection = !_aspectCorrection;

        _screens.Update(gameTime.ElapsedGameTime, ReadInput(keys));
        if (!_screens.IsRunning)
        {
            Environment.ExitCode = _flow.ExitCode;
            Exit();
        }
        _previousKeys = keys;
        _speaker?.Pump();
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        // The boss screen is the text mode 80 x 25 (640 x 400), every other screen mode 13h (320 x 200).
        var text = _bossKey.Boss is not null;
        var surface = text ? _textSurface : _surface;
        var rgba = text ? _textRgba : _rgba;
        var texture = text ? _textTexture! : _texture!;
        _screens.Draw(surface);
        surface.CopyTo(rgba);
        texture.SetData(rgba);

        var view = GraphicsDevice.Viewport;
        var rect = Presentation.Fit(view.Width, view.Height, surface.Width, surface.Height, _aspectCorrection);
        GraphicsDevice.Clear(Color.Black);
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(texture, new Rectangle(rect.X, rect.Y, rect.Width, rect.Height), Color.White);
        _batch.End();
        base.Draw(gameTime);
    }


    /// <summary>
    /// The held-key table DS:452A of the keyboard handler U0C48:0008 from the keyboard state (scancodes, E0 keys + 100h).
    /// [APPROX] The window layer does not tell the keypad Enter from Enter. MonoGame maps SDL key codes, not scancodes
    /// (KeyboardUtil: SDLK_KP_0 → NumPad0, SDLK_KP_PERIOD → Decimal, SDLK_INSERT/SDLK_DELETE → Insert/Delete; read by
    /// reflection, docs/analyse/zug.md section 7, #160). Whether SDL reports the keypad keys with NumLock off as SDLK_KP_* or
    /// as SDLK_INSERT/SDLK_DELETE is up to SDL: in the latter case the cheat key (keypad Ins + Del, 52h/53h) does not work,
    /// like the grey keys in the original. Mass Kill (Ctrl+M, then Y or N; UC02:0349, U431:0A6F) reads the letters by key
    /// code as well: on a German layout Y is the key labelled Y, where the original's scancode 15h is the one labelled Z.
    /// </summary>
    private static bool[] HeldScancodes()
    {
        var held = new bool[Scancode.Count];
        var state = Keyboard.GetState();
        foreach (var key in state.GetPressedKeys())
        {
            var code = ToScancode(key);
            if (code > 0)
                held[code] = true;
        }

        return held;
    }

    private static int ToScancode(Keys key) => key switch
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

    private ScreenInput ReadInput(KeyboardState keys)
    {
        var typed = keys.GetPressedKeys()
            .Where(k => _previousKeys.IsKeyUp(k) && !WindowKeys.Contains(k) && !ModifierKeys.Contains(k))
            .ToList();
        var keyPressed = typed.Count > 0;
        var bothShifts = keys.IsKeyDown(Keys.LeftShift) && keys.IsKeyDown(Keys.RightShift);
        var mouse = Mouse.GetState();
        var buttons = MouseButtons.None;
        if (IsActive && mouse.LeftButton == ButtonState.Pressed)
            buttons |= MouseButtons.Left;
        if (IsActive && mouse.RightButton == ButtonState.Pressed)
            buttons |= MouseButtons.Right;
        // [APPROX] Mouse driver coordinates from the window position: horizontal 0..639, vertical 0..199.
        var view = GraphicsDevice.Viewport;
        var rect = Presentation.Fit(view.Width, view.Height, _surface.Width, _surface.Height, _aspectCorrection);
        var mouseX = rect.Width > 0 ? Math.Clamp((mouse.X - rect.X) * 640 / rect.Width, 0, 639) : 0;
        var mouseY = rect.Height > 0 ? Math.Clamp((mouse.Y - rect.Y) * 200 / rect.Height, 0, 199) : 0;
        // [APPROX] Keys without a character first, then the typed characters of this frame; the order between the two
        // within one frame is not known (the BIOS buffer would hold them in typing order).
        var words = typed.Select(ToBiosKey).Where(k => k != 0).Concat(_typed).ToList();
        _typed.Clear();
        return new ScreenInput(keyPressed || words.Count > 0, bothShifts, buttons)
        {
            Keys = words,
            MouseX = mouseX,
            MouseY = mouseY,
        };
    }

    /// <summary>
    /// BIOS key word of a key without a printable character, as far as the screens use it; 0 for other keys (printable
    /// characters arrive through <see cref="GameWindow.TextInput"/>, <see cref="BiosKey.FromTypedCharacter"/>).
    /// </summary>
    private static ushort ToBiosKey(Keys key) => key switch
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
        Keys.F10 => BossKeyScreen.F10,
        _ => 0,
    };

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _previousKeys.IsKeyUp(key);
}