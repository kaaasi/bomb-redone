using System.Security.Cryptography;
using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The round on the desktop (spur runde): the round loop of Core with the turns over the frames and the play-back of the
/// frames between two turns; the field at the end is that of Core alone. Synthetic fonts, no original data.
/// </summary>
public sealed class PlayfieldRoundScreenTests
{
    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);
    private const int Nuke = 4;

    private static RoundGame Game(TurboPascalRandom random, ComputerKind kind = ComputerKind.MrStupid, int wall = 0)
    {
        // Two Mr. Stupid (Core/Computer) with nukes: they plan and aim themselves. Riflemen and Twangers draw sight lines
        // into the screen while they plan (spur computer-sicht), which is Core's buffer (decision R4-B3); a Twanger with
        // wall 1–3 draws twice (all lines, then the target's line), so its turn is not done in the frame of the plan.
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Computer, 1, i)
            {
                Computer = kind switch
                {
                    ComputerKind.Rifleman => new Rifleman(i, new TurboPascalRandom(0)),
                    ComputerKind.Twanger => new Twanger(i, new TurboPascalRandom(0).Next),
                    _ => new MrStupid(i, new TurboPascalRandom(0)),
                },
            }));
        RoundGame.InitializeRecords(records);
        foreach (var r in records.InOrder)
        {
            r.Account.SetStock(ItemKind.Weapon, Nuke, 5);
            r.Weapon = Nuke;
        }

        return RoundGame.Prepare(records, new PlayfieldOptions(2, Wall: wall, Wind: 2), random);
    }

    private static string Sha(ReadOnlySpan<byte> bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static byte[] FieldOf(byte[] screen) =>
        [.. Enumerable.Range(PlayfieldScreen.FieldTop, PlayfieldScreen.FieldBottom - PlayfieldScreen.FieldTop + 1)
            .SelectMany(y => screen.Skip(y * 320 + PlayfieldScreen.FieldLeft)
                .Take(PlayfieldScreen.FieldRight - PlayfieldScreen.FieldLeft + 1))];

    [Fact]
    public void The_battle_flow_hands_each_round_to_the_round_screen()
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        var battle = new BattleSequence(records, 2, false, new TurboPascalRandom(0x12345678), null, ItemCatalog.Original);
        var rounds = 0;
        Func<int, IScreen?>? complete = null;
        var flow = new ScoreBattleFlow(ShopScreenTests.Fonts, battle, ItemCatalog.Original, false, _ => (63, 0, 0),
            t => $"Team {t}", () => null, done =>
            {
                rounds++;
                complete = done;
                return new PlaceholderScreen();
            });

        Assert.IsType<PlaceholderScreen>(flow.Start());
        Assert.Equal(BattleStepKind.Round, battle.Current.Kind);
        var rating = complete!(2);

        Assert.IsType<ScoreScreen>(rating);
        Assert.Equal(1, rounds);
        Assert.Equal(2000, records.InOrder.Single(r => r.Team == 2).Account.Score);  // team bonus 1000 · N for the winner
    }

    /// <summary>A round screen of two computers on <paramref name="game"/>; <paramref name="held"/> is the key table.</summary>
    private static PlayfieldRoundScreen RoundScreen(RoundGame game, TurboPascalRandom random, bool[] held) =>
        RoundScreen(game, random, held, out _);

    private static PlayfieldRoundScreen RoundScreen(RoundGame game, TurboPascalRandom random, bool[] held,
        out PlayfieldTurnView view)
    {
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        return new PlayfieldRoundScreen(playfield, view, game.Players, [PlayerControl.Computer, PlayerControl.Computer],
            game.Start, () => held, new RoundSettings(10, game.Wind.Value, 0, true), random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(), _ => null);
    }

    /// <summary>
    /// #283: the sight lines of a frame go back before anything else uses the screen in the next frame. Ctrl+M in the frame
    /// after the lines opens the Mass Kill query, which saves the screen, and N puts it back: without the restore at the
    /// start of the update the lines would be saved and come back with it. Expected: the pixels under the lines as they
    /// were before the frame that drew them.
    /// </summary>
    [Theory]
    [InlineData(ComputerKind.Rifleman, 0)]
    [InlineData(ComputerKind.Twanger, 1)]
    public void Sight_lines_are_gone_before_the_mass_kill_query_saves_the_screen(ComputerKind kind, int wall)
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random, kind, wall);
        var held = new bool[Scancode.Count];
        var screen = RoundScreen(game, random, held);
        var pixels = game.Field.Screen.Pixels;
        int Plans() => game.Players.Sum(p => ((ISightLines)p.Computer!).Plans);

        IReadOnlyList<(int Address, byte Color)>? lines = null;
        byte[] before = [];
        for (var i = 0; i < 100_000 && lines is null; i++)
        {
            var plans = Plans();
            before = (byte[])pixels.Clone();
            screen.Update(Frame, default);
            if (Plans() == plans)
                continue;
            var drawing = game.Players.Select(p => ((ISightLines)p.Computer!).Drawings.FirstOrDefault(d => d.Count > 0))
                .FirstOrDefault(d => d is not null);
            if (drawing is not null && drawing.All(d => pixels[d.Address] == d.Color))
                lines = drawing;
        }

        Assert.NotNull(lines);
        Assert.Contains(lines, d => before[d.Address] != d.Color);

        held[Scancode.Ctrl] = held[Scancode.M] = true;
        screen.Update(Frame, default);                       // restore, then the query saves the screen
        Array.Clear(held);
        held[Scancode.N] = true;
        screen.Update(Frame, default);                       // N: the saved screen back

        Assert.All(lines, d => Assert.Equal(before[d.Address], pixels[d.Address]));
    }

    /// <summary>
    /// #284: either Ctrl with M opens the Mass Kill query, Y kills every tank. [ORIGINAL] UC02:03F9 tests the key table
    /// DS:452A at Ctrl (+1Dh) and at the right Ctrl (E0 1D, DS:4647 = 452A + 11Dh).
    /// </summary>
    [Theory]
    [InlineData(Scancode.Ctrl)]
    [InlineData(Scancode.RightCtrl)]
    public void Either_ctrl_with_m_opens_the_mass_kill_query(int ctrl)
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random);
        var held = new bool[Scancode.Count];
        var screen = RoundScreen(game, random, held, out var view);
        for (var i = 0; i < 1000 && screen.PlayingBack; i++)
            screen.Update(Frame, default);
        Assert.False(screen.PlayingBack);

        held[ctrl] = held[Scancode.M] = true;
        screen.Update(Frame, default);
        Assert.True(view.MassKillOpen);

        Array.Clear(held);
        held[Scancode.Y] = true;
        screen.Update(Frame, default);
        Assert.False(view.MassKillOpen);
        Assert.All(game.Players, p => Assert.False(p.Tank.Active));
    }

    /// <summary>Only in the remake: B of the gamepad is N, A is Y; A alone does nothing.</summary>
    [Fact]
    public void The_Mass_Kill_query_takes_A_and_B_of_the_gamepad()
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random);
        var held = new bool[Scancode.Count];
        var screen = RoundScreen(game, random, held, out var view);
        for (var i = 0; i < 2000 && screen.PlayingBack; i++)
            screen.Update(Frame, default);
        foreach (var (button, alive) in new[] { (PadButtons.B, true), (PadButtons.A, false) })
        {
            held[Scancode.Ctrl] = held[Scancode.M] = true;
            screen.Update(TimeSpan.Zero, default);
            Array.Clear(held);
            screen.Update(TimeSpan.Zero, new ScreenInput { Pad = new PadInput(button) });
            Assert.True(view.MassKillOpen);
            screen.Update(TimeSpan.Zero, new ScreenInput { Pad = new PadInput(button) { Pressed = button } });
            Assert.False(view.MassKillOpen);
            Assert.All(game.Players, p => Assert.Equal(alive, p.Tank.Active));
            screen.Update(TimeSpan.Zero, default);
        }
    }

    /// <summary>
    /// Review ton-uhr P2-1: after a turn the shot waits as long as <see cref="PlayfieldRoundScreen.TurnEnded"/> says; the
    /// turn is not played again meanwhile and Core does not go on.
    /// </summary>
    [Fact]
    public void The_shot_waits_for_the_last_tone_of_the_turn()
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var asked = new List<PlayerControl>();
        var screen = new PlayfieldRoundScreen(playfield, new PlayfieldTurnView(playfield, Fonts, game.Wind), game.Players,
            [PlayerControl.Computer, PlayerControl.Computer], game.Start, () => new bool[Scancode.Count],
            new RoundSettings(10, game.Wind.Value, 0, true), random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(), _ => null)
        {
            TurnEnded = control =>
            {
                asked.Add(control);
                return asked.Count <= 3 ? Frame : TimeSpan.Zero;
            },
        };
        for (var i = 0; i < 100_000 && asked.Count == 0; i++)
            screen.Update(Frame, default);
        var toMove = screen.Round.ToMove;
        var seed = random.Seed;
        for (var n = 1; n <= 3; n++)
        {
            Assert.Equal(n, asked.Count);
            Assert.False(screen.PlayingBack);
            Assert.Equal((toMove, seed), (screen.Round.ToMove, random.Seed));
            screen.Update(Frame, default);
        }

        Assert.True(screen.PlayingBack);
        Assert.Equal(Enumerable.Repeat(PlayerControl.Computer, 4), asked);
    }

    [Theory]
    [InlineData(ComputerKind.MrStupid, 0)]
    [InlineData(ComputerKind.Rifleman, 0)]
    [InlineData(ComputerKind.Twanger, 1)]
    public void A_round_of_computers_plays_back_and_ends_like_core_alone(ComputerKind kind, int wall)
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random, kind, wall);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var settings = new RoundSettings(10, game.Wind.Value, 0, true);
        int? winner = null;
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, [PlayerControl.Computer, PlayerControl.Computer],
            game.Start, () => new bool[Scancode.Count], settings, random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(), w =>
            {
                winner = w;
                return null;
            });

        IScreen? current = screen;
        var playedBack = false;
        var surface = new Surface();
        for (var i = 0; i < 100_000 && current is not null; i++)
        {
            current = current.Update(Frame, default);
            playedBack |= screen.PlayingBack;
            screen.Draw(surface);
        }

        var coreRandom = new TurboPascalRandom(0x12345678);
        var core = Game(coreRandom, kind, wall);
        var session = new TurnSession(core.Field, core.Players, new TurnInput(), new TurnSettings(), null, coreRandom);
        var round = new RoundPlay(core.Field, core.Players, session, settings, coreRandom, core.Start);
        var points = round.Play(p =>
        {
            foreach (var _ in session.Play(p.Number, PlayerControl.Computer))
            {
            }

            return new TurnOutcome();
        }).ToList();

        Assert.Null(current);
        Assert.True(playedBack);
        Assert.Equal(RoundPointKind.End, points[^1].Kind);
        Assert.Equal(round.WinnerTeam, winner);
        Assert.NotEqual(0, winner);
        Assert.Equal(coreRandom.Seed, random.Seed);
        // The screen shares Core's buffer (decision R4-B3): header and weapon bar are only in it, the field is the same.
        Assert.Equal(Sha(FieldOf(core.Field.Screen.Pixels)), Sha(FieldOf(game.Field.Screen.Pixels)));
        Assert.Equal(Sha(core.Field.Background.Pixels), Sha(game.Field.Background.Pixels));
    }

    /// <summary>
    /// Spur ton: with sound on the round screen hands the tones of the turns (driver) and of the round (Core) to the output in
    /// the order Core alone gives them.
    /// </summary>
    [Fact]
    public void The_round_screen_passes_the_tones_of_turns_and_round_to_the_output()
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var output = new SoundRecorder();
        var settings = new RoundSettings(10, game.Wind.Value, 0, true, Sound: true, Output: output);
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, [PlayerControl.Computer, PlayerControl.Computer],
            game.Start, () => new bool[Scancode.Count], settings, random,
            new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
            new TurnSettings(Sound: true), _ => null);
        IScreen? current = screen;
        for (var i = 0; i < 100_000 && current is not null; i++)
            current = current.Update(Frame, default);

        var coreRandom = new TurboPascalRandom(0x12345678);
        var core = Game(coreRandom);
        var expected = new SoundRecorder();
        var session = new TurnSession(core.Field, core.Players, new TurnInput(), new TurnSettings(Sound: true), null, coreRandom);
        var round = new RoundPlay(core.Field, core.Players, session, settings with { Output = expected }, coreRandom, core.Start);
        foreach (var _ in round.Play(p =>
        {
            foreach (var w in session.Play(p.Number, PlayerControl.Computer))
            {
                if (w.Kind == TurnWaitKind.Sound)
                    expected.Play(SoundCommand.Sound(w.Value));
                else if (w.Kind == TurnWaitKind.NoSound)
                    expected.Play(SoundCommand.NoSound);
                else if (w.Kind == TurnWaitKind.Delay)
                    expected.Play(SoundCommand.Delay(w.Value));
            }

            return new TurnOutcome();
        }))
        {
        }

        Assert.Null(current);
        Assert.Contains(output.Commands, c => c.Kind == SoundCommandKind.Sound);
        Assert.Equal(expected.Text, output.Text);
    }

    /// <summary>#404 P3-2: one assignment of holds for screens and sound: ES after a palette step, FS after a fall row.</summary>
    [Fact]
    public void A_picture_stands_for_the_delay_of_its_kind()
    {
        var timing = ShotTiming.FromOptions(8, 5);
        Assert.Equal(8, timing.Hold(ShotFrame.Palette).TotalMilliseconds, 0.05);     // and its drawing time (#426)
        Assert.Equal(5, timing.Hold(ShotFrame.Fall).TotalMilliseconds, 0.35);
        Assert.All([ShotFrame.Flight, ShotFrame.Explosion, ShotFrame.Crater],
            k => Assert.Equal(TimeSpan.FromMilliseconds(15), timing.Hold(k)));
        // #420, #422: the delays given out with it decide, longer or shorter; before the first picture only those count.
        Assert.Equal(TimeSpan.FromMilliseconds(5), timing.Hold(ShotFrame.Flight, 5));
        Assert.Equal(0, timing.Hold(ShotFrame.Palette, 0).TotalMilliseconds, 0.05);
        Assert.Equal(2, timing.Hold(ShotFrame.Palette, 2).TotalMilliseconds, 0.05);
        Assert.Equal(TimeSpan.FromMilliseconds(44), timing.Hold(ShotFrame.Flight, 44));
        Assert.Equal(TimeSpan.Zero, timing.Hold(null, null));
        Assert.Equal(TimeSpan.FromMilliseconds(100), timing.Hold(null, 100));
    }

    /// <summary>
    /// #420: Crt.Delay of the firing tone holds the program (O4:01F9–02D1, MIRV O4:1B11–1BE9: 100 ms, laser O4:38A1–3979:
    /// 201 ms), so the picture before the shell or the beam stands that long; without "Effect" (DS:E8B3) the original jumps
    /// over the tone and its delays (O4:01F2, 1B0A, 389A). For the ballistic weapons and the MIRV that is the last picture of
    /// the turn, for the laser the last one of its charging, which has its own Delay(LS div 2) = 2 ms with and without sound.
    /// </summary>
    [Theory]
    [InlineData(1, true, 100)]
    [InlineData(1, false, 0)]
    [InlineData(7, true, 100)]
    [InlineData(7, false, 0)]
    [InlineData(5, true, 203)]
    [InlineData(5, false, 2)]                     // Delay(LS div 2) alone (#422)
    public void The_picture_before_the_shot_stands_as_long_as_the_firing_tone(int weapon, bool sound, int expected)
    {
        var random = new TurboPascalRandom(0x12345678);
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        foreach (var r in records.InOrder)
            r.Account.SetStock(ItemKind.Weapon, weapon, 500);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var held = new bool[Scancode.Count];
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, [PlayerControl.Keyboard, PlayerControl.Keyboard],
            game.Start, () => held, new RoundSettings(10, game.Wind.Value, 0, true, Sound: sound,
                Speeds: new SpeedOptions(8, 5, 8, 5)), random, ShotTiming.FromOptions(8, 5), new TurnSettings(Sound: sound), _ => null);
        var surface = new Surface();
        void Step()
        {
            screen.Update(TimeSpan.FromMilliseconds(1), default);
            screen.Draw(surface);
        }

        while (screen.PlayingBack)
            Step();
        var tank = game.Players[screen.Round.ToMove - 1].Tank;
        tank.Aim(80, 100);
        tank.Weapon = weapon;
        for (var i = 0; i < 100; i++)
            Step();

        // The turn ends with the key; the MIRV asks for pattern and detonation first.
        for (var i = 0; !screen.PlayingBack; i++)
        {
            Assert.True(i < 5000, "the shot is fired");
            Array.Clear(held);
            held[i % 200 < 100 ? Scancode.Space : Scancode.Enter] = i % 100 < 50;
            Step();
        }

        // The shell shows by its mark in the row below the field (O4:11EE–128A). The charging of the laser ends with its
        // brightest colour 254, yellow (O4:35E4–372A); the beam is darker from its first step on.
        const uint yellow = 0xFF00FFFF;
        var laser = weapon == 5;
        bool Marked() => surface.Pixels.AsSpan(191 * surface.Width + 12, 297).ContainsAnyExcept((byte)0);
        int stood = 0, run = 0;
        var charged = false;
        while (screen.PlayingBack && (laser || !Marked()))
        {
            var bright = surface.Palette[254] == yellow;
            run = laser && !(bright && charged) ? 1 : run + 1;
            charged = bright;
            if (!laser || bright)
                stood = run;                      // for the laser that of the last time the colour is reached
            Step();
        }

        Assert.True(screen.PlayingBack || laser, "the shot shows");
        Assert.Equal(expected, stood);
    }

    /// <summary>Notes the frames Core reports to a sound output and the delays with them, per playback (#404 P3-2, #420).</summary>
    private sealed class FrameLog : IFrameSoundOutput
    {
        private List<(ShotFrame? Frame, int? Delays)>? _current;

        public List<List<(ShotFrame? Frame, int? Delays)>> Playbacks { get; } = [];

        public void Play(SoundCommand command)
        {
            if (command.Kind == SoundCommandKind.Delay && _current is not null)
                _current[^1] = _current[^1] with { Delays = (_current[^1].Delays ?? 0) + command.Value };
        }

        public void BeginPlayback() => _current = [(null, null)];

        public void Frame(ShotFrame kind) => _current?.Add((kind, null));

        public void EndPlayback()
        {
            if (_current is not null)
                Playbacks.Add(_current);
            _current = null;
        }
    }

    /// <summary>
    /// #404 P3-2: the desktop sound follows the pictures by the frames Core reports to its output (RoundPlay) and their
    /// holds (<see cref="ShotTiming.Hold(ShotFrame?, int?)"/>); the screen shows the frames it captures itself, with a frame more at the death
    /// start, turn start and round end. Both must give the same time, else the sound drifts from the pictures unnoticed.
    /// Expected: each playback on the screen lasts the holds of the reported frames plus the frame of the next turn start
    /// (or the round end), which the output leaves to the turn. Distinct holds per kind, 1 ms updates. With ES 0 the palette
    /// steps have a Delay(0), which is not the same as none (#426, P3-3).
    /// </summary>
    [Theory]
    [InlineData(8)]
    [InlineData(0)]
    public void The_screen_shows_the_pictures_the_sound_output_waits_for(int explosionSpeed)
    {
        var random = new TurboPascalRandom(0x12345678);
        var game = Game(random);
        var playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
        var view = new PlayfieldTurnView(playfield, Fonts, game.Wind);
        var output = new FrameLog();
        var timing = new ShotTiming(TimeSpan.FromMilliseconds(2), TimeSpan.FromMilliseconds(3), TimeSpan.FromMilliseconds(5));
        var settings = new RoundSettings(10, game.Wind.Value, 0, true, Sound: true, Output: output,
            Speeds: new SpeedOptions(8, 5, explosionSpeed, 5));
        var screen = new PlayfieldRoundScreen(playfield, view, game.Players, [PlayerControl.Computer, PlayerControl.Computer],
            game.Start, () => new bool[Scancode.Count], settings, random, timing, new TurnSettings(Sound: true), _ => null);
        var shown = new List<int>();
        var run = 0;
        IScreen? current = screen;
        for (var i = 0; i < 1_000_000 && current is not null; i++)
        {
            if (screen.PlayingBack)
            {
                run++;
            }
            else if (run > 0)
            {
                shown.Add(run);
                run = 0;
            }

            current = current.Update(TimeSpan.FromMilliseconds(1), default);
        }

        if (run > 0)
            shown.Add(run);

        Assert.Null(current);
        Assert.Contains(output.Playbacks, p => p.Any(f => f.Frame?.Kind == ShotFrameKind.Palette));
        Assert.Contains(output.Playbacks, p => p.Any(f => f.Frame?.Kind == ShotFrameKind.Fall));
        // The first picture (the first turn start) comes before any playback.
        Assert.Equal((int)timing.Tick.TotalMilliseconds, shown[0]);
        // Holds have parts of a millisecond (#422): the screen ends a playback within one update of their sum, the rest of the
        // update before counts for the next one.
        var expected = output.Playbacks.Select(p =>
            (p.Aggregate(TimeSpan.Zero, (t, f) => t + timing.Hold(f.Frame, f.Delays)
                + (f.Frame is { } next ? ShotTiming.Before(next) : TimeSpan.Zero)) + timing.Tick).TotalMilliseconds).ToList();
        Assert.Equal(expected.Count, shown.Count - 1);
        Assert.All(expected.Zip(shown.Skip(1)), x => Assert.InRange(x.Second - x.First, -1.0, 1.0));
    }
}
