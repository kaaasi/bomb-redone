using System.Security.Cryptography;
using System.Text;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Shot;

/// <summary>
/// Issue #428 (spur erd-bewegung): the pictures of the landslide U431:0496, of the Dirt balls O6:1083–111D and of the empty sky
/// between two waves (O5:0C19–0C66) are the screens of the original in its own order. Expected values: the original code in the
/// probe (ton.py cases 4, 8, 9, 12–17 with Crumble 75, 35–39), frame and field hashed at the points at which Core reports a
/// picture, together with the instructions run since the picture before (docs/analyse/ton.md section 12.9). Synthetic.
/// </summary>
public sealed class MotionProbeTests
{
    private static bool IsMotion(ShotFrame f) =>
        f.Kind is ShotFrameKind.Landslide or ShotFrameKind.LandslideStep or ShotFrameKind.Dirt or ShotFrameKind.WaveOut;

    private sealed class Recorder(Core.Playfield.Playfield field)
    {
        public List<ShotFrame> Frames { get; } = [];

        private readonly StringBuilder _log = new();

        public string Hash => Convert.ToHexStringLower(SHA256.HashData(Encoding.ASCII.GetBytes(_log.ToString())));

        public void Frame(ShotFrame frame)
        {
            if (!IsMotion(frame))
                return;
            Frames.Add(frame);
            _log.Append(frame.Kind).Append(' ').Append(frame.Size).Append(' ').Append(ShotProbeTests.FieldHash(field)).Append('\n');
        }

        public void Clear()
        {
            Frames.Clear();
            _log.Clear();
        }
    }

    private static (Core.Playfield.Playfield Field, int Wind, StartPlayer Start, TurboPascalRandom Random) Field()
    {
        var random = new TurboPascalRandom(0x12345678);
        var field = Core.Playfield.Playfield.Build(new PlayfieldOptions(2, 0, 0, 0xFFFF, 2, false), random);
        var wind = Wind.Choose(2, random);
        var start = StartPlayer.Choose(new int[2], [true, true], random);
        return (field, wind.Value, start, random);
    }

    /// <summary>Weapons that slide or draw a ball, then Crumble; the instructions of the landslides together.</summary>
    [Theory]
    [InlineData(4, 2, 189_082, "e4588e9da49f21b358408c3e0f7c57b4fb027c9414c7e151924b3145cc8d65da")]
    [InlineData(8, 51, 2_505_707, "950737ba1f197973d5c8ab23a8c1a28b5e2664cb4c9a121557401c0c961cc551")]
    [InlineData(9, 32, 1_549_264, "1c92e5361853063a308ca49135d30f3687e4eaafa6f2fca6ccbd8c961b96543a")]
    [InlineData(12, 2, 222_426, "213c50f55693870c485e871fc741b0803e1f2bd3be65d70b1b2f55e5e51310cd")]
    [InlineData(13, 4 + 2, 224_090, "64fd8d3b2e4e69ee9275066d6985a206ce48b102713d7e75fdc8eb70edbc676c")]
    [InlineData(14, 7 + 2, 225_698, "6f8b7b6d098f6df15b26b3f3c238734b635911080c6069a14845e3e13e6930c9")]
    [InlineData(15, 19 + 2, 234_050, "37fba09975b9dde1b0734ca071e0638a07eac5e1e636d7180b5ad47826e70bd4")]
    [InlineData(16, 59 + 4, 266_209, "6ccb8ff47d24e75ef00813d1b64a21b4c1c347fffeb189ba49d2655efe3190e1")]
    [InlineData(17, 19, 923_579 + 231_250, "d02ad62483401e293d87d9d8528314e806976d0e0d9ed31d8450e90648501e08")]
    public void The_motion_after_a_weapon_shows_the_screens_of_the_original(int weapon, int pictures, int instructions, string hash)
    {
        var (field, wind, _, random) = Field();
        var shooter = field.Tanks[0];
        shooter.Aim(45, 262);
        shooter.Weapon = weapon;
        shooter.Stock[weapon] = 1000;
        var recorder = new Recorder(field);
        WeaponShot.Fire(field, shooter, new ShotSettings(10, wind, Sound: true, Frame: recorder.Frame, Crumble: 75), random,
            MirvPattern.Random, MirvDetonation.Impact);
        AfterShot.Run(field, 75, false, random, recorder.Frame);

        Assert.Equal(pictures, recorder.Frames.Count);
        Assert.Equal(instructions, recorder.Frames.Where(f => f.Kind != ShotFrameKind.Dirt).Sum(f => f.Size));
        Assert.Equal(hash, recorder.Hash);
    }

    /// <summary>Death pictures 0–4 (tod.py) with the landslide after them; picture 1 empties the sky after each of its 8 waves.</summary>
    [Theory]
    [InlineData(0x1004, 4, "0f9d987193a386e94c1a9b164a05afb9ba5bdf12aff2c2c00c9aa09b7677a0ed")]
    [InlineData(0x2006, 8, "824219038372d1fcc8e894070a980b67df961b2f64d051234c405c451e755eca")]
    [InlineData(0x3000, 4, "0f9d987193a386e94c1a9b164a05afb9ba5bdf12aff2c2c00c9aa09b7677a0ed")]
    [InlineData(0x4007, 20, "a3e2120333b4d95ddabad494f6a8e52777e0a647af773bb2fe6b8d4bd5472641")]
    [InlineData(0x5006, 52, "7e129c69cf70899ea8b1a53e814cc88cd2adab58fccdc7ae87c8c2e9427a900e")]
    public void The_motion_after_a_death_shows_the_screens_of_the_original(uint seed, int pictures, string hash)
    {
        var (field, wind, start, random) = Field();
        var players = field.Tanks.Select(t => new TurnPlayer(t)).ToList();
        foreach (var p in players)
            p.SetDefaultStocks();
        typeof(PlayfieldTank).GetProperty(nameof(PlayfieldTank.Energy))!.SetValue(players[0].Tank, 5);
        var recorder = new Recorder(field);
        var session = new TurnSession(field, players, new TurnInput(), new TurnSettings(Sound: true));
        var round = new RoundPlay(field, players, session, new RoundSettings(10, wind, 75, true, Trail: true, Sound: true, Frame: recorder.Frame),
            random, start);
        foreach (var point in round.Play(p =>
        {
            p.Tank.Aim(45, 230);
            p.Tank.Weapon = 1;
            return new TurnOutcome();
        }))
        {
            if (point.Kind != RoundPointKind.DeathStart)
                continue;
            random.SetSeed(seed);
            recorder.Clear();
        }

        Assert.Equal(pictures, recorder.Frames.Count);
        Assert.Equal(hash, recorder.Hash);
    }

    /// <summary>A landslide without a listener gives the same screen; the first picture is the screen before it.</summary>
    [Fact]
    public void The_pictures_do_not_change_the_landslide()
    {
        var before = new byte[320 * 200];
        var background = new byte[320 * 200];
        Array.Fill(background, (byte)50);
        Array.Fill(before, (byte)2, 60 * 320, 20 * 320);
        Array.Fill(before, (byte)13, 190 * 320, 320);
        var silent = before.ToArray();
        var shown = before.ToArray();
        var pictures = new List<(ShotFrame Frame, byte[] Screen)>();

        AfterShot.Landslide(silent, background);
        AfterShot.Landslide(shown, background, f => pictures.Add((f, shown.ToArray())));

        Assert.Equal(silent, shown);
        Assert.Equal(before, pictures[0].Screen);
        Assert.Equal(new ShotFrame(ShotFrameKind.LandslideStep), pictures[0].Frame);
        Assert.Equal(silent, pictures[^1].Screen);
        Assert.Equal(ShotFrameKind.Landslide, pictures[^1].Frame.Kind);
        // 1/60 s at 3000 instructions per millisecond, or longer if nothing moved for a while
        Assert.All(pictures.Skip(1).Take(pictures.Count - 2), p => Assert.InRange(p.Frame.Size, 50_000, 100_000));
        Assert.All(pictures.Zip(pictures.Skip(1)), p => Assert.NotEqual(p.First.Screen, p.Second.Screen));
    }
}
