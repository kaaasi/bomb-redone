using BombRedone.Core.Round;
using BombRedone.Core.Sound;
using BombRedone.Tests.Support;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Sound check of DOSBox session 8, block D1 (#312, docs/analyse/ton.md section 11): a whole game after loading s7-1-ton
/// (Flying ON, Effect ON), one recording per shot (<c>ton/runde-1/s8_01</c>..<c>s8_05</c> of the reference repository)
/// against the command sequences of Core. Unlike game 3 of session 7 the field is known: RandSeed before O8:0984 is
/// 48D0BC39, found from the stars of s8_46 (search over all 2^32 values as in ton.md section 10.2, the whole sky equal),
/// and the round from the loaded records gives s8_46 pixel for pixel. With the seed known the random part (explosion,
/// death, status) is compared too. Pictures and recordings are never committed (AGENTS.md 2.1).
/// </summary>
public sealed class PlayfieldSoundS8SessionTests(ITestOutputHelper output)
{
    /// <summary>RandSeed before O8:0984 of game 2 in block D1.</summary>
    internal const uint Seed = 0x48D0BC39;

    /// <summary>
    /// The round of s8_46: s7-1-ton loaded (records, options and fly sound of the file), Player 2 left, Player 1 right, wind
    /// 47 →, Player 1 (record 2) moves first.
    /// </summary>
    private static S5Session Round(SoundRecorder sound)
    {
        var image = S7Saves.Load("s7-1-ton.TWS");
        return new S5Session(S7Saves.Round(image.Records, S7Saves.Options(image.Globals), Seed, [2, 1], 47, 2) with
        {
            Sound = sound, FlySound = image.Globals.FlySound,
        });
    }

    /// <summary>The five shots of D1 (README "Sitzung 8"): record (field position), angle, direction, power, Incinerator.</summary>
    private static readonly S4Shot[] Shots =
    [
        new(2, 75, -1, 600, 1), new(1, 75, 1, 400, 1), new(2, 46, -1, 400, 1), new(1, 47, 1, 200, 1), new(2, 46, -1, 0, 1),
    ];

    private SoundS7Recording.Result CompareAll(string wav, IEnumerable<SoundCommand> commands)
    {
        var found = SoundS7Recording.Tones(SoundS7Recording.Path(wav));
        var expected = SoundS7Recording.Expected(commands);
        var result = SoundS7Recording.Compare(found, expected);
        output.WriteLine($"{wav}: {found.Count} tones; expected {expected.Count} stretches, matched {result.Found}, " +
            $"unexpected {result.Unexpected.Count}, missing {result.Missing.Count}");
        foreach (var line in result.Lines)
            output.WriteLine(line);
        foreach (var m in result.Missing)
            output.WriteLine($"missing {m}");
        output.WriteLine($"last matched stretch {result.Last} of {expected.Count}");
        return result;
    }

    [GameDataFact]
    public void The_round_start_is_s8_46()
    {
        var session = Round(new SoundRecorder());
        session.StartTurn();
        PlayfieldCraterS5SessionTests.AssertScreen("s8_46_d1-rundenbild.png", session);
    }

    [GameDataTheory]
    [InlineData(1, "s8_47_d1-schuss1-vor.png", "s8_01_d1-schuss1-incinerator.wav")]
    [InlineData(2, "s8_49_d1-schuss2-vor.png", "s8_02_d1-schuss2-incinerator.wav")]
    [InlineData(3, "s8_51_d1-schuss3-vor.png", "s8_03_d1-schuss3-incinerator.wav")]
    [InlineData(4, "s8_53_d1-schuss4-vor.png", "s8_04_d1-schuss4-incinerator.wav")]
    public void Shot_is_the_sequence_of_Core(int number, string before, string wav)
    {
        var sound = new SoundRecorder();
        var session = Round(sound);
        foreach (var shot in Shots[..(number - 1)])
            session.Fire(shot);
        session.Aim(Shots[number - 1]);
        AssertBefore(before, session);
        sound.Clear();
        session.Fire(Shots[number - 1]);

        var result = CompareAll(wav, sound.Commands);
        Assert.True(result.Ok);
    }

    /// <summary>The screen before the shot (barrel and power set) equals the picture in all indices.</summary>
    private void AssertBefore(string picture, S5Session session)
    {
        var (pixels, _) = S7Pictures.Read(picture);
        var diff = S7Pictures.Differences(pixels, session.Picture());
        output.WriteLine($"{picture}: {diff.Count} pixels differ " + string.Join(" ", diff.Take(12)));
        Assert.Empty(diff);
    }

    /// <summary>
    /// Shot 5 (power 0, Player 1 hits itself): launch, explosion and the death of Player 1 up to the end of the round. All
    /// 168 found tones match Core in order (no unexpected tone); two tones of the death with Delay 8 (1142 Hz and 1940 Hz)
    /// count as missing: the recording has them, but shorter than the delay (at 3652 ms six periods of 1131/1161 Hz, at
    /// 4147 ms one period of 1917 Hz between their neighbours), too short for the analysis. Durations are not compared
    /// (ton.md section 9, [APPROX]); the status screen after the round is silent, as in Core.
    /// </summary>
    [GameDataFact]
    public void Last_shot_with_death_and_status_is_the_sequence_of_Core()
    {
        var sound = new SoundRecorder();
        var session = Round(sound);
        foreach (var shot in Shots[..4])
            session.Fire(shot);
        session.Aim(Shots[4]);
        AssertBefore("s8_55_d1-schuss5-vor.png", session);
        sound.Clear();
        var points = session.FireToEnd(Shots[4]);
        output.WriteLine(string.Join(" ", points));

        Assert.Equal(RoundPointKind.End, points[^1]);
        var result = CompareAll("s8_05_d1-schuss5-tod-wertung.wav", sound.Commands);
        Assert.Empty(result.Unexpected);
        Assert.Equal(168, result.Found);
        Assert.Equal([1045, 615], result.Missing.Select(m => m.Divisor));
    }

    /// <summary>
    /// The videos of the five shots (s8_48 .. s8_56): frames equal remake screens in order (frame and field, indices only,
    /// <see cref="S7Pictures.Video"/>), from the screen before the shot. Shots 1–4 end on the field of the next turn (the
    /// last frame has a partner), with frames of the flight among the matches; shot 5 ends with the death picture of
    /// Player 1 and the status screen s8_57. Frames without partner lie between two points of Core (flight above the field,
    /// explosion), as in sessions 5 and 7.
    /// </summary>
    [GameDataFact]
    public void Videos_of_the_shots()
    {
        var session = Round(new SoundRecorder());
        (string Name, int Matches)[] videos =
        [
            ("s8_48_d1-schuss1.avi", 464), ("s8_50_d1-schuss2.avi", 399), ("s8_52_d1-schuss3.avi", 431),
            ("s8_54_d1-schuss4.avi", 445), ("s8_56_d1-schuss5.avi", 292),
        ];
        for (var i = 0; i < 5; i++)
        {
            var (screens, points) = PlayfieldVideoS5SessionTests.Record(session, Shots[i]);
            var v = S7Pictures.Video(videos[i].Name, screens, output);
            Assert.Equal((0, 0), v.Matches[0]);
            Assert.True(v.Matches.Count >= videos[i].Matches, $"{v.Matches.Count} matches");
            PlayfieldVideoS5SessionTests.AssertShown(v.Matches, points, RoundPointKind.Turn, RoundPointKind.AfterShot);
            if (i < 4)
            {
                Assert.Equal(v.Frames - 1, v.Matches[^1].Video);
            }
            else
            {
                Assert.Equal(PlayfieldVideoS5SessionTests.Point(points, RoundPointKind.Death, 2) - 1, v.Matches[^1].Remake);
                PlayfieldVideoS5SessionTests.AssertDeathShown(v.Matches, points, 2);
                S7Pictures.AssertLastFrameIsMenu(v, "s8_57_d1-wertung-2.png", output);
            }
        }
    }
}
