using BombRedone.Core.Round;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.Tests.Support;
using Xunit.Abstractions;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Sound check of DOSBox session 7, block A (spur abgleich-s7, part 2; docs/analyse/ton.md section 10): the recordings
/// <c>ton/runde-1/s7_01</c>..<c>s7_10</c> of the reference repository against the command sequences of Core. The rounds are
/// built as in <see cref="S5Session"/> from RandSeed before the playfield O8:0984, found from the stars and the terrain of
/// the pictures (ton.md section 10.2): options of standard.CFG with background Stars (Game Options, README "Sitzung 7").
/// Records: "Player 1" red, "Player 2" green; the record order is the position on the field.
/// </summary>
public sealed class PlayfieldSoundS7SessionTests(ITestOutputHelper output)
{
    /// <summary>standard.CFG (= BOMBCFG defaults) with background Stars (1) as chosen in Game Options before s7_03.</summary>
    private static GameConfig Options => GameConfig.BombCfgDefaults with { Background = 1 };

    /// <summary>
    /// Game 2 after loading s7-1-ton (pictures s7_05, s7_06): RandSeed 365A7B0A, Player 1 left (x 32), Player 2 right
    /// (x 304), wind 44 →; Player 1 moves first (its start counter is the lower one). Both players hold the cheat's stocks.
    /// </summary>
    private static S5Round Game2(SoundRecorder sound) =>
        new(0x365A7B0A, [1, 2], [0, 1], [0, 1], 44, 1, [1, 2], Options, Sound: sound, FlySound: true);

    /// <summary>
    /// The round of s7_10/s7_11 (restart, s7-1-ton loaded, Flying ON): RandSeed 41EC9492, Player 2 left (x 30), Player 1
    /// right (x 286), wind 47 →, Player 1 moves first; Player 2 holds the Incinerator (s7_11 marks field 2 in its turn).
    /// </summary>
    private static S5Round FlyingOnRound(SoundRecorder sound) =>
        new(0x41EC9492, [2, 1], [1, 1], [0, 0], 47, 2, [], Options, Sound: sound, FlySound: true);

    /// <summary>
    /// The round of s7_13..s7_15 (restart, Sound Options Flying OFF in s7_12, s7-1-ton loaded): RandSeed 3EB6FF14, Player 2
    /// left (x 40), Player 1 right (x 295), wind 1152 ←, Player 1 moves first. Fly sound ON: the saved game sets DS:E8B2
    /// (+40h of the file, FlySound yes in s7-1-ton) when it is loaded, after the menu.
    /// </summary>
    private static S5Round FlyingOffRound(SoundRecorder sound, bool flySound = true) =>
        new(0x3EB6FF14, [2, 1], [1, 1], [1, 0], -1152, 2, [], Options, Sound: sound, FlySound: flySound);

    private List<FoundTone> Found(string wav)
    {
        var found = SoundS7Recording.Tones(SoundS7Recording.Path(wav));
        output.WriteLine($"{wav}: {found.Count} tones");
        return found;
    }

    private SoundS7Recording.Result CompareAll(string wav, IEnumerable<SoundCommand> commands)
    {
        var expected = SoundS7Recording.Expected(commands);
        var result = SoundS7Recording.Compare(Found(wav), expected);
        output.WriteLine($"expected {expected.Count} stretches, found {result.Matched.Length}, matched {result.Found}, " +
            $"unexpected {result.Unexpected.Count}, missing {result.Missing.Count}");
        foreach (var line in result.Lines)
            output.WriteLine(line);
        return result;
    }

    private (SoundS7Recording.Result Result, bool ReachedEnd, int Compared) ComparePrefix(string wav,
        IReadOnlyList<SoundCommand> prefix)
    {
        var expected = SoundS7Recording.Expected(prefix);
        var found = Found(wav);
        var (result, reached, compared) = SoundS7Recording.ComparePrefix(found, expected);
        output.WriteLine($"prefix {prefix.Count} commands, {expected.Count} stretches; compared {compared} of " +
            $"{found.Count} found tones, matched {result.Found}, reached end {reached}, missing {result.Missing.Count}");
        foreach (var line in result.Lines)
            output.WriteLine(line);
        return (result, reached, compared);
    }

    /// <summary>The commands of <paramref name="play"/> after <paramref name="before"/>, with RandSeed set to <paramref name="seed"/>.</summary>
    private static List<SoundCommand> Run(Func<SoundRecorder, S5Session> before, Action<S5Session> play, uint seed)
    {
        var sound = new SoundRecorder();
        var session = before(sound);
        sound.Clear();
        session.Reseed(seed);
        play(session);
        return [.. sound.Commands];
    }

    /// <summary>
    /// A shot whose RandSeed the recording leaves unknown (earlier shots of the game were not recorded): the part of the
    /// sequence that is the same for 40 values of RandSeed (launch, flight tone, laser charge) must match the found tones in
    /// order up to its end; every found tone after it must lie within the frequencies Core gives there for those 40 values
    /// (explosion, beam, parts of the MIRV: Random), widened by the tolerance of 3 %.
    /// </summary>
    private void SeedIndependentPartAndRange(string wav, Func<SoundRecorder, S5Session> before, Action<S5Session> play)
    {
        var random = new Random(7);
        var runs = Enumerable.Range(0, 40).Select(_ => (IReadOnlyList<SoundCommand>)Run(before, play, (uint)random.NextInt64(1L << 32))).ToList();
        var prefix = SoundS7Recording.CommonPrefix(runs);
        var rest = runs.SelectMany(r => r.Skip(prefix.Count))
            .Where(c => c.Kind == SoundCommandKind.Sound && c.Value > SoundS7Recording.PitClock >> 16)
            .Select(c => (double)SoundS7Recording.PitClock / (SoundS7Recording.PitClock / c.Value)).ToList();
        var (low, high) = (rest.Min() * 0.97, rest.Max() * 1.03);

        var expected = SoundS7Recording.Expected(prefix);
        var found = Found(wav);
        var (result, reached, compared) = SoundS7Recording.ComparePrefix(found, expected);
        output.WriteLine($"prefix {prefix.Count} commands, {expected.Count} stretches; compared {compared} of " +
            $"{found.Count} found tones, matched {result.Found}, reached end {reached}, missing {result.Missing.Count}; " +
            $"rest {low:F0}..{high:F0} Hz");
        foreach (var line in result.Lines)
            output.WriteLine(line);
        var outside = found.Skip(compared).Where(f => f.Hz < low || f.Hz > high).ToList();
        foreach (var f in found.Skip(compared))
            output.WriteLine($"{f}\t{(f.Hz < low || f.Hz > high ? "OUTSIDE" : "in range")}");

        Assert.True(result.Ok);
        Assert.True(reached);
        Assert.True(compared < found.Count, "Nothing after the seed-independent part.");
        Assert.Empty(outside);
    }

    /// <summary>
    /// s7_01: Player 1 turns the barrel ← three times, raises the power with PgUp three times and turns ← three times (75 →
    /// 87, 200 → 800); every key press lasts two polls of O7:0EF7 (2° and 200 per press, README), every poll one tone
    /// 1750 (angle +) or 2500 (power +) with Delay(10) and NoSound (O7:0A3E, O7:0B98). The recording has all tones except
    /// the first press: its first tone comes 2.1 s after the start (start with seconds of delay, README).
    /// </summary>
    [GameDataFact]
    public void Turn_tones_of_s7_01_are_those_of_Core_without_the_first_press()
    {
        var sound = new SoundRecorder();
        var session = new S5Session(Game2(sound));
        session.StartTurn();
        sound.Clear();
        session.Aim(new S4Shot(1, 81, 1, 200, 0));
        session.Aim(new S4Shot(1, 81, 1, 800, 0));
        session.Aim(new S4Shot(1, 87, 1, 800, 0));
        Assert.Equal(18, sound.Commands.Count(c => c.Kind == SoundCommandKind.Sound));

        var result = CompareAll("s7_01_aendern-winkel-kraft.wav", sound.Commands);
        Assert.Empty(result.Unexpected);
        Assert.Equal(16, result.Found);
        Assert.Equal(16, result.Matched.Distinct().Count());
        Assert.Equal(2, result.Missing.Count);
        Assert.All(result.Missing, m => Assert.Equal(SoundS7Recording.PitClock / 1750, m.Divisor));
    }

    /// <summary>
    /// s7_08 (Incinerator, Flying ON): the shot of Player 1 (75° ←, 200) from the round start s7_10. Every found tone
    /// matches the sequence of Core in order and none is missing: launch and flight tone up to the impact, then the
    /// explosion (consistent only, see <see cref="The_comparison_tells_the_field_apart_but_not_the_random_explosion"/>).
    /// s7_10 and s7_11 are pixel-identical (screen and DAC).
    /// </summary>
    [GameDataFact]
    public void Incinerator_with_flying_on_s7_08_is_the_sequence_of_Core()
    {
        var sound = new SoundRecorder();
        var session = new S5Session(FlyingOnRound(sound));
        PlayfieldCraterS5SessionTests.AssertScreen("s7_10_incinerator-flying-an-vor.png", session);
        sound.Clear();
        session.Fire(new S4Shot(2, 75, -1, 200, 1));
        PlayfieldCraterS5SessionTests.AssertScreen("s7_11_incinerator-flying-an-nach.png", session);

        var result = CompareAll("s7_08_incinerator-flying-an.wav", sound.Commands);
        Assert.True(result.Ok);
        Assert.Equal(21, result.Found);
    }

    /// <summary>
    /// s7_09 (Incinerator, Sound Options Flying OFF): the recording has the flight tone. The round was loaded from s7-1-ton,
    /// whose fly sound is ON (saved after s7_02), and loading sets DS:E8B2 after the menu: with fly sound ON every found
    /// tone matches Core in order, with OFF the flight tone is unexpected. s7_13 and s7_14 are pixel-identical.
    /// </summary>
    [GameDataFact]
    public void Incinerator_s7_09_has_the_flight_tone_of_the_loaded_game()
    {
        var sound = new SoundRecorder();
        var session = new S5Session(FlyingOffRound(sound));
        PlayfieldCraterS5SessionTests.AssertScreen("s7_13_incinerator-flying-aus-vor.png", session);
        sound.Clear();
        session.Fire(new S4Shot(2, 75, -1, 200, 1));
        PlayfieldCraterS5SessionTests.AssertScreen("s7_14_incinerator-flying-aus-nach.png", session);
        var on = CompareAll("s7_09_incinerator-flying-aus.wav", sound.Commands);
        Assert.True(on.Ok);
        Assert.Equal(17, on.Found);

        var silent = new SoundRecorder();
        var off = new S5Session(FlyingOffRound(silent, flySound: false));
        off.StartTurn();
        silent.Clear();
        off.Fire(new S4Shot(2, 75, -1, 200, 1));
        var flightless = CompareAll("s7_09_incinerator-flying-aus.wav", silent.Commands);
        Assert.NotEmpty(flightless.Unexpected);
    }

    /// <summary>
    /// s7_10 (Ball o Dirt, Flying ON as s7_09): Player 2 after the shot of s7_09 uses the cheat (Insert + Delete, W), takes
    /// Ball o Dirt (field 14, s7_15 pixel-identical) and fires 75° →, 200; every found tone (launch, flight tone) matches
    /// Core in order, none is missing.
    /// </summary>
    [GameDataFact]
    public void Ball_o_dirt_s7_10_is_the_sequence_of_Core()
    {
        var sound = new SoundRecorder();
        var session = new S5Session(FlyingOffRound(sound));
        session.Fire(new S4Shot(2, 75, -1, 200, 1));
        session.Cheat(Scancode.W);
        session.Aim(new S4Shot(1, 75, 1, 200, 13));
        PlayfieldCraterS5SessionTests.AssertScreen("s7_15_dirt-vor.png", session);
        sound.Clear();
        session.Fire(new S4Shot(1, 75, 1, 200, 13));

        var result = CompareAll("s7_10_ball-o-dirt-flying-aus.wav", sound.Commands);
        Assert.True(result.Ok);
        Assert.Equal(8, result.Found);
    }

    /// <summary>
    /// s7_02 (20 Kiloton Nuke 61° →, 200, Flying ON): Player 1's shot from its place in game 2 (as the first shot of the
    /// round; the unrecorded shots before it hit elsewhere, s7_05). Launch and flight tone match Core in order up to the
    /// impact (the trail of s7_05 ends on the hill); the explosion after it lies within the frequencies of Core.
    /// </summary>
    [GameDataFact]
    public void Nuke_s7_02_matches_Core_up_to_the_impact()
    {
        var shot = new S4Shot(1, 61, 1, 200, 3);
        SeedIndependentPartAndRange("s7_02_nuke-20kt-flying-an.wav", sound =>
        {
            var s = new S5Session(Game2(sound));
            s.Aim(shot);
            return s;
        }, s => s.Fire(shot));
    }

    /// <summary>Game 2 after the nuke of Player 1 (s7_02) with Player 2 to move.</summary>
    private static S5Session Game2AfterNuke(SoundRecorder sound)
    {
        var s = new S5Session(Game2(sound));
        s.Fire(new S4Shot(1, 61, 1, 200, 3));
        return s;
    }

    /// <summary>A shot of Player 1 that leaves the field to the left without touching anything (fills a turn).</summary>
    private static readonly S4Shot Away = new(1, 10, -1, 1000, 0);

    /// <summary>
    /// s7_03 (Laser Blaster 75° ←, 202): Player 2's laser in game 2. The charge (O4:35E4–37A0, 50 · i per step) and the
    /// launch match Core in order; the beam after it (sparks Random(500 · k) + 500, steps Random(12 · E) + 100) lies within
    /// the frequencies of Core.
    /// </summary>
    [GameDataFact]
    public void Laser_s7_03_matches_Core_up_to_the_beam()
    {
        var laser = new S4Shot(2, 75, -1, 202, TurnPlayer.Laser);
        SeedIndependentPartAndRange("s7_03_laser-flying-an.wav", sound =>
        {
            var s = Game2AfterNuke(sound);
            s.Aim(laser);
            return s;
        }, s => s.Fire(laser));
    }

    /// <summary>
    /// s7_04 (MIRV 75° ←, 202, pattern Random, detonation Impact): Player 2's MIRV in game 2 after the laser. Launch and
    /// flight tone up to the split match Core in order; the parts after it (pattern Random) lie within the frequencies of
    /// Core.
    /// </summary>
    [GameDataFact]
    public void Mirv_s7_04_matches_Core_up_to_the_split()
    {
        var laser = new S4Shot(2, 75, -1, 202, TurnPlayer.Laser);
        var mirv = new S4Shot(2, 75, -1, 202, TurnPlayer.Mirv);
        SeedIndependentPartAndRange("s7_04_mirv-flying-an.wav", sound =>
        {
            var s = Game2AfterNuke(sound);
            s.Fire(laser);
            s.Fire(Away);
            s.Aim(mirv);
            return s;
        }, s =>
        {
            s.NextMirv = (0, 0, null);
            s.FireUntil(mirv, p => p.Kind is RoundPointKind.End or RoundPointKind.TurnStart);
        });
    }

    /// <summary>
    /// s7_05..s7_07 (game 3: 20 Kiloton Nuke of Player 2, s7_07 after Strg+M): no picture shows the field of game 3, so only
    /// the launch – the same for every ballistic weapon, O4:01F9–02D1 – is compared; it matches Core in order. The flight
    /// tone and the rest depend on the field (ton.md section 10.4).
    /// </summary>
    [GameDataTheory]
    [InlineData("s7_05_nuke-20kt-p2-steil.wav")]
    [InlineData("s7_06_nuke-20kt-p2-power-120.wav")]
    [InlineData("s7_07_massenkill-tod-wertung.wav")]
    public void Launch_of_game_3_is_that_of_Core(string wav)
    {
        var sound = new SoundRecorder();
        var session = new S5Session(Game2(sound));
        var shot = new S4Shot(1, 61, 1, 200, 3);
        session.Aim(shot);
        sound.Clear();
        session.Fire(shot);
        var launch = sound.Commands.TakeWhile(c => c.Kind != SoundCommandKind.NoSound).Append(SoundCommand.NoSound).ToList();
        Assert.Equal(13, launch.Count(c => c.Kind == SoundCommandKind.Sound));

        var (result, reached, compared) = ComparePrefix(wav, launch);
        Assert.True(result.Ok);
        Assert.True(reached);
        Assert.True(compared >= 4);
    }

    /// <summary>
    /// What the comparison tells apart: s7_08 against the shot of s7_09 (other field, other flight tone) finds unexpected
    /// tones; against its own shot with another RandSeed before it (other explosion) it does not – the tones of an
    /// explosion (Random(500) + 500 per ring, no delay) are only 3..6 periods long and lie close together, so the random
    /// part is only checked for order and frequency range, not proved (ton.md section 10.3).
    /// </summary>
    [GameDataFact]
    public void The_comparison_tells_the_field_apart_but_not_the_random_explosion()
    {
        var other = new SoundRecorder();
        var session = new S5Session(FlyingOffRound(other));
        session.StartTurn();
        other.Clear();
        session.Fire(new S4Shot(2, 75, -1, 200, 1));
        Assert.False(CompareAll("s7_08_incinerator-flying-an.wav", other.Commands).Ok);

        var reseeded = Run(sound => new S5Session(FlyingOnRound(sound)), s => s.Fire(new S4Shot(2, 75, -1, 200, 1)), 0x12345678);
        Assert.True(CompareAll("s7_08_incinerator-flying-an.wav", reseeded).Ok);
    }
}
