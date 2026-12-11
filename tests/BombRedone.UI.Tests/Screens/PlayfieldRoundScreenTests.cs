using System.Security.Cryptography;
using BombRedone.Core.Battle;
using BombRedone.Core.Computer;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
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
}
