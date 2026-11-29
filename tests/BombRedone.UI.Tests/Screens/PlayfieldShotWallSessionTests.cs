using BombRedone.Core.Shot;
using BombRedone.Formats;
using BombRedone.Tests.Support;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The walls of DOSBox session 4 (point 4, pictures s4_32..s4_48; spur bilder-s4-zug, docs/analyse/zug.md section 8)
/// against the remake: one new program run per wall, start value per <c>bombtool seed</c>, shots of both players found
/// against the trails in the pictures. Each picture is the field after a number of shots, or a moment inside a turn:
/// the barrel turned to the next aim, the flight of a shot (between two steps of the loop), a picture of the explosion.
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
        { "s4_46_wand-no-3.png", nameof(NoWall), 3 },
        { "s4_48_wand-no-5.png", nameof(NoWall), 4 },
    };

    /// <summary>The field after the shots equals the picture pixel for pixel, the DAC of every colour of the field too.</summary>
    [GameDataTheory]
    [MemberData(nameof(AfterShots))]
    public void Field_after_the_shots_matches_the_picture(string picture, string round, int shots)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(picture));
        var (r, list) = Round(round);
        var session = new S4Session(r);
        foreach (var shot in list.Take(shots))
            session.Fire(shot);

        Assert.Empty(S4Session.FieldDifferences(pixels, session.Field.Screen.Pixels));
        Assert.Empty(S4Session.DacDifferences(pixels, palette, session.Field.Palette.Rgb, session.Field.Palette));
    }

    /// <summary>
    /// s4_40 and s4_47: the player to move has turned the barrel to the aim of his next shot (and flipped the direction)
    /// but not fired. The turn O7:040C erases the barrel from the background buffer at each step (runde.md 6.2): only the
    /// barrel at the aim is left.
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
        Assert.NotEmpty(S4Session.FieldDifferences(pixels, session.Field.Screen.Pixels));

        session.Aim(list[shots]);

        Assert.Empty(S4Session.FieldDifferences(pixels, session.Field.Screen.Pixels));
        Assert.Empty(S4Session.DacDifferences(pixels, palette, session.Field.Palette.Rgb, session.Field.Palette));
    }

    /// <summary>
    /// s4_38 and s4_42: a shot of the warp round in flight (header still the shooter); only the marks of the shot on the
    /// frame change (x at y 29 and 191, colour 13, runde.md 5.3). The emulator builds its picture line by line while the
    /// program runs on: the upper rows show an earlier step of the flight loop than the lower ones (s4_38: mark x 75 at
    /// y 29, x 84 at y 191). Compared: rows 28..r at the head of one step equal the picture, rows r + 1..192 at the head of
    /// the same or a later step; no step alone matches.
    /// </summary>
    [GameDataTheory]
    [InlineData("s4_38_wand-warp-1.png", 0)]
    [InlineData("s4_42_wand-warp-5.png", 2)]
    public void Shot_in_flight_matches_the_picture_row_by_row(string picture, int shots)
    {
        var (pixels, palette) = PlayfieldSession.ReadPicture(PlayfieldSession.PicturePath(picture));
        var session = new S4Session(Warp);
        foreach (var shot in WarpShots.Take(shots))
            session.Fire(shot);

        const int top = 28, bottom = 192;
        var bestTop = top - 1;   // last row of the longest matching top part so far
        var found = false;
        var whole = false;
        byte[]? dac = null;
        session.FireWatched(WarpShots[shots], _ =>
        {
            var screen = session.Field.Screen.Pixels;
            bool Row(int y) => screen.AsSpan(y * 320 + 8, 305).SequenceEqual(pixels.AsSpan(y * 320 + 8, 305));
            var prefix = top;
            while (prefix <= bottom && Row(prefix))
                prefix++;
            var suffix = bottom;
            while (suffix >= top && Row(suffix))
                suffix--;
            whole |= prefix > bottom;
            bestTop = Math.Max(bestTop, prefix - 1);
            if (!found && bestTop >= suffix)
            {
                found = true;
                dac = session.Field.Palette.Rgb.ToArray();
            }
        });

        Assert.True(found);
        Assert.False(whole);
        Assert.Empty(S4Session.DacDifferences(pixels, palette, dac, session.Field.Palette));
    }

    /// <summary>
    /// s4_36: the explosion of shot 2 of the accelerate round (rings and palette of O6:035E) – one picture of the explosion
    /// equals the screenshot, indices and DAC.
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
            if (S4Session.CountDifferences(pixels, session.Field.Screen.Pixels, 1) == 0)
                matches.Add((kind, session.Field.Palette.Rgb.ToArray()));
        });

        Assert.NotEmpty(matches);
        Assert.Contains(matches, m => S4Session.DacDifferences(pixels, palette, m.Dac, session.Field.Palette).Count == 0);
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
