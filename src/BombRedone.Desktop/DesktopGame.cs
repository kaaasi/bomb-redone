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

    private readonly GraphicsDeviceManager _graphics;
    private readonly Surface _surface = new();
    private readonly Surface _textSurface = new(BossScreen.Width, BossScreen.Height);
    private readonly uint[] _rgba;
    private readonly uint[] _textRgba;
    private readonly BossKeyScreen? _bossKey;
    private readonly ScreenHost _screens;
    private SpriteBatch? _batch;
    private Texture2D? _texture;
    private Texture2D? _textTexture;
    private KeyboardState _previousKeys;
    private readonly List<ushort> _typed = [];
    private bool _aspectCorrection = true;

    /// <summary>
    /// The screens of the program run (title, menu, battles, saving, boss key) without MonoGame types; null if the start
    /// check of the original files failed (<see cref="StartCheck"/>).
    /// </summary>
    private readonly GameFlow? _flow;

    /// <summary>Tone output of the program run (docs/analyse/ton.md); created with the main menu.</summary>
    private SpeakerOutput? _speaker;

    /// <summary>
    /// The end result of the last battle (O3[1], <see cref="ScoreResults"/>), printed when the program ends like the original
    /// in text mode; here on the console.
    /// </summary>
    public IReadOnlyList<TextLine> Results => _flow?.Results ?? [];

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
        Window.Title = StartCheck.WindowTitle;
        // Start check of the original files (R7-D3 = A): without matching files a message replaces the game.
        // The saved games lie in the folder of the original files (GameFlow.CreateMenu, docs/analyse/speichern.md SP13).
        var (flow, first) = StartCheck.Create(() => GameData.Locate(), gameData => new GameFlow(() => gameData,
            () => DateTime.Now, () => _speaker ??= new SpeakerOutput(), HeldScancodes, data => data.RootDirectory,
            GameFlow.CurrentDrive(), Console.Error), Console.Error);
        _flow = flow;
        _bossKey = flow?.BossKey;
        _screens = new ScreenHost(first);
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

        // The sound stands while the game does (below, Draw).
        if (_flow is { Frozen: false })
            _speaker?.Advance(gameTime.ElapsedGameTime);
        var playingBack = _flow?.PlaybackPosition is not null;
        _screens.Update(gameTime.ElapsedGameTime, ReadInput(keys));
        // Core computes a shot within this update. That time is not time of the pictures: without the reset the loop would
        // catch it up with updates and skip the first pictures of the flight (#411).
        if (!playingBack && _flow?.PlaybackPosition is not null)
            ResetElapsedTime();
        if (!_screens.IsRunning)
        {
            // Without matching original files the program ends with exit code 1 after the message.
            Environment.ExitCode = _flow?.ExitCode ?? 1;
            Exit();
        }
        _previousKeys = keys;
        base.Update(gameTime);
    }

    protected override void Draw(GameTime gameTime)
    {
        // Here, not in Update: after a hang several updates run before one picture, the sound follows the picture.
        // [APPROX] Samples of a shot Core has already computed (SpeakerOutput, A111) wait while the game stands still
        // (boss screen, overview, query, status window; the original stops with NoSound there): they would belong to
        // the flight after the return. Only the buffers already handed to the device play on (SampleQueue.PlaybackLeadMs).
        if (_flow is { Frozen: false })
            _speaker?.Pump(_flow.PlaybackPosition);

        // The boss screen is the text mode 80 x 25 (640 x 400), every other screen mode 13h (320 x 200).
        var text = _bossKey?.Boss is not null;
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