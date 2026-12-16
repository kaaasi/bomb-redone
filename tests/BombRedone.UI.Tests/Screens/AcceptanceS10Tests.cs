using BombRedone.Core.Graphics;
using BombRedone.Core.Numerics;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// DOSBox session 10, the any-time keys and the program end (spur abgleich-s10, docs/analyse/bildvergleich-s10.md): the
/// round of Player 1 against Mr. Stupid replayed on one random generator (<see cref="S10Battle"/>) with the any-time keys
/// of the recording, compared picture by picture. Only RandSeed before the playfield comes from outside the replay (the
/// stars of s10_04). Pictures and videos are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class AcceptanceS10Tests(ITestOutputHelper output)
{
    /// <summary>RandSeed before O8:0984, from the 651 stars of s10_04 (search over all 2^32 values).</summary>
    internal const uint Seed = 0xFEB15D5B;

    /// <summary>The file of picture or video <paramref name="number"/> of session 10 (s10_NN_…).</summary>
    internal static string File(int number)
    {
        var folder = Path.GetDirectoryName(PlayfieldSession.PicturePath("s10_01_hauptmenue-players2-games1.png"))!;
        return Path.GetFileName(Directory.GetFiles(folder, $"s10_{number:00}_*").Single());
    }

    private void AssertPicture(int number, S10Battle battle) =>
        S9Pictures.AssertScreen(File(number), battle.Picture(), battle.Screen.Dac, null, output);

    /// <summary>The round up to the first input poll of Player 1 (s10_04).</summary>
    private static S10Battle Start()
    {
        var battle = new S10Battle(Seed);
        battle.StartGame(Seed);
        battle.ToHuman();
        return battle;
    }

    /// <summary>The stars of s10_04 give RandSeed before the playfield: every star of the seed shows, no other one.</summary>
    [GameDataFact]
    public void Stars_give_RandSeed_before_the_playfield()
    {
        var (picture, _) = S7Pictures.Read(File(4));
        var random = new TurboPascalRandom(Seed);
        var stars = new Dictionary<int, int>();
        var n = random.Next(500) + 250;
        for (var i = 0; i < n; i++)
        {
            var x = random.Next(299) + 11;
            var y = random.Next(159) + 31;
            stars[y * 320 + x] = random.Next(20) + 30;
        }

        Assert.Equal(651, n);
        Assert.All(stars, s => Assert.True(picture[s.Key] == s.Value || picture[s.Key] is not (0 or (>= 30 and < 50))));
        var unexplained = Enumerable.Range(320 * 28, 320 * 165).Count(i => picture[i] is >= 30 and < 50 && !stars.ContainsKey(i));
        Assert.Equal(0, unexplained);
    }

    /// <summary>s10_04 and s10_05: the first picture of the round, Player 1 on turn, wind 45 ←.</summary>
    [GameDataFact]
    public void Round_start_matches_s10_04_and_s10_05()
    {
        var battle = Start();
        output.WriteLine($"wind {battle.Round.Wind.Value}, start {battle.Round.Start.Player}, to move {battle.ToMove}");
        Assert.Equal((-45, 1), (battle.Round.Wind.Value, battle.ToMove));
        AssertPicture(4, battle);
        AssertPicture(5, battle);
    }

    /// <summary>
    /// s10_06 and s10_07: Ctrl+P shows the window "Game Status" over the round (Effect YES, Fly NO, Background Stars, Game 1
    /// of 1, walls and wind of the round); Enter closes it and the screen is the one before (the window names no key,
    /// U431:1660 waits for Esc, Enter, Space or a button).
    /// </summary>
    [GameDataFact]
    public void Ctrl_P_window_and_closing_match_s10_06_and_s10_07()
    {
        var battle = Start();
        var window = battle.StatusWindow();
        S9Pictures.AssertScreen(File(6), window.Screen.Pixels.ToArray(), window.Dac, null, output);
        var after = window.Update(TimeSpan.Zero, new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Enter] });
        Assert.Same(window, after);
        Assert.Null(window.Update(TimeSpan.Zero, ScreenInput.None));
        Assert.Equal(battle.Picture(), window.Saved.Pixels);
        AssertPicture(7, battle);
    }

    /// <summary>
    /// DAC 30..49 of a Stars picture is a window of the rotation buffer <paramref name="buffer"/> (30 entries, doubled) at a
    /// position 0..19 (the picture fixes no step of the rotor); returns the positions that fit.
    /// </summary>
    private static List<int> Windows(byte[] palette, byte[] buffer) =>
        [.. Enumerable.Range(0, 20).Where(p => Enumerable.Range(0, 60).All(i => palette[90 + i] == (byte)(buffer[3 * p + i] << 2 | buffer[3 * p + i] >> 4)))];

    /// <summary>
    /// A picture after Ctrl+R: all pixels equal, the DAC of every used colour outside the stars 30..49 equal, DAC 30..49 a
    /// window of the buffer the rotation runs on (<see cref="Windows"/>).
    /// </summary>
    private void AssertAfterCtrlR(int number, S10Battle battle)
    {
        var (pixels, palette) = S7Pictures.Read(File(number));
        var diff = S9Pictures.Differences(pixels, battle.Picture(), null);
        var dac = battle.Screen.Dac.ToArray();
        var colours = pixels.Select(p => (int)p).Distinct().Where(c => c is < 30 or >= 50)
            .Where(c => !palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.AsSpan(3 * c, 3)))).ToList();
        var windows = Windows(palette, battle.Rotation.Get().Buffer!);
        output.WriteLine($"{File(number)}: {diff.Count} pixels differ " +
            string.Join(" ", diff.Take(16).Select(d => $"({d.X},{d.Y}) {d.Picture}/{d.Ours}")) +
            $", colours differing {string.Join(",", colours)}, windows {string.Join(",", windows)}");
        Assert.Empty(diff);
        Assert.Empty(colours);
        Assert.NotEmpty(windows);
    }

    /// <summary>
    /// s10_08 and s10_09: Ctrl+R in the turn of Player 1 draws nine Random(64) from the game generator (U431:000C): DAC
    /// 50..59 of s10_09 are the new gradient exactly, DAC 30..49 a window of the new buffer the rotation runs on; s10_08
    /// still shows the stars buffer of the round start.
    /// </summary>
    [GameDataFact]
    public void Ctrl_R_colours_match_s10_08_and_s10_09()
    {
        var battle = Start();
        AssertPicture(8, battle);
        var (_, before) = S7Pictures.Read(File(8));
        var old = battle.Rotation.Get().Buffer!;
        output.WriteLine($"s10_08: windows {string.Join(",", Windows(before, old))}, RandSeed {battle.Seed:X8}");
        Assert.NotEmpty(Windows(before, old));

        battle.NewColors();
        var (pixels, after) = S7Pictures.Read(File(9));
        var buffer = battle.Rotation.Get().Buffer!;
        var dac = battle.Screen.Dac.ToArray();
        var fifty = Enumerable.Range(150, 30).Where(i => after[i] != (byte)(dac[i] << 2 | dac[i] >> 4)).ToList();
        output.WriteLine($"s10_09: windows {string.Join(",", Windows(after, buffer))}, DAC 50..59 bytes differing {fifty.Count}");
        Assert.Empty(fifty);
        Assert.NotEmpty(Windows(after, buffer));
        Assert.Empty(S9Pictures.Differences(pixels, battle.Picture(), null));
    }

    /// <summary>
    /// Keys of Player 1 one step each until the header shows <paramref name="angle"/> and <paramref name="power"/> (the
    /// README gives the values only; with direction right Left raises the angle, Down lowers the power).
    /// </summary>
    private static void Aim(S10Battle battle, int angle, int power)
    {
        var tank = battle.Players[0].Tank;
        while (tank.Angle != angle)
            battle.Key(tank.Angle < angle ? Core.Turn.Scancode.Left : Core.Turn.Scancode.Right);
        while (tank.Power != power)
            battle.Key(tank.Power < power ? Core.Turn.Scancode.Up : Core.Turn.Scancode.Down);
        Assert.Equal((angle, power, 1), (tank.Angle, tank.Power, tank.Direction));
    }

    /// <summary>A shot of Player 1 with the screens of the remake for its video and the tones up to the turn of Mr. Stupid.</summary>
    private (List<byte[]> Screens, List<Core.Sound.SoundCommand> Tones) Fire(S10Battle battle)
    {
        var screens = new List<byte[]> { battle.ScreenNow() };
        var first = battle.Sound.Commands.Count;
        int? last = null;
        battle.Fire(kind =>
        {
            screens.Add(battle.ScreenNow());
            if (kind == "TurnStart")
                last ??= battle.Sound.Commands.Count;
        });
        last ??= battle.Sound.Commands.Count;
        return (screens, [.. battle.Sound.Commands.Skip(first).Take(last.Value - first)]);
    }

    /// <summary>
    /// The frames without a partner: per frame the pixels of the field (8..312 × 28..192) whose value no remake screen
    /// between the partners before and after it holds at that place (a frame taken while the original drew between two
    /// frame points of the remake has none); returns the largest count.
    /// </summary>
    private int Between(S7Pictures.VideoResult video, List<byte[]> screens)
    {
        var worst = 0;
        var matched = video.Matches.ToDictionary(m => m.Video, m => m.Remake);
        for (var v = 0; v < video.Frames; v++)
        {
            if (matched.ContainsKey(v))
                continue;
            var before = video.Matches.Where(m => m.Video < v).Select(m => m.Remake).DefaultIfEmpty(0).Max();
            var after = video.Matches.Where(m => m.Video > v).Select(m => m.Remake).DefaultIfEmpty(screens.Count - 1).Min();
            var frame = video.Video[v].Pixels;
            var count = 0;
            var list = new List<string>();
            int minX = 320, maxX = -1, minY = 200, maxY = -1;
            for (var y = 28; y <= 192; y++)
            {
                for (var x = 8; x <= 312; x++)
                {
                    var i = y * 320 + x;
                    var ok = false;
                    for (var k = before; k <= after && !ok; k++)
                        ok = screens[k][i] == frame[i];
                    if (ok)
                        continue;
                    count++;
                    if (count <= 10)
                        list.Add($"({x},{y}) {frame[i]}/{screens[before][i]}");
                    (minX, maxX, minY, maxY) = (Math.Min(minX, x), Math.Max(maxX, x), Math.Min(minY, y), Math.Max(maxY, y));
                }
            }

            if (count > 0)
                output.WriteLine($"{video.Name} frame {v}: screens {before}..{after}, {count} pixels unexplained in ({minX},{minY})-({maxX},{maxY}) {string.Join(" ", list)}");
            worst = Math.Max(worst, count);
        }

        return worst;
    }

    /// <summary>
    /// The PCM of a DOSBox video (chunks 01wb: 16 bit, stereo, 44100 Hz), left channel. The videos never enter the
    /// repository (AGENTS.md 2.1).
    /// </summary>
    private static short[] Audio(string name)
    {
        var data = System.IO.File.ReadAllBytes(PlayfieldSession.PicturePath(name));
        var pcm = new List<short>();
        Walk(12, data.Length);
        return [.. pcm];

        void Walk(int start, int end)
        {
            for (var p = start; p + 8 <= end;)
            {
                var id = System.Text.Encoding.ASCII.GetString(data, p, 4);
                var size = BitConverter.ToInt32(data, p + 4);
                if (id is "LIST" or "RIFF")
                    Walk(p + 12, Math.Min(end, p + 8 + size));
                else if (id == "01wb")
                {
                    for (var i = 0; i + 3 < size; i += 4)
                        pcm.Add(BitConverter.ToInt16(data, p + 8 + i));
                }

                p += 8 + size + (size & 1);
            }
        }
    }

    /// <summary>Frequency of each 5 ms window of <paramref name="pcm"/> from its zero crossings around the mean (0: silent).</summary>
    private static List<int> Frequencies(short[] pcm)
    {
        const int window = 44100 / 200;
        var result = new List<int>();
        for (var start = 0; start + window <= pcm.Length; start += window)
        {
            var part = pcm.AsSpan(start, window);
            var mean = 0.0;
            foreach (var v in part)
                mean += v;
            mean /= window;
            var crossings = 0;
            for (var i = 1; i < window; i++)
            {
                if (part[i - 1] - mean < 0 != part[i] - mean < 0)
                    crossings++;
            }

            result.Add(crossings * 100);
        }

        return result;
    }

    /// <summary>
    /// The whole round as recorded (README "Züge"): Ctrl+P and Enter, Ctrl+R, F3/F4 (no Random, no picture of the field),
    /// shot 1 after Ctrl+S (sound off), shot 2 after the second Ctrl+S, shot 3 (keys 1, Enter, Tab before it change
    /// nothing of the game), shot 4 ends the round. With <paramref name="check"/> the pictures, videos and tones of the
    /// shots are compared.
    /// </summary>
    private S10Battle Play(bool check, bool ctrlR = true)
    {
        var battle = Start();
        if (ctrlR)
            battle.NewColors();
        Aim(battle, 44, 400);
        if (check)
            AssertAfterCtrlR(12, battle);
        battle.SoundSwitch();
        Assert.False(battle.SoundEffects);
        var (screens, tones) = Fire(battle);
        if (check)
            AssertShot(13, screens, tones, sound: false);
        Aim(battle, 44, 300);
        battle.SoundSwitch();
        Assert.True(battle.SoundEffects);
        if (check)
            AssertAfterCtrlR(14, battle);
        (screens, tones) = Fire(battle);
        if (check)
            AssertShot(15, screens, tones, sound: true);
        Aim(battle, 44, 200);
        Fire(battle);
        Assert.False(battle.Over);
        Aim(battle, 44, 248);
        Fire(battle);
        Assert.True(battle.Over);
        battle.EndRound();
        return battle;
    }

    /// <summary>
    /// The video of a shot of Player 1 up to the start of the turn of Mr. Stupid: the first frame is the picture before the
    /// shot, the last one has a partner; a frame without one shows the ball (colour 19) and its marks on the inner frame
    /// lines (colour 13) between two frame points of the remake, or the barrel of Mr. Stupid while it turns – at most 9
    /// pixels of the field no remake screen around it holds. The tones: with Effect off the remake plays none and the sound
    /// track is silent; with Effect on both start with the rising sweep of the launch (up to 2111 Hz), then the tones of
    /// the impact. Their timing is not compared (the remake plays Core's tones by its own clock, A111).
    /// </summary>
    private void AssertShot(int number, List<byte[]> screens, List<Core.Sound.SoundCommand> tones, bool sound)
    {
        var video = S9Pictures.Video(File(number), screens, null, output);
        Assert.Equal((0, 0), video.Matches[0]);
        Assert.Equal(video.Frames - 1, video.Matches[^1].Video);
        Assert.True(video.Matches.Count * 2 >= video.Frames, $"{video.Matches.Count} of {video.Frames} frames matched");
        Assert.InRange(Between(video, screens), 0, 9);

        var hz = tones.Where(t => t.Kind == Core.Sound.SoundCommandKind.Sound).Select(t => t.Value).ToList();
        var pcm = Audio(File(number));
        output.WriteLine($"{File(number)}: {hz.Count} tones of the remake ({string.Join(" ", tones.Take(30))} …), " +
            $"{pcm.Count(v => v != 0)} of {pcm.Length} samples not 0");
        if (!sound)
        {
            Assert.Empty(hz);
            Assert.All(pcm, v => Assert.Equal(0, v));
            return;
        }

        Assert.Equal([111, 222, 333, 444, 555, 666, 777, 888, 999, 1111, 1333, 1777, 2111], hz.Take(13));
        var windows = Frequencies(pcm);
        // The sweep in the sound track: the first window above 300 Hz starts a run that climbs past 1900 Hz within 30
        // windows (150 ms; the remake's sweep lasts 103 ms of delays) and stays below 2400 Hz.
        var first = windows.FindIndex(f => f > 300);
        var sweep = windows.Skip(first).Take(30).ToList();
        output.WriteLine($"sweep from {first * 5} ms: {string.Join(" ", sweep)}");
        Assert.True(first > 0);
        Assert.Contains(sweep, f => f >= 1900);
        Assert.All(sweep.TakeWhile(f => f > 0), f => Assert.InRange(f, 300, 2400));

        // Then the impact (Impact O6:0305 ff.: Random(500) + 500, + 250, + 3 …, only with Effect on): tones from 250 to
        // 1000 Hz in both; the turn of Mr. Stupid after it (its power tones 1500/2500 Hz) is not part of the remake's list.
        var impact = hz.Skip(13).ToList();
        var after = windows.Skip(first + sweep.FindIndex(f => f >= 1900)).SkipWhile(f => f > 0).ToList();
        output.WriteLine($"impact: {impact.Count} tones {impact.Min()}..{impact.Max()} Hz; sound track after the sweep: " +
            string.Join(" ", after.Where(f => f > 0).Take(40)));
        Assert.NotEmpty(impact);
        Assert.All(impact, f => Assert.InRange(f, 3, 999));
        Assert.True(after.Count(f => f is >= 250 and <= 1000) >= 10);
    }

    /// <summary>
    /// s10_12 to s10_15: Ctrl+S before shot 1 (sound off), again before shot 2 (on). Pictures before the shots (with the
    /// turn of Mr. Stupid between them), the videos and their sound tracks.
    /// </summary>
    [GameDataFact]
    public void Shots_without_and_with_sound_match_s10_12_to_s10_15() => Play(check: true);

    /// <summary>
    /// The nine Random(64) of Ctrl+R belong to the game generator: without them the turn of Mr. Stupid after shot 1 comes
    /// out different and s10_14 does not match.
    /// </summary>
    [GameDataFact]
    public void Without_Ctrl_R_the_turn_of_Mr_Stupid_differs_from_s10_14()
    {
        var battle = Start();
        Aim(battle, 44, 400);
        battle.SoundSwitch();
        Fire(battle);
        Aim(battle, 44, 300);
        var (pixels, _) = S7Pictures.Read(File(14));
        var diff = S9Pictures.Differences(pixels, battle.Picture(), null);
        output.WriteLine($"without Ctrl+R: {diff.Count} pixels differ from s10_14");
        Assert.NotEmpty(diff);
    }

    /// <summary>
    /// F3 three times, then F4 six times (s10_10, s10_11): DS:E8C2 0 (Cycle Delay of standard.CFG) → 3 → 0. The rotation of
    /// the stars steps every 3 ticks of INT 1Ch, then every tick: F4 stops at 0 (UC02:03AF), it does not wrap to 255
    /// ticks. Measured over the frames of each video (70 Hz) as the mean time between two steps of the window
    /// (<see cref="Windows"/>), against the remake's rotation with those speeds.
    /// </summary>
    [GameDataFact]
    public void F3_and_F4_rotation_speed_matches_s10_10_and_s10_11()
    {
        var battle = Start();
        battle.NewColors();
        var buffer = battle.Rotation.Get().Buffer!;
        var frame = TimeSpan.FromTicks(142680); // dwMicroSecPerFrame 14268 of the DOSBox videos
        foreach (var (n, speed) in new[] { (10, 3), (11, 0) })
        {
            var video = S5Video.Read(PlayfieldSession.PicturePath(File(n)));
            var positions = video.Select(f => Windows(f.Palette, buffer)).Select(w => w.Count == 1 ? w[0] : -1).ToList();
            Assert.True(positions.Count(p => p < 0) <= 1, "frames without one window of the buffer");
            var steps = Enumerable.Range(1, positions.Count - 1).Where(i => positions[i] >= 0 && positions[i - 1] >= 0
                && positions[i] != positions[i - 1]).ToList();
            Assert.All(steps, i => Assert.Equal((positions[i - 1] + 1) % 20, positions[i]));
            var interval = (steps[^1] - steps[0]) * frame / (steps.Count - 1);
            var ticks = interval / PaletteRotation.TimerTick;
            output.WriteLine($"{File(n)}: {steps.Count} steps, one every {interval.TotalMilliseconds:F1} ms = {ticks:F3} ticks");
            Assert.InRange(ticks, Math.Max(speed, 1) - 0.02, Math.Max(speed, 1) + 0.02);
        }
    }

    /// <summary>
    /// s10_16, s10_17, s10_20 and s10_22: after shot 4 the final rating (1 Game Played out of 1: Player 1 one win 4490,
    /// Mr. Stupid 0) equals the replay; the Exit video starts with it and ends black (the wipe O3:79B2 between is not
    /// animated in the remake, A134); the text screen after the program end shows the end result. No title picture.
    /// </summary>
    [GameDataFact]
    public void Final_rating_exit_and_end_result_match_s10_16_to_s10_22()
    {
        var battle = Play(check: false);
        Assert.Equal([(1, 4490), (0, 0)], battle.Records.InOrder.Select(r => (r.Account.Wins, r.Account.Score)));
        var screen = new ScoreScreen(S7Pictures.Fonts(),
            [.. battle.Records.InOrder.Select(r => new ScoreLine(r.Account, S7Pictures.Color(r.Account.Number)))], 1,
            S10Battle.Games, buttons: true, (_, _, _) => null);
        var ours = S8Pictures.Pixels(screen);
        var cursor = S9Pictures.AssertMenu(File(16), ours, output, screen.Dac.ToArray());

        var exit = S5Video.Read(PlayfieldSession.PicturePath(File(17)));
        var (rating, _) = S7Pictures.Read(File(16));
        var start = exit.TakeWhile(f => S9Pictures.Differences(rating, f.Pixels, cursor).Count == 0).Count();
        var black = exit.AsEnumerable().Reverse().TakeWhile(f => f.Pixels.All(p => p == 0)).Count();
        output.WriteLine($"{File(17)}: {exit.Count} frames, {start} as s10_16, {black} black at the end");
        Assert.True(start > 0);
        Assert.True(black > 0);
        Assert.All(S7Pictures.Read(File(20)).Pixels, p => Assert.Equal(0, p));

        var results = ScoreResults.Build(battle.Records.InOrder.Select(r => r.Account), S10Battle.Games + 1);
        S9Pictures.AssertTextScreen(File(22), results, output);
    }
}
