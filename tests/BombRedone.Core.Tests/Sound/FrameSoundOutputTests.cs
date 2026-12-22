using BombRedone.Core.Battle;
using BombRedone.Core.Economy;
using BombRedone.Core.Numerics;
using BombRedone.Core.Playfield;
using BombRedone.Core.Round;
using BombRedone.Core.Setup;
using BombRedone.Core.Shot;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;

namespace BombRedone.Core.Tests.Sound;

/// <summary>
/// Issue #400 (spur ton-zeit): the round tells an <see cref="IFrameSoundOutput"/> where its pictures fall among the sound
/// commands, so the desktop can sound each tone with its picture. Synthetic, no original data.
/// </summary>
public sealed class FrameSoundOutputTests
{
    private const int Nuke = 4;

    private sealed class Log(List<string> entries) : IFrameSoundOutput
    {
        public void Play(SoundCommand command) => entries.Add(command.ToString());

        public void BeginPlayback() => entries.Add("begin");

        public void Frame(ShotFrame kind) => entries.Add("frame " + kind.Kind);

        public void EndPlayback() => entries.Add("end");
    }

    [Fact]
    public void The_round_reports_its_pictures_and_the_playback_to_the_sound_output()
    {
        var records = new BattleRecords(Enumerable.Range(1, 2).Select(i =>
            new BattlePlayer(new PlayerAccount(i, PlayerSlot.DefaultName(i)), PlayerControl.Keyboard, null, i)));
        RoundGame.InitializeRecords(records);
        foreach (var r in records.InOrder)
            r.Account.SetStock(ItemKind.Weapon, Nuke, 5);
        var random = new TurboPascalRandom(0x12345678);
        var game = RoundGame.Prepare(records, new PlayfieldOptions(2, Wind: 2), random);
        var entries = new List<string>();
        var pictures = new List<string>();
        var settings = new RoundSettings(10, game.Wind.Value, Crumble: 0, FallDown: true, Sound: true,
            Frame: kind => pictures.Add("frame " + kind.Kind), Output: new Log(entries));
        var session = new TurnSession(game.Field, game.Players, new TurnInput(), new TurnSettings(Sound: true));
        var round = new RoundPlay(game.Field, game.Players, session, settings, random, game.Start);
        var points = round.Play(p =>
        {
            p.Tank.Aim(90, 50);
            p.Tank.Weapon = Nuke;
            return new TurnOutcome();
        }).ToList();

        Assert.Contains(points, p => p.Kind == RoundPointKind.DeathStart);
        Assert.Equal(RoundPointKind.End, points[^1].Kind);
        // One playback: from the end of the turn to the round end, every picture of Core in it, a death start picture more.
        Assert.Equal(1, entries.Count(e => e == "begin"));
        var begin = entries.IndexOf("begin");
        var end = entries.LastIndexOf("end");
        Assert.True(end > begin);
        var frames = entries.Where(e => e.StartsWith("frame", StringComparison.Ordinal)).ToList();
        Assert.Equal(pictures.Count + points.Count(p => p.Kind == RoundPointKind.DeathStart), frames.Count);
        Assert.All(entries.Select((e, i) => (e, i)).Where(x => x.e.StartsWith("frame", StringComparison.Ordinal)),
            x => Assert.InRange(x.i, begin + 1, end - 1));
        // The ring tones lie between the last flight picture and the first ring picture (O6:0305).
        var ring = entries.IndexOf("frame Explosion");
        Assert.StartsWith("S", entries[ring - 1], StringComparison.Ordinal);
        var before = entries.FindLastIndex(ring - 1, e => e.StartsWith("frame", StringComparison.Ordinal));
        Assert.Equal("frame Flight", entries[before]);
    }
}
