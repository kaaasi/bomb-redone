using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// One program run of <see cref="GameFlow"/> without a window: the screens get time and simulated input as the window
/// would give them, the saved games go to <paramref name="folder"/>, messages to <see cref="Errors"/>.
/// </summary>
internal sealed class FlowRun
{
    /// <summary>Time of one update (a frame of the window).</summary>
    public static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(55);

    /// <summary>The clock that seeds Random: fixed, so every run is the same.</summary>
    public static readonly DateTime Clock = new(2026, 12, 13, 12, 0, 0, DateTimeKind.Local);

    /// <param name="folder">Folder of the saved games.</param>
    /// <param name="withData">With the original files (<see cref="TestGameData"/>) or as on a system without them.</param>
    /// <param name="gameData">Another folder of original files instead of <see cref="TestGameData"/> (e.g. with a BOMB.CFG).</param>
    /// <param name="output">Another tone output instead of <see cref="Sound"/>.</param>
    public FlowRun(string folder, bool withData, Func<GameData>? gameData = null, ISoundOutput? output = null)
    {
        Flow = new GameFlow(withData ? gameData ?? TestGameData.Load : () => throw new DirectoryNotFoundException("No original files."),
            () => Clock, () => output ?? Sound, () => Held, _ => folder, 'C', Errors);
        Host = new ScreenHost(Flow.BossKey);
    }

    public GameFlow Flow { get; }

    public ScreenHost Host { get; }

    public StringWriter Errors { get; } = new();

    /// <summary>The held-key table the game reads (DS:452A); all keys up unless a test holds some.</summary>
    public bool[] Held { get; } = new bool[Scancode.Count];

    public SoundRecorder Sound { get; } = new();

    /// <summary>The screen of the game (the interrupted one while the boss screen shows).</summary>
    public IScreen Inner => Flow.BossKey.Inner;

    /// <summary>One update in which <paramref name="keys"/> are typed.</summary>
    public void Press(params ushort[] keys) => Host.Update(Frame, new ScreenInput(KeyPressed: true) { Keys = keys });

    /// <summary>Types <paramref name="text"/>, one character per update.</summary>
    public void Type(string text)
    {
        foreach (var c in text)
            Press(BiosKey.Char(c));
    }

    /// <summary>One update without input.</summary>
    public void Wait() => Host.Update(Frame, ScreenInput.None);

    /// <summary>
    /// Updates without input (or with a key press that types no key word, to skip the title) until the game shows a
    /// <typeparamref name="T"/>; fails if the program ends first or it takes more than <paramref name="frames"/> updates.
    /// </summary>
    public T Until<T>(bool pressing = false, int frames = 1000) where T : IScreen
    {
        for (var i = 0; i < frames; i++)
        {
            Assert.True(Host.IsRunning, $"The program ended while waiting for {typeof(T).Name}. Errors: {Errors}");
            if (Flow.BossKey.Boss is null && Inner is T screen)
                return screen;
            Host.Update(Frame, pressing ? new ScreenInput(KeyPressed: true) : ScreenInput.None);
        }

        Assert.Fail($"No {typeof(T).Name} after {frames} updates; the game shows {Inner.GetType().Name}.");
        return default!;
    }

    /// <summary>Title skipped, main menu, "L": the load dialog.</summary>
    public LoadDialog OpenLoadDialog()
    {
        Until<MenuScreen>(pressing: true);
        Press(BiosKey.Char('l'));
        return Until<LoadDialog>();
    }

    /// <summary>Chooses <paramref name="name"/> in the load dialog and returns the status screen of the loaded game.</summary>
    public ScoreScreen Load(string name)
    {
        var dialog = OpenLoadDialog();
        var index = dialog.Names.ToList().IndexOf(name);
        Assert.True(index >= 0, $"{name} is not offered: {string.Join(", ", dialog.Names)}");
        for (var i = 0; i < index; i++)
            Press(BiosKey.Right);
        Press(BiosKey.Enter);
        return Until<ScoreScreen>();
    }

    /// <summary>
    /// Leaves every shop with "Done" (Esc for the keyboard, a click on the button for the mouse) until the round shows.
    /// </summary>
    public PlayfieldRoundScreen UntilRound(int frames = 1000)
    {
        for (var i = 0; i < frames; i++)
        {
            Assert.True(Host.IsRunning, $"The program ended before the round. Errors: {Errors}");
            switch (Inner)
            {
                case PlayfieldRoundScreen round:
                    return round;
                case ShopScreen:
                    Press(BiosKey.Escape);
                    Host.Update(Frame, new ScreenInput(Mouse: MouseButtons.Left)
                    {
                        MouseX = 2 * (ShopScreen.DoneLeft + 5), MouseY = ShopScreen.ButtonTop + 4,
                    });
                    Wait();
                    break;
                default:
                    Wait();
                    break;
            }
        }

        Assert.Fail($"No round after {frames} updates; the game shows {Inner.GetType().Name}.");
        return default!;
    }

    /// <summary>F10, then Esc on the boss screen.</summary>
    public void BossKeyAndEsc()
    {
        Press(BossKeyScreen.F10);
        Assert.NotNull(Flow.BossKey.Boss);
        Press(BiosKey.Escape);
    }
}
