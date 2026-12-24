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

    /// <summary>Size of the window without settings; also the size asked for in full screen.</summary>
    private const int DefaultWidth = Surface.OriginalWidth * DefaultScale;

    private const int DefaultHeight = Surface.OriginalHeight * DefaultScale * Presentation.AspectNumerator
                                      / Presentation.AspectDenominator;

    private readonly GraphicsDeviceManager _graphics;
    private readonly Surface _surface = new();
    private readonly Surface _textSurface = new(BossScreen.Width, BossScreen.Height);
    private readonly uint[] _rgba;
    private readonly uint[] _textRgba;
    private SpriteBatch? _batch;
    private Texture2D? _texture;
    private Texture2D? _textTexture;
    private KeyboardState _previousKeys;
    private readonly List<ushort> _typed = [];
    private bool _aspectCorrection = true;

    /// <summary>Size, position, full screen and 4:3 correction from one run to the next (E1); no input of the game.</summary>
    private readonly WindowMemory _memory;

    /// <summary>The first update is still to come; it brings the state that needs a visible window.</summary>
    private bool _starting = true;

    /// <summary>Updates until a window just placed is taken as settled (<see cref="FollowWindow"/>).</summary>
    private const int SettleUpdates = 10;

    private int _settling = SettleUpdates;

    /// <summary>
    /// The program run without MonoGame types: start check of the original files, the screens (<see cref="GameFlow"/>) with
    /// their recording, or a replay.
    /// </summary>
    private readonly ProgramRun _run;

    /// <summary>Tone output of the program run (docs/analyse/ton.md); created with the main menu.</summary>
    private SpeakerOutput? _speaker;

    /// <summary>
    /// The end result of the last battle (O3[1], <see cref="ScoreResults"/>), printed when the program ends like the original
    /// in text mode; here on the console.
    /// </summary>
    public IReadOnlyList<TextLine> Results => _run.Flow?.Results ?? [];

    public DesktopGame(ProgramOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _rgba = new uint[_surface.Width * _surface.Height];
        _textRgba = new uint[_textSurface.Width * _textSurface.Height];
        _graphics = new GraphicsDeviceManager(this)
        {
            PreferredBackBufferWidth = DefaultWidth,
            PreferredBackBufferHeight = DefaultHeight,
        };
        IsMouseVisible = true;
        Window.AllowUserResizing = true;
        // Start check of the original files (R7-D3 = A): without matching files a message replaces the game.
        // The saved games lie in the folder of the original files (GameFlow.CreateMenu, docs/analyse/speichern.md SP13).
        _run = new ProgramRun(new ProgramInputs
        {
            Locate = () => GameData.Locate(),
            Clock = () => DateTime.Now,
            HeldScancodes = HeldScancodes,
            Drive = GameFlow.CurrentDrive(),
            CreateOutput = () => _speaker ??= new SpeakerOutput(),
            Speaker = () => _speaker,
            ResetElapsedTime = ResetElapsedTime,
            Errors = Console.Error,
            RecordingFolder = RecordingFiles.DefaultFolder(),
            Replay = options.Replay,
        });
        _memory = new WindowMemory(RecordingFiles.DefaultFolder(), _run.IsReplay, Console.Error);
        Window.Title = _run.IsReplay
            ? $"{StartCheck.WindowTitle} - REPLAY {Path.GetFileName(options.Replay)}"
            : StartCheck.WindowTitle;
        // Printable characters come from the text input (keyboard layout and Shift applied: "?", punctuation, letters).
        Window.TextInput += (_, e) =>
        {
            var word = BiosKey.FromTypedCharacter(e.Character);
            if (word != 0)
                _typed.Add(word);
        };
    }

    /// <summary>The window exists here but is not shown yet: size and position from the settings.</summary>
    protected override void Initialize()
    {
        base.Initialize();
        var settings = _memory.Load(SdlWindow.Displays(), SdlWindow.TitleBar(Window.Handle));
        _aspectCorrection = settings.AspectCorrection;
        if (settings.Window is not { } window)
            return;
        Prefer(window.Width, window.Height);
        _graphics.ApplyChanges();
        Window.Position = new Point(window.X, window.Y);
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
        if (_starting)
            RestoreState();
        else
            FollowWindow();
        if (Pressed(keys, Keys.F11))
            ToggleFullScreen();
        if (Pressed(keys, Keys.F12))
            _aspectCorrection = !_aspectCorrection;
        _memory.Switch(_graphics.IsFullScreen, _aspectCorrection);

        _run.Update(gameTime.ElapsedGameTime, ReadInput(keys));
        if (!_run.IsRunning)
        {
            // Without matching original files the program ends with exit code 1 after the message.
            Environment.ExitCode = _run.ExitCode;
            Exit();
        }
        _previousKeys = keys;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        _run.Picture();

        // The boss screen is the text mode 80 x 25 (640 x 400), every other screen mode 13h (320 x 200).
        var text = _run.TextMode;
        var surface = text ? _textSurface : _surface;
        var rgba = text ? _textRgba : _rgba;
        var texture = text ? _textTexture! : _texture!;
        _run.Shown.Draw(surface);
        surface.CopyTo(rgba);
        if (_run.Replaying)
            ReplayScreen.Mark(rgba, surface.Width, surface.Height, _run.Flow!.DefaultFont.Font);
        texture.SetData(rgba);

        var view = GraphicsDevice.Viewport;
        var rect = Presentation.Fit(view.Width, view.Height, surface.Width, surface.Height, _aspectCorrection);
        GraphicsDevice.Clear(Color.Black);
        _batch!.Begin(samplerState: SamplerState.PointClamp);
        _batch.Draw(texture, new Rectangle(rect.X, rect.Y, rect.Width, rect.Height), Color.White);
        _batch.End();
        base.Draw(gameTime);
    }

    /// <summary>The program ends in order (its own end or the window closed); a crash does not come here.</summary>
    protected override void OnExiting(object sender, ExitingEventArgs args)
    {
        _run.WindowClosed();
        _memory.Save();
        base.OnExiting(sender, args);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _run.Dispose();
        base.Dispose(disposing);
    }

    private void Prefer(int width, int height)
    {
        _graphics.PreferredBackBufferWidth = width;
        _graphics.PreferredBackBufferHeight = height;
    }

    /// <summary>Full screen or maximized as remembered, in the first update and so the same way as with the keyboard.</summary>
    private void RestoreState()
    {
        _starting = false;
        if (_memory.Current.FullScreen)
            ToggleFullScreen();
        else if (_memory.Current.Maximized)
            SdlWindow.Maximize(Window.Handle);
    }

    /// <summary>
    /// Remembers the window as the player leaves it, once it has settled after being placed. X11 window managers put the
    /// frame instead of the client area at the position asked for (seen with openbox: the window came 20 lower with each run)
    /// until they have told the size of the frame; then the position is set a second time.
    /// </summary>
    private void FollowWindow()
    {
        if (_graphics.IsFullScreen)
            return;
        var (area, maximized, minimized) = SdlWindow.State(Window.Handle);
        if (_settling > 0)
        {
            if (--_settling == 0 && !maximized && !minimized && _memory.Current.Window is { } placed
                && (area.X, area.Y) != (placed.X, placed.Y))
                Window.Position = new Point(placed.X, placed.Y);
            return;
        }

        _memory.Follow(area, maximized, minimized, SdlWindow.Displays);
    }

    /// <summary>Full screen on or off; off brings back the window from before, also that of an earlier run.</summary>
    private void ToggleFullScreen()
    {
        if (!_graphics.IsFullScreen)
        {
            Prefer(DefaultWidth, DefaultHeight);
            _graphics.ToggleFullScreen();
            return;
        }

        _settling = SettleUpdates;
        var before = _memory.Current;
        if (before.Window is { } window)
            Prefer(window.Width, window.Height);
        _graphics.ToggleFullScreen();
        if (before.Window is { } place)
            Window.Position = new Point(place.X, place.Y);
        if (before.Maximized)
            SdlWindow.Maximize(Window.Handle);
    }

    /// <summary>The held-key table DS:452A from the keyboard now (<see cref="DesktopInput.HeldScancodes"/>).</summary>
    private static bool[] HeldScancodes() => DesktopInput.HeldScancodes(Keyboard.GetState().GetPressedKeys());

    /// <summary>The input of this update from the window state (<see cref="DesktopInput.Read"/>).</summary>
    private ScreenInput ReadInput(KeyboardState keys)
    {
        var mouse = Mouse.GetState();
        var view = GraphicsDevice.Viewport;
        var input = DesktopInput.Read(keys.GetPressedKeys(), _previousKeys.GetPressedKeys(), _typed, IsActive,
            mouse.LeftButton == ButtonState.Pressed, mouse.RightButton == ButtonState.Pressed, mouse.X, mouse.Y,
            view.Width, view.Height, _surface.Width, _surface.Height, _aspectCorrection);
        _typed.Clear();
        return input;
    }

    private bool Pressed(KeyboardState keys, Keys key) => keys.IsKeyDown(key) && _previousKeys.IsKeyUp(key);
}