using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Save;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>The gamepad outside the turns (E4): the keys it types on each screen, repetition, names, the any-time windows.</summary>
public sealed class PadMenuTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(20);

    private static MenuScreen Menu(int players = 3) => new(Fonts, new MenuSettings(Players: players, PaletteRotation: false), _ => 1, (_, m) => m);

    /// <summary>A screen behind the any-time keys, as in the game; the gamepad presses and lets go.</summary>
    private sealed class Rig
    {
        private readonly KeyHelpKeyScreen _host;

        public Rig(IScreen first, bool enabled = false)
        {
            Boss = new BossKeyScreen(first, BossFont.FromBitmapFont(BitmapFontSubstitute.Create()), () => null);
            _host = new KeyHelpKeyScreen(Boss, BitmapFontSubstitute.Create(), () => Held, () => Control, null, () =>
                {
                    Quits++;
                    return null;
                }, () => QueryOpen, status: () => Data, padBindings: () => Bindings) { Enabled = enabled };
            Frame();
        }

        public BossKeyScreen Boss { get; }

        public KeyHelpKeyScreen Host => _host;

        public bool[] Held { get; } = new bool[Scancode.Count];

        public PlayerControl? Control { get; set; }

        public PadBindings? Bindings { get; set; }

        public bool QueryOpen { get; set; }

        public int Quits { get; private set; }

        public StatusWindowData Data { get; } = new(OptionsSettings.ForConfig(null), true, true, 1, 2, WallSetting.None, WindSetting.None);

        public IScreen? Frame(PadButtons? buttons = PadButtons.None, params ushort[] keys) =>
            _host.Update(Tick, new ScreenInput(keys.Length > 0) { Keys = keys, Pad = buttons is { } b ? new PadInput(b) : null });

        /// <summary>Down for one update and up for one.</summary>
        public void Press(params PadButtons[] buttons)
        {
            foreach (var button in buttons)
            {
                Frame(button);
                Frame();
            }
        }
    }

    /// <summary>Notes what the game inside gets.</summary>
    private sealed class Recorder : IScreen
    {
        public List<ushort> Keys { get; } = [];

        public List<PadInput?> Pads { get; } = [];

        public int Pressed { get; private set; }

        public IScreen? Next { get; set; }

        public IScreen? Update(TimeSpan elapsed, ScreenInput input)
        {
            Keys.AddRange(input.Keys);
            Pads.Add(input.Pad);
            Pressed += input.KeyPressed ? 1 : 0;
            return Next ?? this;
        }

        public void Draw(Surface surface)
        {
        }
    }

    [Fact]
    public void Each_button_types_its_key_once_behind_those_of_the_keyboard()
    {
        var screen = new Recorder();
        var rig = new Rig(screen);
        rig.Press(PadButtons.Up, PadButtons.Down, PadButtons.Left, PadButtons.Right, PadButtons.A, PadButtons.B, PadButtons.X, PadButtons.Y);
        Assert.Equal([BiosKey.Up, BiosKey.Down, BiosKey.Left, BiosKey.Right, BiosKey.Enter, BiosKey.Escape, BiosKey.Space, BiosKey.Char('-')],
            screen.Keys);
        Assert.Equal(8, screen.Pressed);
        rig.Press(PadButtons.LeftShoulder, PadButtons.RightTrigger, PadButtons.Back, PadButtons.Start);
        Assert.Equal((8, 8), (screen.Keys.Count, screen.Pressed));
        rig.Frame(PadButtons.A, BiosKey.Char('q'));
        rig.Frame(PadButtons.A);
        Assert.Equal([BiosKey.Char('q'), BiosKey.Enter], screen.Keys[8..]);
    }

    [Fact]
    public void Without_a_gamepad_the_input_goes_through_unchanged()
    {
        var screen = new Recorder();
        var rig = new Rig(screen);
        rig.Frame(PadButtons.A);
        rig.Frame(null, BiosKey.Char('x'));
        rig.Frame(PadButtons.B);
        Assert.Equal([BiosKey.Enter, BiosKey.Char('x'), BiosKey.Escape], screen.Keys);
        Assert.Null(screen.Pads[^2]);
    }

    /// <summary>First after 400 ms, then every 80 ms; only the directions.</summary>
    [Fact]
    public void A_held_direction_repeats()
    {
        var screen = new Recorder();
        var rig = new Rig(screen);
        for (var i = 0; i < 20; i++)
            rig.Frame(PadButtons.Down | PadButtons.A);
        Assert.Equal([BiosKey.Down, BiosKey.Enter], screen.Keys);
        for (var i = 0; i < 8; i++)
            rig.Frame(PadButtons.Down | PadButtons.A);
        Assert.Equal([BiosKey.Down, BiosKey.Enter, BiosKey.Down, BiosKey.Down], screen.Keys);
        rig.Frame();
        rig.Frame(PadButtons.Down);
        rig.Frame(PadButtons.Down);
        Assert.Equal(5, screen.Keys.Count);
    }

    [Fact]
    public void A_button_held_from_one_screen_to_the_next_counts_after_it_was_up()
    {
        var second = new Recorder();
        var first = new Recorder { Next = second };
        var rig = new Rig(new Recorder { Next = first });
        rig.Frame(PadButtons.A);
        Assert.Same(second, rig.Boss.Inner);
        for (var i = 0; i < 40; i++)
            rig.Frame(PadButtons.A | PadButtons.Down);
        Assert.Equal([BiosKey.Down], second.Keys.Distinct());
        Assert.All(second.Pads, p => Assert.Equal(PadButtons.None, p!.Value.Buttons & PadButtons.A));
        rig.Press(PadButtons.None, PadButtons.A);
        Assert.Equal(BiosKey.Enter, second.Keys[^1]);
    }

    [Fact]
    public void The_main_menu_has_buttons_for_load_game_and_settings()
    {
        var choices = new List<MenuChoice>();
        var settings = 0;
        var menu = new MenuScreen(Fonts, new MenuSettings(PaletteRotation: false), _ => 1, (c, _) =>
        {
            choices.Add(c);
            return new PlaceholderScreen();
        }) { OpenSettings = () => settings++ };
        var rig = new Rig(menu);
        rig.Press(PadButtons.RightShoulder);
        Assert.Equal(1, settings);
        rig.Press(PadButtons.LeftShoulder);
        Assert.Equal([MenuChoice.LoadGame], choices);
        menu = Menu(2);
        rig = new Rig(menu);
        rig.Press(PadButtons.Down, PadButtons.Down, PadButtons.Right);
        Assert.Equal(3, menu.Players);
    }

    // ---------------------------------------------------------------- player selection

    private static (Rig Rig, PlayerSelectScreen Screen, PlayerRoster Roster) Select(bool offered = true)
    {
        var roster = new PlayerRoster();
        var screen = new PlayerSelectScreen(Menu(), roster, _ => 0, _ => new PlaceholderScreen(), gamepad: offered);
        return (new Rig(screen), screen, roster);
    }

    [Fact]
    public void The_shoulder_buttons_go_through_the_controls()
    {
        var (rig, screen, roster) = Select();
        rig.Press(PadButtons.LeftShoulder);
        Assert.Equal(PlayerControl.Gamepad, roster[1].Control);
        rig.Press(PadButtons.RightShoulder, PadButtons.RightShoulder);
        Assert.Equal(PlayerControl.Mouse, roster[1].Control);
        rig.Press(PadButtons.RightShoulder);
        Assert.True(screen.ChoosingOpponent);
        rig.Press(PadButtons.RightShoulder, PadButtons.Down, PadButtons.Down, PadButtons.A);
        Assert.Equal((PlayerControl.Computer, "Lobber"), (roster[1].Control, roster[1].Name));

        // A former computer is asked for a name, as with the keyboard.
        rig.Press(PadButtons.RightShoulder);
        Assert.Equal((PlayerControl.Gamepad, true), (roster[1].Control, screen.EnteringName));
        rig.Press(PadButtons.B);
        Assert.False(screen.EnteringName);
    }

    [Fact]
    public void Start_starts_with_the_gamepad_players()
    {
        GameSetup? setup = null;
        var screen = new PlayerSelectScreen(Menu(), new PlayerRoster(), _ => 0, s =>
        {
            setup = s;
            return null;
        }, gamepad: true);
        var rig = new Rig(screen);
        rig.Press(PadButtons.Right, PadButtons.LeftShoulder);
        rig.Frame(PadButtons.Start);
        Assert.Equal([PlayerControl.Keyboard, PlayerControl.Gamepad, PlayerControl.Keyboard], setup!.Players.Select(p => p.Control));
        Assert.False(setup.AllComputers);
    }

    /// <summary>As in the original (R9-D8 = B); the gamepad is chosen with a click or the shoulder buttons.</summary>
    [Theory]
    [InlineData('g', true)]
    [InlineData('G', true)]
    [InlineData('g', false)]
    public void G_starts_the_game_whether_or_not_the_gamepad_is_offered(char key, bool offered)
    {
        var (rig, screen, roster) = Select(offered);
        rig.Frame(null, BiosKey.Right, BiosKey.Char(key));
        Assert.Equal(PlayerControl.Keyboard, roster[2].Control);
        Assert.NotSame(screen, rig.Boss.Inner);
    }

    /// <summary>The four words, each from its first to its last line; the original has three with others.</summary>
    [Theory]
    [InlineData(17, PlayerControl.Keyboard)]
    [InlineData(22, PlayerControl.Keyboard)]
    [InlineData(25, PlayerControl.Mouse)]
    [InlineData(31, PlayerControl.Mouse)]
    [InlineData(34, PlayerControl.Computer)]
    [InlineData(40, PlayerControl.Computer)]
    [InlineData(43, PlayerControl.Gamepad)]
    [InlineData(54, PlayerControl.Gamepad)]
    public void A_click_on_a_word_chooses_it(int y, PlayerControl control)
    {
        var (_, screen, roster) = Select();
        roster[2].Control = PlayerControl.Computer;
        var (x1, y1, _, _) = PlayerSelectScreen.Box(2);
        screen.Update(Tick, new ScreenInput(Mouse: MouseButtons.Left) { MouseX = 2 * (x1 + 20), MouseY = y1 + y });
        screen.Update(Tick, ScreenInput.None);
        Assert.Equal((1, control), (screen.Selection, roster[2].Control));
    }

    // ---------------------------------------------------------------- names

    [Fact]
    public void A_name_is_written_with_the_gamepad()
    {
        var (rig, screen, roster) = Select();
        rig.Press(PadButtons.A);
        Assert.Equal("Player 1", screen.NameBeingEntered.TrimEnd());

        // X on the blank behind the name clears the character before it, Up goes from the blank to A, B, C.
        rig.Press(PadButtons.X, PadButtons.Up, PadButtons.Up, PadButtons.Up, PadButtons.Down);
        Assert.Equal("Player B", screen.NameBeingEntered.TrimEnd());
        // The next place: Down from the blank goes to the last character.
        rig.Press(PadButtons.Right, PadButtons.Down);
        Assert.Equal("Player B}", screen.NameBeingEntered.TrimEnd());
        // On a character X clears this one, then the one before.
        rig.Press(PadButtons.X);
        Assert.Equal("Player B", screen.NameBeingEntered.TrimEnd());
        rig.Press(PadButtons.X, PadButtons.Y, PadButtons.LeftShoulder, PadButtons.Start);
        Assert.Equal("Player", screen.NameBeingEntered.TrimEnd());
        rig.Press(PadButtons.Left, PadButtons.Left, PadButtons.Up, PadButtons.A);
        Assert.Equal("Playes", roster[1].Name);
        Assert.False(screen.EnteringName);
    }

    [Fact]
    public void The_last_place_of_a_full_name_can_be_changed()
    {
        var (rig, screen, roster) = Select();
        roster[1].Name = "ABCDEFGHIJKLM";
        rig.Press(PadButtons.A, PadButtons.Up, PadButtons.Up, PadButtons.Up);
        Assert.Equal("ABCDEFGHIJKLO", screen.NameBeingEntered);
        rig.Press(PadButtons.Left, PadButtons.Down, PadButtons.A);
        Assert.Equal("ABCDEFGHIJKKO", roster[1].Name);
    }

    /// <summary>Up runs through every character and comes back; each is one the field takes from the keyboard.</summary>
    [Fact]
    public void Every_character_can_be_reached()
    {
        var (rig, screen, _) = Select();
        rig.Press(PadButtons.A);
        var seen = new HashSet<char>();
        for (var i = 0; i < PadMenu.NameCharacters.Length; i++)
        {
            rig.Press(PadButtons.Up);
            seen.Add(screen.PadText!.Current);
            Assert.Equal(9, screen.PadText.Cursor);
        }

        Assert.Equal(Enumerable.Range(32, 94).Select(c => (char)c), seen.Order());
        Assert.Equal(' ', screen.PadText!.Current);
    }

    [Fact]
    public void A_team_gets_its_name_with_the_gamepad()
    {
        var roster = new PlayerRoster { Players = 2 };
        GameSetup? setup = null;
        var players = roster.Start(_ => 0);
        var rig = new Rig(new PlayerSelectTeamNamesScreen(Menu(2), roster, players, _ => 0, s =>
        {
            setup = s;
            return null;
        }));
        rig.Press(PadButtons.X, PadButtons.Up, PadButtons.A);
        rig.Frame(PadButtons.A);
        Assert.Equal(["Player A", "Player 2"], setup!.Teams.Select(t => t.Name));
    }

    private static (Rig Rig, SaveDialog Dialog, MemorySaveStorage Files, List<SaveDialogResult> Results) Save()
    {
        var files = new MemorySaveStorage();
        var records = new BattleRecords(
        [
            new BattlePlayer(new PlayerAccount(1, "Player 1"), PlayerControl.Gamepad, null, 1),
            new BattlePlayer(new PlayerAccount(2, "Player 2"), PlayerControl.Keyboard, null, 2),
        ]);
        var image = SaveImage.ForBattle(records, new SaveGlobals(), new byte[SaveImage.TeamTableSize]);
        var results = new List<SaveDialogResult>();
        var dialog = new SaveDialog(ShopScreenTests.Fonts, new Surface(), new byte[768], new SaveSession(files), image, r =>
        {
            results.Add(r);
            return new PlaceholderScreen();
        });
        return (new Rig(dialog), dialog, files, results);
    }

    [Fact]
    public void A_game_is_saved_under_a_name_from_the_gamepad()
    {
        var (rig, dialog, files, results) = Save();
        rig.Press(PadButtons.Down, PadButtons.Right, PadButtons.X);
        Assert.True(dialog.EditingName);
        rig.Press(PadButtons.X, PadButtons.Up, PadButtons.Right, PadButtons.Down);
        // The dialog takes letters and digits only.
        for (var i = 0; i < 40; i++)
        {
            rig.Press(PadButtons.Up);
            Assert.True(char.IsAsciiLetterUpper(dialog.PadText!.Current) || char.IsAsciiDigit(dialog.PadText.Current));
        }

        rig.Press(PadButtons.A);
        Assert.False(dialog.EditingName);
        rig.Press(PadButtons.A);
        Assert.Equal([SaveDialogResult.Saved], results);
        Assert.Equal(["GAMEAD"], files.Names());
    }

    [Theory]
    [InlineData(PadButtons.B, SaveDialogResult.Cancelled)]
    [InlineData(PadButtons.Back, SaveDialogResult.Quit)]
    public void The_dialog_is_left_with_the_gamepad(PadButtons button, SaveDialogResult result)
    {
        var (rig, _, _, results) = Save();
        rig.Press(PadButtons.Y, button);
        Assert.Equal([result], results);
    }

    // ---------------------------------------------------------------- status screens

    [Fact]
    public void The_status_screen_and_its_statistics()
    {
        var choices = new List<(ScoreChoice, int)>();
        ScoreScreen? score = null;
        IScreen Statistic(ScoreScreen s) => StatisticScreen.ForPlayer(ShopScreenTests.Fonts, s.Screen, s.Background, s.Dac, "P", 1,
            (63, 0, 0), Enumerable.Repeat("0", 12).ToArray(), null, () => score);
        score = new ScoreScreen(ShopScreenTests.Fonts,
            [.. Enumerable.Range(1, 3).Select(i => new ScoreLine(new PlayerAccount(i, "P" + i), (63, 0, 0)))], 1, 3, true, (c, line, s) =>
            {
                choices.Add((c, line));
                return c == ScoreChoice.Statistics ? Statistic(s) : s;
            });
        var rig = new Rig(score);
        // Neither a direction to the side nor a button without a meaning goes on.
        rig.Press(PadButtons.Left, PadButtons.Y, PadButtons.Back, PadButtons.Start, PadButtons.LeftTrigger);
        Assert.Empty(choices);
        foreach (var close in new[] { PadButtons.A, PadButtons.B, PadButtons.X, PadButtons.A })
        {
            rig.Press(PadButtons.Down);
            Assert.IsType<StatisticScreen>(rig.Boss.Inner);
            rig.Press(PadButtons.Down, close);
            Assert.Same(score, rig.Boss.Inner);
        }

        rig.Press(PadButtons.Up, PadButtons.A);
        Assert.Equal([1, 2, 3, 1, 3], choices.Select(c => c.Item2));
        choices.Clear();
        rig.Press(PadButtons.LeftShoulder, PadButtons.RightShoulder, PadButtons.A);
        Assert.Equal([ScoreChoice.Save, ScoreChoice.Add, ScoreChoice.Continue], choices.Select(c => c.Item1));
    }

    [Fact]
    public void A_number_of_games_to_add_is_set_with_the_gamepad()
    {
        var added = -1;
        var rig = new Rig(new StatisticAddDialog(ShopScreenTests.Fonts, new Surface(), new Surface(), new byte[768], n =>
        {
            added = n;
            return new PlaceholderScreen();
        }));
        rig.Press(PadButtons.Up, PadButtons.Up, PadButtons.Right, PadButtons.Down, PadButtons.Down, PadButtons.A);
        Assert.Equal(18, added);
    }

    /// <summary>A gamepad player shops with the keys: "+", "-", Purchase and Done.</summary>
    [Fact]
    public void A_gamepad_player_shops()
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)) { Score = 50_000 }, PlayerControl.Gamepad, null, i)));
        var battle = new BattleSequence(records, 2, false, new Core.Numerics.TurboPascalRandom(1), null, ItemCatalog.Original);
        Func<int, IScreen?>? complete = null;
        var flow = new ScoreBattleFlow(ShopScreenTests.Fonts, battle, ItemCatalog.Original, false, _ => (63, 0, 0), t => $"Team {t}",
            () => null, done =>
            {
                complete = done;
                return new PlaceholderScreen();
            });
        flow.Start();
        var rig = new Rig(complete!(1)!);
        rig.Press(PadButtons.A);
        var shop = Assert.IsType<ShopScreen>(rig.Boss.Inner).Shop;
        rig.Press(PadButtons.Down);
        var price = shop.Offers[1].Item.Price;
        rig.Press(PadButtons.X, PadButtons.X, PadButtons.Y);
        Assert.Equal(1, shop.Offers[1].Quantity);
        rig.Press(PadButtons.A);
        Assert.Equal(price, shop.Spent);
        rig.Press(PadButtons.B, PadButtons.B);
        Assert.IsType<PlaceholderScreen>(rig.Boss.Inner);
    }

    // ---------------------------------------------------------------- the any-time windows

    [Fact]
    public void Two_buttons_open_the_overview_and_the_status_window_for_gamepad_players_only()
    {
        var game = new Recorder();
        var rig = new Rig(game, enabled: true) { Control = PlayerControl.Keyboard };
        rig.Press(PadButtons.Back, PadButtons.Start);
        Assert.Null(rig.Host.Help);
        Assert.Null(rig.Host.Status);

        rig.Control = PlayerControl.Gamepad;
        rig.Bindings = PadBindings.Original.With(PadAction.KeyList, PadButtons.Y);
        rig.Press(PadButtons.Back);
        Assert.Null(rig.Host.Help);
        rig.Frame(PadButtons.Y);
        rig.Frame(PadButtons.Y);
        rig.Press(PadButtons.None, PadButtons.Up);
        Assert.Equal(PlayerControl.Gamepad, rig.Host.Help!.Control);
        // It closes when the button is up again, which does not reach the game.
        var updates = game.Pads.Count;
        rig.Frame(PadButtons.A);
        rig.Frame(PadButtons.A);
        Assert.NotNull(rig.Host.Help);
        rig.Frame();
        Assert.Null(rig.Host.Help);
        Assert.Equal(updates, game.Pads.Count);

        rig.Frame(PadButtons.Start);
        Assert.NotNull(rig.Host.Status);
        rig.Press(PadButtons.None, PadButtons.Start);
        Assert.Null(rig.Host.Status);
        rig.Frame();
        Assert.Null(rig.Host.Status);
    }

    /// <summary>Closed with the keyboard while a button is held: the button counts for the game only after it was up.</summary>
    [Fact]
    public void A_button_held_over_the_overview_does_not_reach_the_turn()
    {
        var game = new Recorder();
        var rig = new Rig(game, enabled: true) { Control = PlayerControl.Gamepad };
        rig.Frame(PadButtons.None, KeyHelpKeyScreen.F1);
        rig.Held[Scancode.Esc] = true;
        rig.Frame(PadButtons.Up);
        rig.Held[Scancode.Esc] = false;
        rig.Frame(PadButtons.Up);
        Assert.Null(rig.Host.Help);
        game.Pads.Clear();
        rig.Frame(PadButtons.Up);
        rig.Frame();
        rig.Frame(PadButtons.Up);
        Assert.Equal([PadButtons.None, PadButtons.None, PadButtons.Up], game.Pads.Select(p => p!.Value.Buttons));
    }

    [Fact]
    public void Without_a_gamepad_the_overview_lists_the_keys()
    {
        var rig = new Rig(new Recorder(), enabled: true) { Control = PlayerControl.Gamepad };
        rig.Frame(null, KeyHelpKeyScreen.F1);
        Assert.Equal(PlayerControl.Keyboard, rig.Host.Help!.Control);
    }

    [Fact]
    public void A_and_B_answer_the_quit_query()
    {
        var rig = new Rig(new Recorder(), enabled: true) { Control = PlayerControl.Keyboard };
        void Open()
        {
            rig.Held[Scancode.Ctrl] = rig.Held[KeyHelpKeyScreen.ScanQ] = true;
            rig.Frame(PadButtons.A);
            Array.Clear(rig.Held);
            rig.Frame(PadButtons.A);
            Assert.NotNull(rig.Host.Quit);
            rig.Frame();
        }

        Open();
        rig.Press(PadButtons.X, PadButtons.B);
        Assert.Null(rig.Host.Quit);
        Assert.Equal(0, rig.Quits);
        Open();
        Assert.Null(rig.Frame(PadButtons.A));
        Assert.Equal(1, rig.Quits);
    }

    [Fact]
    public void X_leaves_the_boss_screen()
    {
        var rig = new Rig(new Recorder(), enabled: true);
        rig.Frame(PadButtons.None, BossKeyScreen.F10);
        rig.Press(PadButtons.A);
        Assert.NotNull(rig.Boss.Boss);
        rig.Press(PadButtons.X);
        Assert.Null(rig.Boss.Boss);
    }

    // ---------------------------------------------------------------- the list of the buttons

    private static Surface Overview(PlayerControl control, PadBindings? pad = null)
    {
        var surface = new Surface();
        new KeyHelpScreen(BitmapFontSubstitute.Create(), new Surface(), control, () => new bool[Scancode.Count], () => null, null, pad)
            .Draw(surface);
        return surface;
    }

    /// <summary>The longest names on the right of the heading stay inside the frame, and each line is above "Any Time:".</summary>
    [Fact]
    public void The_list_shows_the_buttons_that_count()
    {
        var first = Overview(PlayerControl.Gamepad);
        Assert.Equal(first.Pixels, Overview(PlayerControl.Gamepad, PadBindings.Original).Pixels);
        var changed = Overview(PlayerControl.Gamepad, PadBindings.Original.With(PadAction.Fire, PadButtons.RightTrigger));
        // Fire (y = 31) and Fast Increase Power (y = 61) have exchanged their buttons, the other lines stay.
        for (var y = 0; y < 200; y++)
        {
            var same = first.Pixels.AsSpan(y * 320, 320).SequenceEqual(changed.Pixels.AsSpan(y * 320, 320));
            if (y is not (>= 27 and < 35 or >= 57 and < 65))
                Assert.True(same, $"line {y}");
        }

        var wide = Overview(PlayerControl.Gamepad, PadBindings.Original.With(PadAction.KeyList, PadButtons.Right));
        Assert.All(Enumerable.Range(4, 193), y => Assert.All(new[] { 315, 316 }, x => Assert.Equal(0, wide[x, y])));
        Assert.All(PadBindings.Actions, a => Assert.True(PadBindings.Original.Name(a).Length <= TurnKeys.MaxNameLength));
    }

    // ---------------------------------------------------------------- bindings

    [Fact]
    public void A_new_button_exchanges_with_its_owner()
    {
        var pad = PadBindings.Original.With(PadAction.Fire, PadButtons.RightTrigger);
        Assert.Equal((PadButtons.RightTrigger, PadButtons.A), (pad[PadAction.Fire], pad[PadAction.FastPowerUp]));
        Assert.Equal([(PadAction.FastPowerUp, PadButtons.A), (PadAction.Fire, PadButtons.RightTrigger)], pad.Changed);
        Assert.Equal(pad.Changed, PadBindings.Of(pad.Changed).Changed);
        Assert.Empty(pad.With(PadAction.Fire, PadButtons.A).Changed);
        Assert.Empty(pad.With(PadAction.Fire, PadButtons.RightTrigger).With(PadAction.FastPowerUp, PadButtons.RightTrigger).Changed);
        var held = pad.Held(PadButtons.RightTrigger | PadButtons.LeftShoulder);
        Assert.Equal([Scancode.Tab, Scancode.LeftShift, Scancode.Space], Enumerable.Range(0, held.Length).Where(i => held[i]));
        Assert.DoesNotContain(true, pad.Held(PadButtons.Back | PadButtons.Start));
    }

    [Theory]
    [InlineData(PadAction.Fire, PadButtons.B)]
    [InlineData(PadAction.Fire, PadButtons.None)]
    [InlineData(PadAction.Fire, PadButtons.A | PadButtons.B)]
    [InlineData(PadAction.Fire, (PadButtons)(1 << 14))]
    [InlineData((PadAction)14, PadButtons.A)]
    public void Bindings_without_sense_are_refused(PadAction action, PadButtons button) =>
        Assert.Throws<FormatException>(() => PadBindings.Of([(action, button)]));
}
