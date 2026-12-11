using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;
using BombRedone.UI.Tests.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Mass Kill (Ctrl+M) in a round (spur bilder-s5, finding of s5_51, docs/analyse/bildvergleich-s5.md section 4): the
/// keyboard handler opens the query U431:0A6F, Y sets +23h = 0 for all records (U431:0A04), the round ends after the next
/// shot with nobody alive. Synthetic fonts, no original data.
/// </summary>
public sealed class PlayfieldMassKillS5Tests
{
    // Scan codes of the held-key table DS:452A (Ctrl 1Dh, M 32h, Y 15h, N 31h).
    private const int Ctrl = 0x1D, M = 0x32, Y = 0x15, N = 0x31;

    private static readonly MenuFonts Fonts = new(
        BgiFont.Parse(SyntheticFont.Build("EURO", 32, [new SyntheticFont.Glyph(4)])),
        BgiFont.Parse(SyntheticFont.Build("LITT", 32, [new SyntheticFont.Glyph(4)])),
        new BitmapFont(new byte[256 * 8]));

    private static readonly TimeSpan Frame = TimeSpan.FromMilliseconds(16);

    private sealed class Round
    {
        public readonly bool[] Held = new bool[Scancode.Count];
        public int? Winner;
        public bool Over;

        public Round()
        {
            var random = new TurboPascalRandom(0x12345678);
            var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
                new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
            RoundGame.InitializeRecords(records);
            var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
            Players = game.Players;
            Playfield = new PlayfieldScreen(Fonts, game.Field, game.Wind, game.Players.Select(p => p.Name).ToArray());
            var view = new PlayfieldTurnView(Playfield, Fonts, game.Wind);
            Screen = new PlayfieldRoundScreen(Playfield, view, game.Players, [PlayerControl.Keyboard, PlayerControl.Keyboard],
                game.Start, () => Held, new RoundSettings(10, game.Wind.Value, 0, true), random,
                new ShotTiming(TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1), TimeSpan.FromMilliseconds(1)),
                new TurnSettings(), w =>
                {
                    Winner = w;
                    Over = true;
                    return null;
                });
        }

        public IReadOnlyList<TurnPlayer> Players { get; }

        public PlayfieldScreen Playfield { get; }

        public PlayfieldRoundScreen Screen { get; }

        /// <summary>Holds the keys for one update, then releases them for another.</summary>
        public void Press(params int[] keys)
        {
            foreach (var k in keys)
                Held[k] = true;
            Screen.Update(Frame, default);
            Array.Clear(Held);
            Screen.Update(Frame, default);
        }
    }

    [Fact]
    public void Ctrl_M_opens_the_query_over_the_screen()
    {
        var round = new Round();
        round.Screen.Update(Frame, default);
        var before = round.Playfield.Screen.Pixels.ToArray();

        round.Press(Ctrl, M);

        // [ORIGINAL] U431:0ABC–0B3D: Bar (85, 75)–(235, 125) in colour 0, rectangles in colour 13.
        Assert.Equal(13, round.Playfield.Screen[85, 75]);
        Assert.Equal(13, round.Playfield.Screen[87, 77]);
        Assert.Equal(13, round.Playfield.Screen[235, 125]);
        Assert.Equal(0, round.Playfield.Screen[86, 76]);

        round.Press(N);
        Assert.Equal(before, round.Playfield.Screen.Pixels.ToArray());
        Assert.All(round.Players, p => Assert.True(p.Tank.Active));
    }

    [Fact]
    public void Yes_kills_everybody_and_the_round_ends_after_the_next_shot_without_a_winner()
    {
        var round = new Round();
        round.Screen.Update(Frame, default);
        round.Press(Ctrl, M);
        round.Press(Y);
        Assert.All(round.Players, p => Assert.False(p.Tank.Active));
        Assert.False(round.Over);

        round.Press(Scancode.Space);
        for (var i = 0; i < 100_000 && !round.Over; i++)
            round.Screen.Update(Frame, default);

        Assert.True(round.Over);
        Assert.Equal(0, round.Winner);
    }
}
