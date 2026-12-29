using System.Runtime.CompilerServices;
using BombRedone.Tests.Support;
using BombRedone.UI;
using BombRedone.UI.Screens;
using Microsoft.Xna.Framework;

namespace BombRedone.Desktop.Tests;

/// <summary>Size, position, full screen and 4:3 correction of the window from one run to the next (E1), without a window.</summary>
public sealed class WindowSettingsTests : IDisposable
{
    private const int TitleBar = 31;

    private static readonly DisplayArea Main = Display(0, 0, 1920, 1080);
    private static readonly DisplayArea Second = Display(1920, 0, 2560, 1440);
    private static readonly DesktopArea OnMain = new(200, 150, 1000, 700);
    private static readonly DesktopArea OnSecond = new(2500, 300, 1600, 1000);

    private readonly string _root = Directory.CreateTempSubdirectory("bomb-window-").FullName;
    private readonly StringWriter _errors = new();

    private string Own => Path.Combine(_root, UserData.FolderName);

    private string SettingsFile => Path.Combine(Own, WindowMemory.FileName);

    public void Dispose() => Directory.Delete(_root, recursive: true);

    /// <summary>A display with a task bar of 48 at the bottom.</summary>
    private static DisplayArea Display(int x, int y, int width, int height) =>
        new(new DesktopArea(x, y, width, height), new DesktopArea(x, y, width, height - 48));

    private WindowMemory Memory(bool replay = false) => new(Own, replay, _errors);

    private void Put(string text)
    {
        Directory.CreateDirectory(Own);
        File.WriteAllText(SettingsFile, text);
    }

    /// <summary>A run that leaves the window at <paramref name="area"/>.</summary>
    private void Run(DesktopArea area, bool maximized = false, bool fullScreen = false, bool aspect = true,
        params DisplayArea[] displays)
    {
        var memory = Memory();
        memory.Load(displays, TitleBar);
        memory.Follow(area, false, false, () => displays);
        memory.Follow(area, maximized, false, () => displays);
        memory.Switch(fullScreen, aspect);
        memory.Save();
        Assert.Equal("", _errors.ToString());
    }

    private void AssertDefault(params DisplayArea[] displays)
    {
        var settings = Memory().Load(displays, TitleBar);
        Assert.Same(WindowSettings.Default, settings);
        Assert.Null(settings.Window);
        Assert.False(settings.FullScreen);
        Assert.False(settings.Maximized);
        Assert.True(settings.AspectCorrection);
    }

    [Theory]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    [InlineData(true, false, false)]
    [InlineData(true, true, true)]
    public void The_next_run_gets_what_the_last_one_left(bool maximized, bool fullScreen, bool aspect)
    {
        Run(OnSecond, maximized, fullScreen, aspect, Main, Second);

        var settings = Memory().Load([Main, Second], TitleBar);

        Assert.Equal(OnSecond, settings.Window);
        Assert.Equal([Second.Bounds], settings.Displays);
        Assert.Equal((maximized, fullScreen, aspect),
            (settings.Maximized, settings.FullScreen, settings.AspectCorrection));
        Assert.Equal([SettingsFile], Directory.GetFiles(Own));
    }

    [Fact]
    public void Without_a_file_the_default_applies_without_a_message()
    {
        AssertDefault(Main);
        Assert.Equal("", _errors.ToString());
        Assert.False(Directory.Exists(Own));
    }

    [Fact]
    public void Every_cut_off_file_gives_the_default()
    {
        Run(OnMain, fullScreen: true, aspect: false, displays: Main);
        var text = File.ReadAllText(SettingsFile);
        for (var length = 0; length < text.Length; length++)
        {
            File.WriteAllText(SettingsFile, text[..length]);
            AssertDefault(Main);
        }

        Assert.NotEqual("", _errors.ToString());
    }

    [Theory]
    [InlineData("\0\0\0\0")]
    [InlineData("null")]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("\"window\"")]
    public void A_damaged_file_gives_the_default(string text)
    {
        Put(text);
        AssertDefault(Main);
        Assert.StartsWith("Fenstereinstellungen nicht gelesen: ", _errors.ToString());
    }

    [Fact]
    public void Every_changed_byte_gives_settings_or_the_default()
    {
        Run(OnMain, displays: Main);
        var bytes = File.ReadAllBytes(SettingsFile);
        for (var i = 0; i < bytes.Length; i++)
        {
            foreach (var value in new byte[] { 0, (byte)'9', (byte)'-', (byte)'"', 0xFF })
            {
                var changed = (byte[])bytes.Clone();
                changed[i] = value;
                File.WriteAllBytes(SettingsFile, changed);
                var window = Memory().Load([Main], TitleBar).Window;
                Assert.True(window is null || WindowSettings.IsSensible(window.Value));
            }
        }
    }

    [Theory]
    [InlineData("\"width\": 1000", "\"width\": 0")]
    [InlineData("\"width\": 1000", "\"width\": -1000")]
    [InlineData("\"width\": 1000", "\"width\": 2147483647")]
    [InlineData("\"width\": 1000", "\"width\": 99999999999")]
    [InlineData("\"width\": 1000", "\"width\": 1.5")]
    [InlineData("\"width\": 1000", "\"width\": \"1000\"")]
    [InlineData("\"height\": 700", "\"height\": 10")]
    [InlineData("\"x\": 200", "\"x\": -2147483648")]
    [InlineData("\"y\": 150", "\"y\": 2147483647")]
    [InlineData("\"fullScreen\": true", "\"fullScreen\": 1")]
    [InlineData("\"version\": 1", "\"version\": 2")]
    public void Values_without_sense_give_the_default(string from, string to)
    {
        Run(OnMain, fullScreen: true, displays: Main);
        var text = File.ReadAllText(SettingsFile);
        Assert.Contains(from, text);
        Put(text.Replace(from, to));

        AssertDefault(Main);
    }

    [Fact]
    public void A_huge_file_is_not_read()
    {
        Run(OnMain, displays: Main);
        File.AppendAllText(SettingsFile, new string(' ', 100_000));
        AssertDefault(Main);
    }

    [Fact]
    public void A_missing_display_gives_the_default()
    {
        Run(OnSecond, fullScreen: true, aspect: false, displays: [Main, Second]);

        AssertDefault(Main);
        AssertDefault();
    }

    [Fact]
    public void A_smaller_display_gives_the_default_if_the_window_no_longer_fits()
    {
        Run(OnMain, displays: Main);

        AssertDefault(Display(0, 0, 1024, 768));
        Assert.Equal(OnMain, Memory().Load([Display(0, 0, 1280, 1024)], TitleBar).Window);
    }

    /// <summary>The changed display would hold the window, but only under its task bar.</summary>
    [Fact]
    public void A_window_that_only_the_task_bar_hits_does_not_fit()
    {
        var changed = Display(0, 0, 1920, 880);
        Run(OnMain, displays: Main);
        Assert.True(changed.Bounds.Contains(OnMain));

        AssertDefault(changed);
    }

    [Fact]
    public void A_window_over_two_displays_or_partly_outside_comes_back_only_on_the_same_displays()
    {
        var across = new DesktopArea(1500, 100, 1200, 800);
        Run(across, displays: [Main, Second]);
        Assert.Equal(across, Memory().Load([Second, Main], TitleBar).Window);
        AssertDefault(Main);

        var partly = new DesktopArea(1600, 500, 960, 720);
        Run(partly, displays: Main);
        Assert.Equal(partly, Memory().Load([Main], TitleBar).Window);
        AssertDefault(Display(0, 0, 1680, 1050));
    }

    [Theory]
    [InlineData(1900, 300)] // 20 of the title bar at the right edge
    [InlineData(-990, 300)]
    [InlineData(300, 1070)] // below the task bar
    [InlineData(300, -20)] // title bar above the display
    public void A_window_that_cannot_be_moved_with_the_mouse_gives_the_default(int x, int y)
    {
        Run(new DesktopArea(x, y, 1000, 700), displays: Main);

        AssertDefault(Main);
    }

    [Fact]
    public void Maximized_minimized_and_full_screen_keep_the_window_from_before()
    {
        var memory = Memory();
        memory.Load([Main], TitleBar);
        memory.Follow(OnMain, false, false, () => [Main]);
        memory.Follow(new DesktopArea(0, 31, 1920, 1001), true, false, () => throw new InvalidOperationException());
        Assert.Equal((OnMain, true), (memory.Current.Window!.Value, memory.Current.Maximized));

        // Minimized out of the maximized state: Windows reports -32000 and may drop the other flag.
        memory.Follow(new DesktopArea(-32000, -32000, 160, 28), false, true, () => throw new InvalidOperationException());
        Assert.Equal((OnMain, true), (memory.Current.Window!.Value, memory.Current.Maximized));

        // Full screen: the window does not follow, only the switch changes.
        memory.Switch(true, true);
        memory.Save();
        var next = Memory().Load([Main], TitleBar);
        Assert.Equal((OnMain, true, true), (next.Window!.Value, next.Maximized, next.FullScreen));
    }

    [Fact]
    public void A_window_too_small_keeps_the_last_sensible_size()
    {
        var memory = Memory();
        memory.Follow(OnMain, false, false, () => [Main]);
        memory.Follow(OnMain with { Height = 0 }, false, false, () => [Main]);

        Assert.Equal(OnMain, memory.Current.Window);
    }

    /// <summary>The same for a folder that is a file, and a settings file that is a folder.</summary>
    [Theory]
    [InlineData("folder is a file")]
    [InlineData("file is a folder")]
    public void Where_nothing_can_be_written_the_run_starts_and_ends(string what)
    {
        switch (what)
        {
            case "folder is a file":
                File.WriteAllText(Own, "");
                break;
            case "file is a folder":
                Directory.CreateDirectory(Path.Combine(SettingsFile, "x"));
                break;
        }

        var memory = Memory();
        Assert.Same(WindowSettings.Default, memory.Load([Main], TitleBar));
        memory.Follow(OnMain, false, false, () => [Main]);
        memory.Save();

        Assert.Contains("Fenstereinstellungen nicht gespeichert: ", _errors.ToString());
    }

    [Fact]
    public void A_file_in_use_or_protected_does_not_stop_the_run()
    {
        Run(OnMain, displays: Main);
        // The draft cannot be created: its name is taken by a folder.
        Directory.CreateDirectory($"{SettingsFile}.{Environment.ProcessId}.tmp");
        var before = File.ReadAllBytes(SettingsFile);
        var memory = Memory();
        memory.Load([Main], TitleBar);
        memory.Switch(true, false);
        memory.Save();

        Assert.StartsWith("Fenstereinstellungen nicht gespeichert: ", _errors.ToString());
        Assert.Equal(before, File.ReadAllBytes(SettingsFile));
    }

    /// <summary>
    /// A draft of a game ending at the same time is left alone, one left behind by a crash does not stay for ever.
    /// </summary>
    [Fact]
    public void Drafts_of_other_runs_are_not_touched_until_they_are_old()
    {
        Directory.CreateDirectory(Own);
        var other = SettingsFile + ".1.tmp";
        var old = SettingsFile + ".2.tmp";
        var foreign = Path.Combine(Own, "notes.tmp");
        foreach (var file in new[] { other, old, foreign })
            File.WriteAllText(file, "{ \"version\"");
        foreach (var file in new[] { old, foreign })
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddDays(-2));

        Run(OnMain, displays: Main);

        Assert.Equal(OnMain, Memory().Load([Main], TitleBar).Window);
        Assert.Equal(new[] { foreign, SettingsFile, other }.Order(StringComparer.Ordinal),
            Directory.GetFiles(Own).Order(StringComparer.Ordinal));
        Assert.Equal("{ \"version\"", File.ReadAllText(other));
    }

    [Fact]
    public void A_draft_that_cannot_take_the_place_is_deleted()
    {
        Directory.CreateDirectory(Path.Combine(SettingsFile, "x"));

        Memory().Save();

        Assert.StartsWith("Fenstereinstellungen nicht gespeichert: ", _errors.ToString());
        Assert.Empty(Directory.GetFiles(Own));
    }

    [Fact]
    public void A_replay_reads_the_settings_and_writes_nothing()
    {
        Memory(replay: true).Save();
        Assert.False(Directory.Exists(Own));

        Run(OnMain, displays: Main);
        var before = File.ReadAllBytes(SettingsFile);
        var replay = Memory(replay: true);
        Assert.Equal(OnMain, replay.Load([Main], TitleBar).Window);
        replay.Follow(OnSecond, true, false, () => [Main, Second]);
        replay.Switch(true, false);
        replay.Save();
        Assert.Equal(before, File.ReadAllBytes(SettingsFile));

        // Settings that do not count now stay too.
        Memory(replay: true).Load([], TitleBar);
        replay.Save();
        Assert.Equal(before, File.ReadAllBytes(SettingsFile));
    }

    [Fact]
    public void Clearing_the_recordings_keeps_the_settings()
    {
        Run(OnMain, displays: Main);
        for (var i = 0; i < RecordingFiles.Kept + 5; i++)
            RecordingTests.CreateRecording(Own, FlowRun.Clock.AddMinutes(i));

        Assert.Equal(RecordingFiles.Kept, Directory.GetFiles(Own, "*.bombrec").Length);
        Assert.Equal(OnMain, Memory().Load([Main], TitleBar).Window);
    }

    /// <summary>
    /// The settings are no input of the game: the same run gives the same recording byte by byte, whatever settings lie next
    /// to it, and its replay gives the same updates.
    /// </summary>
    [GameDataFact]
    public void Recording_and_replay_do_not_depend_on_the_settings()
    {
        string?[] settings =
        [
            null,
            "damaged",
            System.Text.Encoding.UTF8.GetString(new WindowSettings
            {
                Window = OnMain, Displays = [Main.Bounds], FullScreen = true, Maximized = true, AspectCorrection = false,
            }.ToJson()),
        ];
        List<(byte[] Recording, List<UpdateTrace> Trace)> runs = [];
        foreach (var text in settings)
        {
            using var rig = new ReplayRig(withData: true);
            var player = new RandomPlayer(3) { Computers = [2, 3] };
            var output = new UnsteadyOutput(1);
            List<UpdateTrace> played;
            var file = Path.Combine(rig.Recordings, WindowMemory.FileName);
            if (text is not null)
            {
                Directory.CreateDirectory(rig.Recordings);
                File.WriteAllText(file, text);
            }

            new WindowMemory(rig.Recordings, false, _errors).Load([Main], TitleBar);
            using (var run = rig.Start(output, player.Held))
            {
                played = rig.Play(run, player, output, 3_000);
                run.WindowClosed();
            }

            var recording = Assert.Single(Directory.GetFiles(rig.Recordings, "*.bombrec"));
            var before = rig.Snapshot();
            var memory = new WindowMemory(rig.Recordings, true, _errors);
            memory.Load([Main], TitleBar);
            var replayOutput = new UnsteadyOutput(2);
            using (var replay = rig.Start(replayOutput, replay: recording))
                Assert.Equal(played, rig.Replay(replay, replayOutput));
            memory.Save();
            Assert.Equal(before, rig.Snapshot());
            runs.Add((File.ReadAllBytes(recording), played));
        }

        Assert.All(runs, r => Assert.Equal(runs[0].Recording, r.Recording));
        Assert.All(runs, r => Assert.Equal(runs[0].Trace, r.Trace));
    }

    /// <summary>
    /// The recording has the mouse in the coordinates of the game, so a window of another size replays the same.
    /// </summary>
    [Fact]
    public void The_mouse_reaches_the_game_in_its_own_coordinates()
    {
        List<(int, int)> seen = [];
        foreach (var (width, height, aspect) in new[] { (960, 720, true), (1000, 700, false), (1920, 1080, true) })
        {
            var view = Presentation.Fit(width, height, 320, 200, aspect);
            var input = DesktopInput.Read([], [], [], true, false, false, view.X + view.Width / 2, view.Y + view.Height / 2,
                width, height, 320, 200, aspect);
            seen.Add((input.MouseX, input.MouseY));
        }

        Assert.Equal([(320, 100)], seen.Distinct());
    }

    private WindowControl Control(WindowMemory memory, FakeWindow window) => new(memory, window, 960, 720);

    private static void Updates(WindowControl control, int count = 2 * WindowControl.SettleUpdates)
    {
        for (var i = 0; i < count; i++)
            control.Update();
    }

    /// <summary>F11 there and back out of a maximized window (review of PR #459, P2-1), twice and after a new start.</summary>
    [Fact]
    public void Full_screen_and_back_leaves_a_maximized_window_maximized()
    {
        var memory = Memory();
        var window = new FakeWindow(OnMain, [Main]);
        var control = Control(memory, window);
        control.Start();
        Updates(control);
        window.Maximize();
        Updates(control);
        var remembered = memory.Current;
        Assert.Equal((OnMain, true), (remembered.Window!.Value, remembered.Maximized));

        for (var i = 0; i < 2; i++)
        {
            control.ToggleFullScreen();
            Updates(control);
            Assert.True(window.FullScreen);
            Assert.Same(remembered, memory.Current);
            control.ToggleFullScreen();
            for (var update = 0; update < 2 * WindowControl.SettleUpdates; update++)
            {
                control.Update();
                Assert.Same(remembered, memory.Current);
            }

            Assert.Equal((window.MaximizedArea, true, false), window.State());
        }

        memory.Switch(fullScreen: true, aspectCorrection: true);
        memory.Save();
        var nextMemory = Memory();
        var next = new FakeWindow(new DesktopArea(480, 180, 960, 720), [Main]);
        var nextControl = Control(nextMemory, next);
        nextControl.Start();
        Updates(nextControl);
        Assert.True(next.FullScreen);
        nextControl.ToggleFullScreen();
        Updates(nextControl);
        Assert.Equal((next.MaximizedArea, true, false), next.State());

        // The button "restore down" gives the window from before.
        next.Restore();
        Updates(nextControl);
        Assert.Equal((OnMain, false, false), next.State());
        Assert.Equal((OnMain, false), (nextMemory.Current.Window!.Value, nextMemory.Current.Maximized));
    }

    [Fact]
    public void Full_screen_and_back_leaves_a_plain_window_where_it_was()
    {
        var memory = Memory();
        var window = new FakeWindow(OnMain, [Main]);
        var control = Control(memory, window);
        control.Start();
        Updates(control);
        control.ToggleFullScreen();
        Updates(control);
        control.ToggleFullScreen();
        Updates(control);

        Assert.Equal((OnMain, false, false), window.State());
        Assert.Equal((OnMain, false), (memory.Current.Window!.Value, memory.Current.Maximized));
    }

    /// <summary>
    /// #500: whatever the window was at the start and however the player switches, the picture has the size the window really
    /// has. MonoGame alone gives it the size asked for and then follows the last event about the size, which may be missing
    /// or old.
    /// </summary>
    [Theory]
    [InlineData(false, false, SizeEvents.Late)]
    [InlineData(false, true, SizeEvents.Late)]
    [InlineData(true, false, SizeEvents.Late)]
    [InlineData(true, true, SizeEvents.Late)]
    [InlineData(false, false, SizeEvents.Missing)]
    [InlineData(false, true, SizeEvents.Missing)]
    [InlineData(true, false, SizeEvents.Missing)]
    [InlineData(true, true, SizeEvents.Missing)]
    [InlineData(false, false, SizeEvents.Old)]
    [InlineData(false, true, SizeEvents.Old)]
    [InlineData(true, false, SizeEvents.Old)]
    [InlineData(true, true, SizeEvents.Old)]
    public void The_picture_always_has_the_size_of_the_window(bool fullScreen, bool maximized, SizeEvents events)
    {
        // The last window is as large as its display: full screen does not change its size.
        foreach (var (display, placed) in new[] { (Main, OnMain), (Second, OnSecond), (Main, Main.Bounds with { Y = TitleBar }) })
        {
            Run(placed, maximized, fullScreen, displays: [Main, Second]);
            for (var run = 0; run < 2; run++)
            {
                var memory = Memory();
                var window = new FakeWindow(new DesktopArea(480, 180, 960, 720), [display]) { Events = events };
                var control = Control(memory, window);
                control.Start();
                CheckedUpdates(control, window);
                Assert.Equal(fullScreen, window.FullScreen);
                for (var i = 0; i < 5; i++)
                {
                    // The key switches after the update of the window, the settings later still; then the picture is drawn.
                    control.ToggleFullScreen();
                    AssertPicture(window);
                    Assert.True(!window.FullScreen || window.Area == display.Bounds);
                    CheckedUpdates(control, window);
                }

                // An odd number of switches; one more leaves the state of the start for the next run.
                control.ToggleFullScreen();
                CheckedUpdates(control, window);
                memory.Switch(window.FullScreen, aspectCorrection: true);
                memory.Save();
            }
        }
    }

    /// <summary>The player drags the border; a minimized window has no size to follow.</summary>
    [Fact]
    public void The_picture_follows_a_window_resized_by_hand_and_ignores_a_minimized_one()
    {
        var window = new FakeWindow(OnMain, [Main]) { Events = SizeEvents.Missing };
        var control = Control(Memory(), window);
        control.Start();
        CheckedUpdates(control, window);
        window.Resize(700, 500);
        CheckedUpdates(control, window);

        window.Minimize();
        Updates(control);

        Assert.Equal((700, 500), window.Picture);
    }

    /// <summary>R9-D12 = A: full screen is a window without border, the resolution of the display never changes.</summary>
    [Fact]
    public void Full_screen_does_not_switch_the_resolution()
    {
        // Without its constructor, which needs a Game with a real window.
        var graphics = (GraphicsDeviceManager)RuntimeHelpers.GetUninitializedObject(typeof(GraphicsDeviceManager));
        graphics.HardwareModeSwitch = true;

        _ = new MonoGameWindow(graphics, null!);

        Assert.False(graphics.HardwareModeSwitch);
    }

    private static void CheckedUpdates(WindowControl control, FakeWindow window)
    {
        for (var i = 0; i < 2 * WindowControl.SettleUpdates; i++)
        {
            window.PumpEvents();
            control.Update();
            AssertPicture(window);
        }
    }

    private static void AssertPicture(FakeWindow window) =>
        Assert.Equal((window.Area.Width, window.Area.Height), window.Picture);

    /// <summary>What the events of the window library tell about the size after a change.</summary>
    public enum SizeEvents
    {
        /// <summary>The right size, before the next update.</summary>
        Late,

        /// <summary>Nothing, as when the window already has the size of the display.</summary>
        Missing,

        /// <summary>The right size and after it the one from before.</summary>
        Old,
    }

    /// <summary>The game goes on without settings and leaves those of the last run alone (P3-1).</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Without_a_function_of_the_window_library_the_run_goes_on_without_settings(bool wholeLibrary)
    {
        Run(OnMain, maximized: true, fullScreen: true, aspect: false, displays: Main);
        var before = File.ReadAllBytes(SettingsFile);
        var start = new DesktopArea(480, 180, 960, 720);
        var window = new FakeWindow(start, [Main])
        {
            Missing = wholeLibrary ? new DllNotFoundException("SDL2") : new EntryPointNotFoundException("SDL_X"),
        };
        var memory = Memory();
        var control = Control(memory, window);

        Assert.Same(WindowSettings.Default, control.Start());
        Updates(control);
        control.ToggleFullScreen();
        Updates(control);
        Assert.True(window.FullScreen);
        control.ToggleFullScreen();
        Updates(control);
        Assert.False(window.FullScreen);
        Assert.Equal((960, 720), (window.Area.Width, window.Area.Height));
        memory.Switch(fullScreen: true, aspectCorrection: true);
        memory.Save();

        Assert.Equal(before, File.ReadAllBytes(SettingsFile));
        Assert.StartsWith("Fenstereinstellungen nicht verfügbar: ", _errors.ToString());
    }

    /// <summary>
    /// A window as SDL 2.32 shows it on Windows (measured with its SDL2.dll under Wine): leaving full screen brings the
    /// maximized state back by itself, size and position then change a window that still counts as maximized, and
    /// maximizing it once more does nothing. The picture is that of MonoGame 3.8.6: a switch gives it the size asked for, later
    /// the events of the window change it.
    /// </summary>
    private sealed class FakeWindow(DesktopArea area, IReadOnlyList<DisplayArea> displays) : IGameWindow
    {
        private readonly Queue<(int, int)> _events = [];
        private DesktopArea _normal = area;
        private DesktopArea _area = area;
        private bool _maximized;
        private bool _minimized;

        public SizeEvents Events { get; init; }

        public (int Width, int Height) Picture { get; set; } = (area.Width, area.Height);

        /// <summary>What the calls into the library throw.</summary>
        public TypeLoadException? Missing { get; init; }

        public DesktopArea Area
        {
            get => _area;
            private set
            {
                var before = (_area.Width, _area.Height);
                _area = value;
                if (before == (value.Width, value.Height) || Events == SizeEvents.Missing)
                    return;
                _events.Enqueue((value.Width, value.Height));
                if (Events == SizeEvents.Old)
                    _events.Enqueue(before);
            }
        }

        public bool FullScreen { get; private set; }

        public DesktopArea MaximizedArea { get; } = displays[0].Usable with
        {
            Y = displays[0].Usable.Y + TitleBar, Height = displays[0].Usable.Height - TitleBar,
        };

        public void Link() => Library();

        public IReadOnlyList<DisplayArea> Displays()
        {
            Library();
            return displays;
        }

        int IGameWindow.TitleBar()
        {
            Library();
            return TitleBar;
        }

        public (DesktopArea Area, bool Maximized, bool Minimized) State()
        {
            Library();
            return (_minimized ? new DesktopArea(-32000, -32000, 0, 0) : Area, _maximized && !FullScreen, _minimized);
        }

        public void Minimize() => _minimized = true;

        /// <summary>MonoGame does this before each update of the game.</summary>
        public void PumpEvents()
        {
            while (_events.TryDequeue(out var size))
                Picture = size;
        }

        public void Prepare(int width, int height)
        {
            Picture = (width, height);
            Set(Area with { Width = width, Height = height });
        }

        public void ToggleFullScreen(int width, int height)
        {
            Picture = (width, height);
            FullScreen = !FullScreen;
            if (FullScreen)
            {
                Area = displays[0].Bounds;
                return;
            }

            Area = _maximized ? MaximizedArea : _normal;
            Set(Area with { Width = width, Height = height });
        }

        public void MoveTo(int x, int y) => Set(Area with { X = x, Y = y });

        public void Resize(int width, int height)
        {
            Library();
            Set(Area with { Width = width, Height = height });
        }

        public void Restore()
        {
            Library();
            if (!_maximized)
                return;
            _maximized = false;
            Area = _normal;
        }

        public void Maximize()
        {
            Library();
            if (_maximized)
                return;
            _maximized = true;
            Area = MaximizedArea;
        }

        private void Set(DesktopArea to)
        {
            Area = to;
            if (!_maximized)
                _normal = to;
        }

        private void Library()
        {
            if (Missing is not null)
                throw Missing;
        }
    }
}
