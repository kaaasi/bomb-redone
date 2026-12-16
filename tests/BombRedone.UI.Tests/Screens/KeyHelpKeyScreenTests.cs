using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.UI.Tests.Screens;

/// <summary>F1 through the any-time hook UC02:0349 (docs/analyse/tastenhilfe.md §1, §2): when it opens and what it stops.</summary>
public class KeyHelpKeyScreenTests
{
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(20);
    private readonly bool[] _held = new bool[Scancode.Count];
    private readonly CountingScreen _game = new();
    private PlayerControl? _control = PlayerControl.Keyboard;
    private int _noSound, _quit;
    private bool _queryOpen;

    private sealed class CountingScreen : IScreen
    {
        public int Updates { get; private set; }

        public List<ushort> Keys { get; } = [];

        public IScreen? Update(TimeSpan elapsed, ScreenInput input)
        {
            Updates++;
            Keys.AddRange(input.Keys);
            return this;
        }

        public void Draw(Surface surface) => surface.Pixels.AsSpan().Fill(9);
    }

    private (KeyHelpKeyScreen Host, BossKeyScreen Boss) Create()
    {
        var boss = new BossKeyScreen(_game, BossFont.FromBitmapFont(BitmapFontSubstitute.Create()), () => null);
        var host = new KeyHelpKeyScreen(boss, BitmapFontSubstitute.Create(), () => _held, () => _control,
            () => _noSound++, () =>
            {
                _quit++;
                return null;
            }, () => _queryOpen);
        return (host, boss);
    }

    private static ScreenInput Typed(params ushort[] keys) => new(true) { Keys = keys };

    private void Close(IScreen host)
    {
        _held[Scancode.Esc] = true;
        host.Update(Tick, ScreenInput.None);
        _held[Scancode.Esc] = false;
        host.Update(Tick, ScreenInput.None);
    }

    [Fact]
    public void F1_does_nothing_while_the_any_time_keys_are_off()
    {
        var (host, _) = Create();
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        Assert.Null(host.Help);
        Assert.Equal(1, _game.Updates);
        Assert.Equal([KeyHelpKeyScreen.F1], _game.Keys);
    }

    /// <summary>
    /// Review T-1: [ORIGINAL] UC02:0349 sets DS:4766 = 0 while the Mass Kill query runs; F1 and Ctrl+Q reach the game, F10 works.
    /// </summary>
    [Fact]
    public void F1_and_Ctrl_Q_do_nothing_while_another_query_is_open()
    {
        var (host, boss) = Create();
        host.Enabled = true;
        _queryOpen = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(Tick, ScreenInput.None);
        Assert.Null(host.Help);
        Assert.Null(host.Quit);
        Assert.Equal(2, _game.Updates);
        Assert.Equal(0, _noSound);
        Assert.True(host.Enabled);

        host.Update(Tick, Typed(BossKeyScreen.F10));
        Assert.NotNull(boss.Boss);
    }

    [Fact]
    public void F1_in_a_round_opens_the_overview_and_freezes_the_game()
    {
        var (host, _) = Create();
        host.Enabled = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1, BiosKey.Space));
        Assert.NotNull(host.Help);
        Assert.Equal(0, _game.Updates);
        Assert.Empty(_game.Keys);
        Assert.Equal(1, _noSound);
        Assert.Equal(9, host.Help!.Saved[100, 100]);
        host.Update(Tick, ScreenInput.None);
        Assert.Equal(0, _game.Updates);
        var surface = new Surface();
        host.Draw(surface);
        Assert.Equal(host.Help.Screen.Pixels, surface.Pixels);

        Close(host);
        Assert.Null(host.Help);
        Assert.True(host.Enabled);
        host.Update(Tick, ScreenInput.None);
        Assert.Equal(1, _game.Updates);
    }

    [Fact]
    public void Overview_shows_the_last_control_reported_outside_the_playback()
    {
        var (host, _) = Create();
        host.Enabled = true;
        _control = PlayerControl.Mouse;
        host.Update(Tick, ScreenInput.None);
        _control = null;                          // shot or deaths on screen: the player on turn stays
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        Assert.Equal(PlayerControl.Mouse, host.Help!.Control);
    }

    [Fact]
    public void F1_again_inside_the_overview_does_not_close_it()
    {
        var (host, _) = Create();
        host.Enabled = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        var help = host.Help;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        Assert.Same(help, host.Help);
    }

    [Fact]
    public void Boss_key_works_inside_the_overview_and_returns_to_it()
    {
        var (host, boss) = Create();
        host.Enabled = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        host.Update(Tick, Typed(BossKeyScreen.F10));
        Assert.NotNull(boss.Boss);
        Assert.NotNull(host.Help);
        host.Update(Tick, Typed(BiosKey.Space));
        Assert.Null(boss.Boss);
        Assert.NotNull(host.Help);
        Assert.Equal(0, _game.Updates);
        Close(host);
        Assert.Null(host.Help);
    }

    [Fact]
    public void Boss_key_outside_a_round_turns_the_any_time_keys_on()
    {
        // [ORIGINAL] UC02:0367 jumps to 0431:0006 after the boss screen: DS:4766 = 1 even outside a round.
        var (host, boss) = Create();
        host.Update(Tick, Typed(BossKeyScreen.F10));
        Assert.NotNull(boss.Boss);
        Assert.False(host.Enabled);
        host.Update(Tick, Typed(BiosKey.Space));
        Assert.Null(boss.Boss);
        Assert.True(host.Enabled);
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        Assert.NotNull(host.Help);
    }

    [Fact]
    public void F1_on_the_boss_screen_does_nothing()
    {
        var (host, boss) = Create();
        host.Enabled = true;
        host.Update(Tick, Typed(BossKeyScreen.F10));
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        Assert.Null(host.Help);
        Assert.NotNull(boss.Boss);
    }

    [Theory]
    [InlineData(Scancode.Ctrl)]
    [InlineData(Scancode.RightCtrl)]
    public void Ctrl_Q_in_a_round_opens_the_quit_query_and_Y_quits(int ctrl)
    {
        var (host, _) = Create();
        host.Enabled = true;
        _held[ctrl] = true;
        _held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(Tick, new ScreenInput(true));
        Assert.NotNull(host.Quit);
        Assert.Equal(0, _game.Updates);
        Assert.Equal(1, _noSound);
        Array.Clear(_held);
        _held[Scancode.Y] = true;
        Assert.Null(host.Update(Tick, ScreenInput.None));
        Assert.Equal(1, _quit);
    }

    [Fact]
    public void N_closes_the_quit_query_and_holding_Ctrl_Q_does_not_open_it_again()
    {
        var (host, _) = Create();
        host.Enabled = true;
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(Tick, new ScreenInput(true));
        _held[Scancode.N] = true;
        host.Update(Tick, ScreenInput.None);
        Assert.Null(host.Quit);
        host.Update(Tick, ScreenInput.None);
        Assert.Null(host.Quit);
        Assert.Equal(1, _game.Updates);
        Assert.Equal(0, _quit);
    }

    [Fact]
    public void Ctrl_Q_does_nothing_outside_a_round_and_F1_wins_over_it()
    {
        var (host, _) = Create();
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(Tick, new ScreenInput(true));
        Assert.Null(host.Quit);
        Array.Clear(_held);
        host.Enabled = true;
        host.Update(Tick, ScreenInput.None);
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanQ] = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F1));
        Assert.NotNull(host.Help);
        Assert.Null(host.Quit);
    }
    // ---- F3, F4, Ctrl+S, Ctrl+P, Ctrl+R (review P1-1 of the final check round 6) ----

    private readonly List<AnyTimeKey> _anyTime = [];
    private StatusWindowData? _statusData = new(new OptionsSettings(), true, false, 3, 10, WallSetting.None, WindSetting.Normal);

    private KeyHelpKeyScreen CreateWithAnyTime()
    {
        var boss = new BossKeyScreen(_game, BossFont.FromBitmapFont(BitmapFontSubstitute.Create()), () => null);
        return new KeyHelpKeyScreen(boss, BitmapFontSubstitute.Create(), () => _held, () => _control,
            () => _noSound++, queryOpen: () => _queryOpen, anyTime: _anyTime.Add, status: () => _statusData);
    }

    private void CtrlPlus(IScreen host, int scan)
    {
        _held[Scancode.Ctrl] = _held[scan] = true;
        host.Update(Tick, ScreenInput.None);
        _held[Scancode.Ctrl] = _held[scan] = false;
        host.Update(Tick, ScreenInput.None);
    }

    /// <summary>
    /// [ORIGINAL] UC02:038D–0443: F3, F4, Ctrl+S and Ctrl+R act only with DS:4766 = 1, one effect per key, and the
    /// interrupted game goes on.
    /// </summary>
    [Fact]
    public void F3_F4_Ctrl_S_and_Ctrl_R_go_to_the_game_only_while_the_any_time_keys_are_on()
    {
        var host = CreateWithAnyTime();
        host.Update(Tick, Typed(KeyHelpKeyScreen.F3));
        host.Update(Tick, Typed(KeyHelpKeyScreen.F4));
        CtrlPlus(host, KeyHelpKeyScreen.ScanS);
        CtrlPlus(host, KeyHelpKeyScreen.ScanR);
        Assert.Empty(_anyTime);

        host.Enabled = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F3));
        host.Update(Tick, Typed(KeyHelpKeyScreen.F4));
        CtrlPlus(host, KeyHelpKeyScreen.ScanS);
        CtrlPlus(host, KeyHelpKeyScreen.ScanR);
        Assert.Equal([AnyTimeKey.SlowerRotation, AnyTimeKey.FasterRotation, AnyTimeKey.SoundSwitch, AnyTimeKey.NewColors],
            _anyTime);
        Assert.Equal(12, _game.Updates);
        Assert.Equal(0, _noSound);
    }

    /// <summary>[ORIGINAL] UC02:0394: F3 comes before F4 and Ctrl+S in the else chain; only one effect per key press.</summary>
    [Fact]
    public void One_key_press_has_one_effect_in_the_order_of_the_hook()
    {
        var host = CreateWithAnyTime();
        host.Enabled = true;
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanS] = true;
        host.Update(Tick, Typed(KeyHelpKeyScreen.F4, KeyHelpKeyScreen.F3));
        Assert.Equal([AnyTimeKey.SlowerRotation], _anyTime);
    }

    /// <summary>
    /// [ORIGINAL] UC02:041F–042B: Ctrl+P opens the status window U431:0F1B (NoSound at U431:0F27); the game stands still until
    /// Esc, Enter, Space or a button closes it (U431:1660–16F0).
    /// </summary>
    [Fact]
    public void Ctrl_P_shows_the_status_window_and_the_game_waits_until_it_closes()
    {
        var host = CreateWithAnyTime();
        host.Enabled = true;
        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanP] = true;
        host.Update(Tick, ScreenInput.None);
        Assert.NotNull(host.Status);
        Assert.Equal(1, _noSound);
        Assert.Equal(0, _game.Updates);
        var surface = new Surface();
        host.Draw(surface);
        Assert.Equal(host.Status!.Screen.Pixels, surface.Pixels);

        _held[Scancode.Ctrl] = _held[KeyHelpKeyScreen.ScanP] = false;
        host.Update(Tick, ScreenInput.None);
        Assert.NotNull(host.Status);
        host.Update(Tick, Typed(BiosKey.Escape));
        host.Update(Tick, ScreenInput.None);
        Assert.Null(host.Status);
        Assert.Equal(0, _game.Updates);
        host.Update(Tick, ScreenInput.None);
        Assert.Equal(1, _game.Updates);
    }

    [Fact]
    public void Ctrl_P_without_values_opens_nothing()
    {
        var host = CreateWithAnyTime();
        host.Enabled = true;
        _statusData = null;
        CtrlPlus(host, KeyHelpKeyScreen.ScanP);
        Assert.Null(host.Status);
        Assert.Equal(2, _game.Updates);
    }
}
