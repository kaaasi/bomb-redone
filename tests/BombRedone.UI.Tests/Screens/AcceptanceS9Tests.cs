using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 9, the acceptance game (spur abgleich-s9, docs/analyse/bildvergleich-s9.md): the whole battle replayed in
/// the remake on one random generator (<see cref="S9Battle"/>) with the inputs of the humans from the README ("Züge der
/// Menschen", <see cref="S9Turn"/>), compared picture by picture: the picture before every click and before every shot,
/// every video (field of all frames, first and last frame whole), the ratings, the saved games and the end result. Only
/// RandSeed before the playfield of game 1 and the shop decisions of the computers come from outside the replay (the stars
/// of s9_04 and the saved game s9-1). Pictures and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class AcceptanceS9Tests(ITestOutputHelper output)
{
    /// <summary>RandSeed before O8:0984 of game 1, from the 371 stars of s9_04 (search over all 2^32 values).</summary>
    internal const uint Game1Seed = 0x6BA01211;

    /// <summary>RandSeed before O8:0984 of game 3 from the 405 stars of s9_34; the replay reaches it on its own.</summary>
    internal const uint Game3Seed = 0x5AE424BF;

    /// <summary>Game 1 from left to right (colours 20..24 of s9_04): Lobber, Rifleman, Player 2, Player 1, Twanger.</summary>
    internal static readonly int[] Game1Order = [3, 4, 2, 1, 5];

    /// <summary>Shop decisions +0Eh of Lobber, Rifleman and Twanger, as s9-1-nach-spiel-1 holds them (Random(4) of the init).</summary>
    internal static readonly (int, int, int) Decisions = (1, 3, 4);

    /// <summary>
    /// Video frames with a partner among the remake screens as found when the replay was first run (regression bound; the
    /// frames without a partner were taken while the original drew between two frame points of the remake).
    /// </summary>
    private static readonly Dictionary<int, int> MinMatches = new()
    {
        [9] = 291, [11] = 648, [16] = 287, [18] = 475, [24] = 328, [28] = 202, [30] = 622, [33] = 227, [36] = 439, [44] = 401,
        [46] = 297, [49] = 344, [51] = 442, [63] = 527, [65] = 272, [70] = 272, [72] = 273, [76] = 272, [78] = 254, [81] = 282,
        [83] = 275, [90] = 295, [92] = 251, [95] = 258, [97] = 248, [101] = 260,
    };

    /// <summary>
    /// Where the pointer of the mouse driver stands (it stays visible in the field after the shot of the mouse player, hidden
    /// in keyboard turns); its box is left out of the videos and of the screen after them. At first in the middle.
    /// </summary>
    private (int X, int Y)? _mouse = (159, 99);

    internal static S9Battle Battle() => new(Game1Seed, Game1Order, Decisions);

    /// <summary>The header (rows 0..17) equals the picture outside the cursor box.</summary>
    private static bool HeaderEquals(S9Battle battle, string picture, (int X, int Y)? cursor)
    {
        var (pixels, _) = S7Pictures.Read(picture);
        var ours = battle.Picture();
        return S9Pictures.Differences(pixels[..(320 * 18)], ours[..(320 * 18)], cursor).Count == 0;
    }

    private void AssertPicture(int number, S9Battle battle, (int X, int Y)? cursor) =>
        S9Pictures.AssertScreen(S9Turn.File(number), battle.Picture(), battle.Screen.Dac, cursor, output);

    private static (int X, int Y)? Fire(S9Turn turn) => turn.FireAt is { } f ? (f.X - 1, f.Y - 1) : null;

    /// <summary>The keys of a keyboard turn group by group; the header values before the shot must result.</summary>
    private static void Type(S9Battle battle, S9Turn turn)
    {
        foreach (var keys in turn.Keys)
            battle.Key(keys.Scancode, keys.Steps);
        if (turn.Aim is { } aim)
        {
            var tank = battle.Players[battle.ToMove - 1].Tank;
            Assert.Equal(aim, (tank.Angle, tank.Power, tank.Direction));
        }
    }

    /// <summary>
    /// One turn of a human: with <paramref name="compare"/> the picture before each click and before the shot; the clicks
    /// (presses on a number held until the header shows the picture after them), the keys, the shot with the computers after
    /// it; the remake screens of the shot for its video.
    /// </summary>
    private List<byte[]> Play(S9Battle battle, S9Turn turn, bool compare)
    {
        output.WriteLine($"--- {turn}");
        Assert.Equal(turn.Player, battle.Records[battle.ToMove].Account.Number);
        var clicks = turn.Clicks.Where(c => c.Kind != S9ClickKind.CaughtByDosBox).ToArray();
        for (var i = 0; i < clicks.Length; i++)
        {
            var click = clicks[i];
            if (compare)
                AssertPicture(click.Picture, battle, click.Driver);
            var (x, y) = click.Driver;
            if (click.Kind == S9ClickKind.Direction)
            {
                battle.Click(x, y, click.Buttons);
                continue;
            }

            var (next, cursor) = i + 1 < clicks.Length ? (clicks[i + 1].Picture, clicks[i + 1].Driver) : (turn.Before, Fire(turn));
            var polls = battle.HoldUntil(x, y, click.Buttons, () => HeaderEquals(battle, S9Turn.File(next), cursor));
            output.WriteLine($"picture {click.Picture}: held {polls} polls");
        }

        Type(battle, turn);
        if (compare)
            AssertPicture(turn.Before, battle, Fire(turn));
        var screens = new List<byte[]> { battle.ScreenNow() };
        battle.Fire(compare ? _ => screens.Add(battle.ScreenNow()) : null, Fire(turn));
        _mouse = Fire(turn) ?? _mouse;
        return screens;
    }

    /// <summary>
    /// The video of a shot: its first frame is the picture before the shot (s9_28 and s9_33 start later, inside the turns of
    /// the computers or the set-up of the field), every frame is looked up among the remake screens, and – unless the round
    /// ended – its last frame is the whole screen at the start of the next human turn.
    /// </summary>
    private S7Pictures.VideoResult AssertVideo(int number, List<byte[]> screens, S9Battle battle)
    {
        var video = S9Pictures.Video(S9Turn.File(number), screens, _mouse, output);
        Assert.True(video.Matches.Count >= MinMatches[number], $"{video.Matches.Count} matches");
        if (number == 28)
            Assert.Equal(0, video.Matches[0].Video);
        else if (number != 33)
            Assert.Equal((0, 0), video.Matches[0]);
        if (battle.Over)
            return video;
        var diff = S9Pictures.Differences(video.Video[^1].Pixels, battle.Picture(), _mouse);
        output.WriteLine($"{video.Name} last frame against the next turn: {diff.Count} pixels differ");
        Assert.Empty(diff);
        Assert.Equal(video.Frames - 1, video.Matches[^1].Video);
        return video;
    }

    /// <summary>The turns of the humans in game <paramref name="game"/>, compared or only played; the last video ends with the rating.</summary>
    private void PlayGame(S9Battle battle, int game, bool compare)
    {
        foreach (var turn in S9Turn.All.Where(t => t.Game == game))
        {
            var screens = Play(battle, turn, compare);
            if (!compare)
                continue;
            var video = AssertVideo(turn.Video, screens, battle);
            if (!battle.Over)
                continue;
            battle.EndRound();
            S7Pictures.AssertStatusFrame(video, battle.Records.InOrder.Select(r => r.Account), game, S9Battle.Games, output);
        }

        Assert.True(battle.Over);
        if (!compare)
            battle.EndRound();
    }

    /// <summary>Game 1 (s9_04 … s9_24) and its round end.</summary>
    private S9Battle Game1(bool compare)
    {
        var battle = Battle();
        battle.StartGame(Game1Seed);
        Assert.Equal((-33, 3), (battle.Round.Wind.Value, battle.Round.Start.Player));
        battle.ToHuman();
        if (compare)
            AssertPicture(4, battle, (159, 99));
        PlayGame(battle, 1, compare);
        return battle;
    }

    /// <summary>Game 2 after the shop: s9_27, s9_28 (computers up to Player 1), then the turn of Player 1 (s9_29, s9_30).</summary>
    private void Game2(S9Battle battle, bool compare)
    {
        battle.Shop();
        var screens = new List<byte[]>();
        battle.StartGame(screen: compare ? _ => screens.Add(battle.ScreenNow()) : null);
        Assert.Equal((-17, 2), (battle.Round.Wind.Value, battle.Round.Start.Player));
        Assert.Equal([4, 5, 3, 1, 2], battle.Records.InOrder.Select(r => r.Account.Number));
        battle.ToHuman(compare ? _ => screens.Add(battle.ScreenNow()) : null);
        if (compare)
        {
            AssertDeathOfPlayer2(screens);
            var video = AssertVideo(28, screens, battle);
            Assert.Equal(video.Frames, video.Matches.Count);
        }

        PlayGame(battle, 2, compare);
    }

    /// <summary>
    /// s9_27 is not a screen between two frame points of the remake but one inside the end of the death picture of Player 2
    /// (O5:08D1–09E9): the rings are back, the tanks drawn, but the splinters in the tank colour (index 24) and the name in the
    /// header are still there – they go with the restore of the tank colour (U431:05C4) at the end. The picture equals the
    /// screen after the picture in every pixel except those of colour 24 the screen before it still had.
    /// </summary>
    private void AssertDeathOfPlayer2(List<byte[]> screens)
    {
        var (picture, _) = S7Pictures.Read(S9Turn.File(27));
        var after = screens.FindIndex(s => S9Pictures.Differences(picture, s, _mouse).All(d => d.Picture == 24 && d.Ours != 24));
        Assert.True(after > 0, "No screen after the death picture of Player 2.");
        var diff = S9Pictures.Differences(picture, screens[after], _mouse);
        output.WriteLine($"s9_27: screen {after} of {screens.Count}, {diff.Count} pixels of colour 24 still in the picture");
        Assert.NotEmpty(diff);
        Assert.All(diff, d => Assert.Equal(24, screens[after - 1][d.Y * 320 + d.X]));
    }

    /// <summary>Game 3 (s9_33 … s9_101): RandSeed of the replay equals that of the stars of s9_34.</summary>
    private void Game3(S9Battle battle, bool compare)
    {
        battle.Shop();
        var screens = new List<byte[]>();
        battle.StartGame(screen: compare ? _ => screens.Add(battle.ScreenNow()) : null);
        Assert.Equal(Game3Seed, battle.SeedBeforeField);
        Assert.Equal((15, 4), (battle.Round.Wind.Value, battle.Round.Start.Player));
        Assert.Equal([3, 2, 4, 1, 5], battle.Records.InOrder.Select(r => r.Account.Number));
        battle.ToHuman(compare ? _ => screens.Add(battle.ScreenNow()) : null);
        if (compare)
        {
            var video = AssertVideo(33, screens, battle);
            AssertTankFalls(video, screens[0], battle);
            AssertPicture(34, battle, null);
        }

        PlayGame(battle, 3, compare);
    }

    /// <summary>
    /// s9_33 starts about half a second before s9_34 (README): its first frames show the tank of record 5 (Twanger) still
    /// falling onto the terrain while the playfield is set up (O8:1118, no frame point in the remake); they differ from the
    /// finished field only in the column of that tank.
    /// </summary>
    private void AssertTankFalls(S7Pictures.VideoResult video, byte[] start, S9Battle battle)
    {
        var first = video.Matches[0].Video;
        Assert.InRange(first, 1, 20);
        var x = battle.Field.Tanks[4].X;
        for (var v = 0; v < first; v++)
        {
            var diff = S7Pictures.Differences(video.Video[v].Pixels, start).Where(d => d.Y >= 28).ToList();
            output.WriteLine($"{video.Name} frame {v}: {diff.Count} pixels of the field differ, x {diff.Min(d => d.X)}..{diff.Max(d => d.X)}");
            Assert.All(diff, d => Assert.InRange(d.X, x - 8, x + 8));
        }
    }

    /// <summary>What a record holds for the comparison with a saved game (all fields the round and the rating change).</summary>
    private static string Describe(BattlePlayer r)
    {
        var a = r.Account;
        var stocks = string.Join(",", Enumerable.Range(0, 18).Select(w => a.Stock(ItemKind.Weapon, w)))
            + "|" + a.Stock(ItemKind.Guidance, 0) + "," + a.Stock(ItemKind.Guidance, 1)
            + "|" + string.Join(",", Enumerable.Range(0, 3).Select(d => a.Stock(ItemKind.Defense, d)));
        return $"{a.Number} {a.Name} control {r.Control} score {a.Score} wins {a.Wins} spent {a.Spent} weapon {r.Weapon} " +
            $"guidance {r.Guidance}/{r.GuidanceTarget} started {r.RoundsStarted} hits {r.Hits} kills {r.Kills} sum {r.RoundSum} " +
            $"turns {r.Turns} alive {r.Alive} decision {r.Computer?.Decision} stock {stocks}";
    }

    /// <summary>The records of the replay equal those of the saved game in order and every field.</summary>
    private void AssertRecords(BattleRecords ours, string save)
    {
        var saved = S7Saves.Load(save).Records.InOrder.Select(Describe).ToList();
        var replayed = ours.InOrder.Select(Describe).ToList();
        foreach (var line in replayed)
            output.WriteLine(line);
        Assert.Equal(saved, replayed);
    }

    /// <summary>The rating of the records (buttons, games played) equals the picture except the cursor; DAC of lines and texts.</summary>
    private void AssertRating(int number, BattleRecords records, int played)
    {
        var screen = new ScoreScreen(S7Pictures.Fonts(),
            [.. records.InOrder.Select(r => new ScoreLine(r.Account, S7Pictures.Color(r.Account.Number)))], played, S9Battle.Games,
            buttons: true, (_, _, _) => null);
        S9Pictures.AssertMenu(S9Turn.File(number), S8Pictures.Pixels(screen), output, screen.Dac.ToArray());
    }

    /// <summary>
    /// The saved game, loaded like "Load Game", shows the rating of the picture; S opens the dialog "SAVE GAME" of the next
    /// picture (proposal GAME1 both times, README).
    /// </summary>
    private void AssertSaved(string save, int rating, int dialog)
    {
        var loaded = S8Pictures.Load(save);
        var first = Assert.IsType<ScoreScreen>(loaded.First);
        S9Pictures.AssertMenu(S9Turn.File(rating), S8Pictures.Pixels(first), output, first.Dac.ToArray());
        var screen = Assert.IsType<SaveDialog>(S8Pictures.Press(first, StatisticProbeTests.Key("S")));
        S9Pictures.AssertMenu(S9Turn.File(dialog), S8Pictures.Pixels(screen), output, screen.Dac.ToArray());
    }

    /// <summary>The stars of the first pictures of games 1 and 3 give RandSeed before the playfield: every star of the seed shows.</summary>
    [GameDataTheory]
    [InlineData(4, Game1Seed, 371)]
    [InlineData(34, Game3Seed, 405)]
    public void Stars_give_RandSeed_before_the_playfield(int number, uint seed, int count)
    {
        var (picture, _) = S7Pictures.Read(S9Turn.File(number));
        var random = new TurboPascalRandom(seed);
        var stars = new Dictionary<int, int>();
        var n = random.Next(500) + 250;
        for (var i = 0; i < n; i++)
        {
            var x = random.Next(299) + 11;
            var y = random.Next(159) + 31;
            stars[y * 320 + x] = random.Next(20) + 30;
        }

        Assert.Equal(count, n);
        // Under the terrain and the tanks a star is covered; on the sky it shows in its colour.
        Assert.All(stars, s => Assert.True(picture[s.Key] == s.Value || picture[s.Key] is not (0 or (>= 30 and < 50))));
        var unexplained = Enumerable.Range(320 * 28, 320 * 165).Count(i => picture[i] is >= 30 and < 50 && !stars.ContainsKey(i));
        Assert.Equal(0, unexplained);
    }

    /// <summary>
    /// Game 1 (s9_04 … s9_24): the round start, five turns of the humans with all clicks, the turns of the computers between
    /// them up to the end of the round; the last frame of s9_24 is the rating.
    /// </summary>
    [GameDataFact]
    public void Game_1_matches_s9_04_to_s9_24() => Game1(compare: true);

    /// <summary>
    /// After game 1: the records equal s9-1-nach-spiel-1 (scores, wins, stocks, counters, decisions), the rating s9_25 from
    /// the records and from the loaded saved game, the dialog s9_26.
    /// </summary>
    [GameDataFact]
    public void Rating_and_save_after_game_1_match_s9_25_and_s9_26()
    {
        var battle = Game1(compare: false);
        AssertRecords(battle.Records, "s9-1-nach-spiel-1.TWS");
        AssertRating(25, battle.Records, 1);
        AssertSaved("s9-1-nach-spiel-1.TWS", 25, 26);
    }

    /// <summary>
    /// Game 2 (s9_27 … s9_32): the shop of the computers (Lobber buys the Mark II Incinerator), the shuffle and the round on the running RandSeed,
    /// the computers up to Player 1, his turn to the end of the round; records, rating and dialog as saved.
    /// </summary>
    [GameDataFact]
    public void Game_2_matches_s9_27_to_s9_32()
    {
        var battle = Game1(compare: false);
        Game2(battle, compare: true);
        AssertRecords(battle.Records, "s9-2-nach-spiel-2.TWS");
        AssertRating(31, battle.Records, 2);
        AssertSaved("s9-2-nach-spiel-2.TWS", 31, 32);
    }

    /// <summary>
    /// Game 3 (s9_33 … s9_101) with 18 turns of the humans, the final rating s9_102 (also the last frame of s9_101) and the
    /// end result in text mode s9_105.
    /// </summary>
    [GameDataFact]
    public void Game_3_and_the_end_match_s9_33_to_s9_105()
    {
        var battle = Game1(compare: false);
        Game2(battle, compare: false);
        Game3(battle, compare: true);
        AssertRating(102, battle.Records, 3);
        var results = ScoreResults.Build(battle.Records.InOrder.Select(r => r.Account), S9Battle.Games + 1);
        S9Pictures.AssertTextScreen(S9Turn.File(105), results, output);
    }
}
