using BombRedone.Core.Shot;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The walls of DOSBox session 4 (point 4, pictures s4_32..s4_48; spur bilder-s4-zug, docs/analyse/zug.md section 8)
/// against the remake, whole screen (header, weapon bar, field) and DAC: one new program run per wall, start value per
/// <c>bombtool seed</c>, shots of both players found against the trails in the pictures. Each picture is the start of a
/// turn after a number of shots, or a moment inside a turn: the barrel turned to the next aim, the flight of a shot, a
/// picture of the explosion. The header shows the aim of the next shot, not the last one.
/// </summary>
public sealed class PlayfieldShotWallSessionTests
{
    // Start values: bombtool seed --players 2 --cfg <standard.CFG with wall w, background 0> --time-from 14:00:00.00
    // --time-to 14:59:59.99 --wind <W> --terrain <four points of the edges>; the candidate (k) whose shuffle gives the
    // names of the header (colour 19 + record, s4_32..s4_48) is taken.
    internal static readonly S4Round Sticky = new(WallSetting.Sticky, 0x9A556E33, 104, 1, ["Player 2", "Player 1"]);   // 14:10:10.40, k 1
    internal static readonly S4Round Elastic = new(WallSetting.Elastic, 0xC7FDF238, -18, 2, ["Player 1", "Player 2"]); // 14:11:43.72, k 1
    internal static readonly S4Round Accelerate = new(WallSetting.Accelerate, 0x0ECEFA42, -60, 2, ["Player 1", "Player 2"]); // 14:13:03.08, k 1
    internal static readonly S4Round Warp = new(WallSetting.Warp, 0x69E78651, -68, 1, ["Player 2", "Player 1"]);       // 14:16:01.59, k 1
    internal static readonly S4Round NoWall = new(WallSetting.None, 0x255D0E11, 26, 2, ["Player 1", "Player 2"]);      // 14:17:37.93, k 0

    internal static readonly S4Shot[] StickyShots = [new(1, 32, -1, 675), new(2, 40, 1, 1000), new(1, 32, -1, 675)];
    internal static readonly S4Shot[] ElasticShots = [new(2, 54, 1, 1000), new(1, 26, -1, 1000), new(2, 54, 1, 1000)];
    internal static readonly S4Shot[] AccelerateShots = [new(2, 47, 1, 1000), new(1, 59, 1, 1000)];
    internal static readonly S4Shot[] WarpShots = [new(1, 55, 1, 1000), new(2, 49, 1, 200), new(1, 65, -1, 590)];

    /// <summary>
    /// Shots 2 and 4 leave the field at the top and end outside; one power more (663) or less (989) gives the same field
    /// (the trail inside the field is the same). Shot 4 has 990 in the header of s4_47/s4_48 (10 · energy 99); for shot 2
    /// the header of the next pictures shows the other player, 662 is taken.
    /// </summary>
    internal static readonly S4Shot[] NoWallShots =
        [new(2, 39, 1, 216), new(1, 44, 1, 662), new(2, 51, -1, 1000), new(1, 52, -1, 990)];

    public static TheoryData<string, string, int> AfterShots => new()
    {
        { "s4_32_wand-sticky-1.png", nameof(Sticky), 2 },
        { "s4_33_wand-sticky-2.png", nameof(Sticky), 3 },
        { "s4_34_wand-elastic-1.png", nameof(Elastic), 2 },
        { "s4_35_wand-elastic-2.png", nameof(Elastic), 3 },
        { "s4_37_wand-accel-2.png", nameof(Accelerate), 2 },
        { "s4_39_wand-warp-2.png", nameof(Warp), 1 },
        { "s4_41_wand-warp-4.png", nameof(Warp), 2 },
        { "s4_43_wand-warp-6.png", nameof(Warp), 3 },
        { "s4_44_wand-no-1.png", nameof(NoWall), 1 },
        { "s4_45_wand-no-2.png", nameof(NoWall), 2 },
    };

    /// <summary>
    /// The screen after the shots, at the start of the next turn (header Z1 and the four fields of O7:040C with the values
    /// of the player to move), equals the picture pixel for pixel, the DAC of every colour too. The power in the header is
    /// at most 10 · energy (Z1): 990 in s4_33/s4_37, 590 in s4_41.
    /// </summary>
    [GameDataTheory]
    [MemberData(nameof(AfterShots))]
    public void Screen_after_the_shots_matches_the_picture(string picture, string round, int shots)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(picture));
        var (r, list) = Round(round);
        var session = new S4Session(r);
        foreach (var shot in list.Take(shots))
            session.Fire(shot);
        session.StartTurn();

        AssertScreen(pixels, palette, session);
    }

    /// <summary>
    /// s4_40 and s4_47: the player to move has turned the barrel to the aim of his next shot (and flipped the direction)
    /// but not fired. The turn O7:040C erases the barrel from the background buffer at each step (runde.md 6.2): only the
    /// barrel at the aim is left; the fields show the aim.
    /// </summary>
    [GameDataTheory]
    [InlineData("s4_40_wand-warp-3.png", nameof(Warp), 1)]
    [InlineData("s4_47_wand-no-4.png", nameof(NoWall), 3)]
    public void Barrel_turned_before_the_shot_matches_the_picture(string picture, string round, int shots)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(picture));
        var (r, list) = Round(round);
        var session = new S4Session(r);
        foreach (var shot in list.Take(shots))
            session.Fire(shot);
        session.StartTurn();
        Assert.NotEqual(pixels, session.Picture());

        session.Aim(list[shots]);

        AssertScreen(pixels, palette, session);
    }

    /// <summary>
    /// A shot in flight (the header still shows the shooter). s4_46 and s4_48 (NO): the shot flies outside the field, at
    /// the head of a step of the flight loop the whole screen equals the picture. s4_38 and s4_42 (WARP, above the field):
    /// only the marks of the shot on the frame change (x at y 29 and 191, colour 13, runde.md 5.3); the emulator builds its
    /// picture line by line while the program runs on, so the upper rows show an earlier step than the lower ones (s4_38:
    /// mark x 75 at y 29, x 84 at y 191). Compared: rows 0..r at the head of one step equal the picture, rows r + 1..199 at
    /// the head of the same or a later step at most SS sub-steps (one tick) later (#196; first pair found, counted from 0:
    /// s4_38 steps 314/322, s4_42 418/427).
    /// </summary>
    [GameDataTheory]
    [InlineData("s4_38_wand-warp-1.png", nameof(Warp), 0, false)]
    [InlineData("s4_42_wand-warp-5.png", nameof(Warp), 2, false)]
    [InlineData("s4_46_wand-no-3.png", nameof(NoWall), 2, true)]
    [InlineData("s4_48_wand-no-5.png", nameof(NoWall), 3, true)]
    public void Shot_in_flight_matches_the_picture_row_by_row(string picture, string round, int shots, bool whole)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(picture));
        var (r, list) = Round(round);
        var session = new S4Session(r);
        foreach (var shot in list.Take(shots))
            session.Fire(shot);

        var matcher = new RowSplitMatcher(pixels, session.ShotSettings.SubSteps);
        byte[]? dac = null;
        session.FireWatched(list[shots], _ =>
        {
            if (matcher.Feed(session.Picture()))
                dac = session.Screen.Dac.ToArray();
        });

        Assert.True(matcher.Found, "No pair of steps at most SS sub-steps apart matches the picture.");
        Assert.InRange(matcher.Lower - matcher.Upper, 0, session.ShotSettings.SubSteps);
        Assert.Equal(whole, matcher.WholeStep);
        Assert.Empty(DacDifferences(pixels, palette, dac));
    }

    /// <summary>
    /// #196: a picture whose upper rows come from one step and whose lower rows come from a step far later (more than
    /// SS sub-steps, e.g. another round of a WARP shot) does not count as a match; within SS sub-steps it does.
    /// </summary>
    [Theory]
    [InlineData(10, 10, true)]
    [InlineData(11, 10, false)]
    [InlineData(20, 10, false)]
    [InlineData(1, 10, true)]
    public void A_row_split_matches_only_within_SS_sub_steps(int gap, int shotSpeed, bool expected)
    {
        var upper = new byte[RowSplitMatcher.Rows * RowSplitMatcher.Width];
        var lower = (byte[])upper.Clone();
        upper[5 * RowSplitMatcher.Width] = 13;     // a mark in row 5 only the upper step shows
        lower[191 * RowSplitMatcher.Width] = 13;   // a mark in row 191 only the lower step shows
        var picture = (byte[])upper.Clone();
        picture[191 * RowSplitMatcher.Width] = 13;
        var other = new byte[upper.Length];
        Array.Fill(other, (byte)1);

        var matcher = new RowSplitMatcher(picture, shotSpeed);
        var steps = new List<byte[]> { other, upper };
        for (var i = 1; i < gap; i++)
            steps.Add(other);
        if (gap > 0)
            steps.Add(lower);
        steps.Add(other);
        foreach (var screen in steps)
            matcher.Feed(screen);

        Assert.Equal(expected, matcher.Found);
        if (expected)
            Assert.Equal((1, 1 + gap), (matcher.Upper, matcher.Lower));
    }

    /// <summary>
    /// #203: when a step equals the picture in all rows, the pair is that step with itself, not the oldest step of the
    /// window whose upper rows also match.
    /// </summary>
    [Fact]
    public void A_whole_step_pairs_with_itself()
    {
        var picture = new byte[RowSplitMatcher.Rows * RowSplitMatcher.Width];
        var almost = (byte[])picture.Clone();
        almost[(RowSplitMatcher.Rows - 1) * RowSplitMatcher.Width] = 13; // differs only in the last row

        var matcher = new RowSplitMatcher(picture, 10);
        Assert.False(matcher.Feed(almost));
        Assert.True(matcher.Feed((byte[])picture.Clone()));

        Assert.True(matcher.WholeStep);
        Assert.Equal((1, 1), (matcher.Upper, matcher.Lower));
    }

    /// <summary>
    /// Row-by-row comparison of the steps of a flight with one picture (see
    /// <see cref="Shot_in_flight_matches_the_picture_row_by_row"/>): found when rows 0..r of step i and rows r + 1..199 of
    /// step j equal the picture with i ≤ j ≤ i + <c>maxGap</c>.
    /// </summary>
    internal sealed class RowSplitMatcher(byte[] picture, int maxGap)
    {
        public const int Width = 320;
        public const int Rows = 200;

        // Length of the matching top part of the last maxGap + 1 steps (step index, rows).
        private readonly Queue<(int Step, int Prefix)> _recent = new();
        private int _step = -1;

        public bool Found { get; private set; }

        /// <summary>Whether a step equals the picture in all rows.</summary>
        public bool WholeStep { get; private set; }

        /// <summary>Step whose upper rows match (first pair found; the step itself when it is whole).</summary>
        public int Upper { get; private set; } = -1;

        /// <summary>Step whose lower rows match (first pair found).</summary>
        public int Lower { get; private set; } = -1;

        /// <summary>The screen at the head of the next step; true when it completes the first match.</summary>
        public bool Feed(byte[] screen)
        {
            _step++;
            bool Row(int y) => screen.AsSpan(y * Width, Width).SequenceEqual(picture.AsSpan(y * Width, Width));
            var prefix = 0;
            while (prefix < Rows && Row(prefix))
                prefix++;
            var suffix = Rows - 1;
            while (suffix >= 0 && Row(suffix))
                suffix--;
            WholeStep |= prefix == Rows;

            while (_recent.Count > 0 && _recent.Peek().Step < _step - maxGap)
                _recent.Dequeue();
            _recent.Enqueue((_step, prefix));
            if (Found)
                return false;
            // #203: a whole step pairs with itself; otherwise the oldest step of the window with matching upper rows.
            if (prefix == Rows)
            {
                (Found, Upper, Lower) = (true, _step, _step);
                return true;
            }

            foreach (var (step, top) in _recent)
            {
                if (top - 1 < suffix)
                    continue;
                (Found, Upper, Lower) = (true, step, _step);
                return true;
            }

            return false;
        }
    }

    /// <summary>
    /// s4_36: the explosion of shot 2 of the accelerate round (rings and palette of O6:035E) – one picture of the explosion
    /// equals the screenshot, indices and DAC; the header shows the shooter.
    /// </summary>
    [GameDataFact]
    public void Explosion_of_the_accelerate_shot_matches_s4_36()
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath("s4_36_wand-accel-1.png"));
        var session = new S4Session(Accelerate);
        session.Fire(AccelerateShots[0]);

        var matches = new List<(ShotFrame Kind, byte[] Dac)>();
        session.Fire(AccelerateShots[1], kind =>
        {
            if (session.Picture().AsSpan().SequenceEqual(pixels))
                matches.Add((kind, session.Screen.Dac.ToArray()));
        });

        Assert.True(matches.Any(m => DacDifferences(pixels, palette, m.Dac).Count == 0), string.Join("; ",
            matches.Select(m => $"{m.Kind}: [{string.Join(",", DacDifferences(pixels, palette, m.Dac))}]")));
    }

    private static void AssertScreen(byte[] pixels, byte[] palette, S4Session session)
    {
        var ours = session.Picture();
        var differences = Enumerable.Range(0, pixels.Length).Count(i => pixels[i] != ours[i]);
        Assert.Equal(0, differences);
        Assert.Empty(DacDifferences(pixels, palette, session.Screen.Dac));
    }

    /// <summary>The colours of the picture whose DAC entry (8 bit) differs from <paramref name="dac"/> (6 bit).</summary>
    internal static List<int> DacDifferences(byte[] pixels, byte[] palette, ReadOnlySpan<byte> dac)
    {
        var result = new List<int>();
        foreach (var c in pixels.Select(p => (int)p).Distinct().Order())
        {
            if (!palette.AsSpan(3 * c, 3).SequenceEqual(PlayfieldSession.Rgb8(dac.Slice(3 * c, 3))))
                result.Add(c);
        }

        return result;
    }

    /// <summary>The shots are determined: one step in angle or power changes the field of the picture (NO: see above).</summary>
    [GameDataTheory]
    [InlineData("s4_33_wand-sticky-2.png", nameof(Sticky), 3)]
    [InlineData("s4_35_wand-elastic-2.png", nameof(Elastic), 3)]
    [InlineData("s4_37_wand-accel-2.png", nameof(Accelerate), 2)]
    [InlineData("s4_43_wand-warp-6.png", nameof(Warp), 3)]
    [InlineData("s4_48_wand-no-5.png", nameof(NoWall), 4)]
    public void Neighbouring_angles_and_powers_do_not_match(string picture, string round, int shots)
    {
        var (pixels, _) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(picture));
        var (r, list) = Round(round);
        for (var n = 0; n < shots; n++)
        {
            var shot = list[n];
            foreach (var (da, dp) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            {
                var session = new S4Session(r);
                foreach (var before in list.Take(n))
                    session.Fire(before);

                // The power is at most 10 · energy (O7:0AC2).
                if (shot.Angle + da is < 0 or > 90 || shot.Power + dp > 10 * session.Players[shot.Record - 1].Tank.Energy)
                    continue;
                session.Fire(shot with { Angle = shot.Angle + da, Power = shot.Power + dp });
                foreach (var after in list.Skip(n + 1).Take(shots - n - 1))
                    session.Fire(after);
                var differences = S4Session.FieldDifferences(pixels, session.Field.Screen.Pixels);
                if (round == nameof(NoWall) && (n, dp) is (1, 1) or (3, -1))
                    Assert.Empty(differences); // see NoWallShots
                else
                    Assert.True(differences.Count > 0, $"shot {n + 1}: {da:+0;-0;0}° {dp:+0;-0;0}");
            }
        }
    }

    private static (S4Round Round, S4Shot[] Shots) Round(string name) => name switch
    {
        nameof(Sticky) => (Sticky, StickyShots),
        nameof(Elastic) => (Elastic, ElasticShots),
        nameof(Accelerate) => (Accelerate, AccelerateShots),
        nameof(Warp) => (Warp, WarpShots),
        nameof(NoWall) => (NoWall, NoWallShots),
        _ => throw new ArgumentOutOfRangeException(nameof(name)),
    };
}
