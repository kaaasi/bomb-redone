using BombRedone.Core.Turn;
using BombRedone.Tests.Support;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Acceptance of the recording (E12) with whole program runs without a window: the replay gives RandSeed, picture and sound
/// commands of every update again.
/// </summary>
public sealed class ReplayGameTests(Xunit.Abstractions.ITestOutputHelper output)
{
    private readonly Xunit.Abstractions.ITestOutputHelper _measured = output;

    /// <summary>Records a run, replays it with another device and other keys held, and compares every update.</summary>
    /// <returns>Every update and the tone output of the recorded run.</returns>
    private static (List<UpdateTrace> Trace, UnsteadyOutput Output) RoundTrip(ReplayRig rig,
        Func<RandomPlayer> newPlayer, int updates)
    {
        // The game without a recording first: the recording must not change it.
        var plainFolder = Directory.GetFiles(rig.Game).ToDictionary(f => f, File.ReadAllBytes);
        var plainPlayer = newPlayer();
        var plainOutput = new UnsteadyOutput(1);
        List<UpdateTrace> plain;
        using (var run = rig.Start(plainOutput, plainPlayer.Held, record: false))
            plain = rig.Play(run, plainPlayer, plainOutput, updates);
        Assert.False(Directory.Exists(rig.Recordings));
        foreach (var file in Directory.GetFiles(rig.Game))
            File.Delete(file);
        foreach (var (file, data) in plainFolder)
            File.WriteAllBytes(file, data);

        var player = newPlayer();
        var output = new UnsteadyOutput(1);
        List<UpdateTrace> recorded;
        using (var run = rig.Start(output, player.Held))
        {
            recorded = rig.Play(run, player, output, updates);
            run.WindowClosed();
        }

        Assert.Equal(plain, recorded);

        var before = rig.Snapshot();
        var replayOutput = new UnsteadyOutput(2);
        // Held keys of the window and another clock must not count.
        using (var replay = rig.Start(replayOutput, () => [.. Enumerable.Repeat(true, Scancode.Count)], rig.OnlyRecording,
            clock: new DateTime(2000, 1, 1)))
        {
            var replayed = rig.Replay(replay, replayOutput);
            Assert.StartsWith("Bomb Redone 0.9.0 - Replay The replay is over:", ReplayRig.Message(replay));
            Assert.Equal(0, replay.ExitCode);
            Assert.Equal(recorded.Where(t => t.Running), replayed);
        }

        Assert.Equal(before, rig.Snapshot());
        return (recorded, output);
    }

    [GameDataFact]
    public void A_battle_of_computers_replays_alike()
    {
        using var rig = new ReplayRig(withData: true);

        var (trace, output) = RoundTrip(rig, () => new RandomPlayer(3) { Computers = [2, 3, 4, 5, 6, 7] }, 20_000);

        Assert.True(output.Waits.Count > 10, $"Only {output.Waits.Count} waits for the tone.");
        Assert.True(output.Commands > 1000);
        Assert.True(trace.Select(t => t.Seed).Distinct().Count() > 20);
        Assert.False(trace[^1].Running);
        Assert.Contains(nameof(PlayerSelectScreen), rig.Visited);
    }

    /// <summary>People with keyboard and mouse against computers; boss key within a round, saving, the end of the battle.</summary>
    [GameDataFact]
    public void A_loaded_battle_with_boss_key_and_saving_replays_alike()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s9-2-nach-spiel-2");

        var (trace, _) = RoundTrip(rig, () => new RandomPlayer(5) { Loads = true, Saves = true, BossAt = [700, 2500] }, 40_000);

        Assert.False(trace[^1].Running);
        Assert.Contains(nameof(SaveDialog), rig.Visited);
        Assert.Contains(nameof(BossScreen), rig.Visited);
        // SP11: the end of the battle deletes the saved game; the replay did not touch the folder again.
        Assert.False(File.Exists(Path.Combine(rig.Game, "GAME.TWS")));
    }

    [GameDataFact]
    public void A_loaded_battle_with_ten_players_replays_alike()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s6-3-computer");

        var (_, output) = RoundTrip(rig, () => new RandomPlayer(7) { Loads = true, BossAt = [3000] }, 25_000);

        Assert.True(output.Waits.Count > 100);
        Assert.Contains(nameof(ShopScreen), rig.Visited);
    }

    [GameDataFact]
    public void Esc_on_the_boss_screen_replays_with_the_save_in_memory_only()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s8-2-teams");

        var (trace, _) = RoundTrip(rig, () => new RandomPlayer(11) { Loads = true, BossAt = [900], BossEnds = true }, 5_000);

        Assert.False(trace[^1].Running);
        Assert.True(File.Exists(Path.Combine(rig.Game, "BOSS.TWS")));
    }

    [GameDataFact]
    public void BOMB_CFG_comes_from_the_recording()
    {
        using var rig = new ReplayRig(withData: true);
        var config = Path.Combine(rig.Game, "BOMB.CFG");
        File.Copy(SavedGames.Path("kombi-speeds-palette.CFG"), config);
        var player = new RandomPlayer(13);
        var output = new UnsteadyOutput(1);
        List<UpdateTrace> recorded;
        using (var run = rig.Start(output, player.Held))
        {
            recorded = rig.Play(run, player, output, 3_000);
            run.WindowClosed();
        }

        File.Delete(config);
        var replayOutput = new UnsteadyOutput(2);
        using var replay = rig.Start(replayOutput, replay: rig.OnlyRecording);

        Assert.Equal(recorded, rig.Replay(replay, replayOutput));
        Assert.Contains("window was closed", ReplayRig.Message(replay));
    }

    /// <summary>A defect in the middle of an update: the file has everything, the replay runs into the same defect.</summary>
    [GameDataFact]
    public void The_replay_of_a_crashed_run_reaches_the_crash()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s6-3-computer");
        var player = new RandomPlayer(7) { Loads = true };
        var output = new UnsteadyOutput(1) { FailAt = 60_000 };
        var updates = 0;
        // Not disposed before the replay, as after a crash.
        using var run = rig.Start(output, player.Held);
        var defect = Assert.Throws<InvalidOperationException>((Action)(() =>
        {
            for (; ; updates++)
            {
                run.Update(ReplayRig.Frame, player.Next(updates + 1, run.Flow!));
                run.Picture();
            }
        }));
        Assert.True(updates > 1000);

        var replayOutput = new UnsteadyOutput(2) { FailAt = 60_000 };
        using var replay = rig.Start(replayOutput, replay: rig.OnlyRecording);
        var replayed = 0;
        var again = Assert.Throws<InvalidOperationException>((Action)(() =>
        {
            for (; ; replayed++)
            {
                replay.Update(ReplayRig.Frame, ScreenInput.None);
                Assert.True(replay.Replaying, replay.Replaying ? "" : ReplayRig.Message(replay));
                replay.Picture();
            }
        }));

        Assert.Equal(updates, replayed);
        Assert.Equal(defect.Message, again.Message);
        Assert.Equal(output.Checksum, replayOutput.Checksum);

        // Without the defect the replay reaches the end of the recording and says so.
        var fixedOutput = new UnsteadyOutput(2);
        using var repaired = rig.Start(fixedOutput, replay: rig.OnlyRecording);
        Assert.True(rig.Replay(repaired, fixedOutput).Count >= updates);
        Assert.Contains("ends", ReplayRig.Message(repaired));
    }

    /// <summary>An error in the replay where the recorded game went on is a deviation, not the crash looked for.</summary>
    [GameDataFact]
    public void An_error_the_recorded_run_did_not_have_is_reported_as_a_deviation()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s6-3-computer");
        Record(rig, new RandomPlayer(7) { Loads = true }, 3_000);

        var output = new UnsteadyOutput(2) { FailAt = 100 };
        using var replay = rig.Start(output, replay: rig.OnlyRecording);
        rig.Replay(replay, output);

        Assert.Contains("deviates", ReplayRig.Message(replay));
        Assert.Contains("Simulated defect.", ReplayRig.Message(replay));
        Assert.Equal(1, replay.ExitCode);
    }

    /// <summary>A checkpoint with another RandSeed or picture stops the replay with the reason.</summary>
    [GameDataTheory]
    [InlineData(true, "random number")]
    [InlineData(false, "picture")]
    public void A_wrong_checkpoint_stops_the_replay(bool seed, string reason)
    {
        using var rig = new ReplayRig(withData: true);
        Record(rig, new RandomPlayer(7), 1_000);
        var changed = Path.Combine(rig.Game, "changed.bombrec");
        var seen = 0;
        RecordingCopy.Write(rig.OnlyRecording, changed, (kind, payload) =>
        {
            if (kind != RecordKind.Checkpoint || ++seen != 2)
                return payload;
            var point = Checkpoint.Read(new PayloadReader(payload));
            var writer = new PayloadWriter();
            (seed ? point with { Seed = point.Seed + 1 } : point with { Screen = point.Screen + 1 }).Write(writer);
            return writer.Written.ToArray();
        });

        var output = new UnsteadyOutput(2);
        using var replay = rig.Start(output, replay: changed);
        var updates = rig.Replay(replay, output).Count;

        Assert.Equal(2 * CheckpointTaker.Interval - 1, updates);
        Assert.Contains(reason, ReplayRig.Message(replay));
        Assert.Contains("update 600", ReplayRig.Message(replay));
        Assert.Equal(1, replay.ExitCode);
    }

    /// <summary>Cut off anywhere or with a changed byte the file replays up to the damage and names it.</summary>
    [GameDataFact]
    public void A_cut_or_damaged_recording_replays_up_to_the_damage()
    {
        using var rig = new ReplayRig(withData: true);
        var recorded = Record(rig, new RandomPlayer(7) { Computers = [4, 5] }, 2_000);
        var whole = File.ReadAllBytes(rig.OnlyRecording);
        var file = Path.Combine(rig.Game, "damaged.bombrec");
        var random = new Random(1);
        for (var i = 0; i < 12; i++)
        {
            var at = random.Next(whole.Length / 4, whole.Length);
            var data = whole.ToArray();
            if (i % 2 == 0)
                data = data[..at];
            else
                data[at] ^= (byte)(1 << random.Next(8));
            File.WriteAllBytes(file, data);

            var output = new UnsteadyOutput(2);
            using var replay = rig.Start(output, replay: file);
            var trace = rig.Replay(replay, output);

            Assert.NotEmpty(trace);
            Assert.Equal(recorded.Take(trace.Count), trace);
            Assert.DoesNotContain("deviates", ReplayRig.Message(replay));
        }
    }

    /// <summary>
    /// The tone output of the window (<see cref="SpeakerOutput"/>): a device that plays at another speed answers otherwise, the
    /// replay still shows the same game.
    /// </summary>
    [GameDataFact]
    public void The_real_tone_output_with_another_device_replays_alike()
    {
        using var rig = new ReplayRig(withData: true);
        var player = new RandomPlayer(3) { Computers = [2, 3] };
        List<(uint?, ulong)> recorded = [], replayed = [];
        var silent = new UnsteadyOutput(0);
        using (var run = rig.Start(new SpeakerOutput(new Device(2)), player.Held))
        {
            for (var i = 1; i <= 4_000 && run.IsRunning; i++)
            {
                run.Update(ReplayRig.Frame, player.Next(i, run.Flow!));
                if (!run.IsRunning)
                    break;
                run.Picture();
                recorded.Add((rig.Trace(run, silent).Seed, rig.Trace(run, silent).Screen));
            }

            run.WindowClosed();
        }

        using var replay = rig.Start(new SpeakerOutput(new Device(30)), replay: rig.OnlyRecording);
        while (true)
        {
            replay.Update(ReplayRig.Frame, ScreenInput.None);
            if (!replay.Replaying)
                break;
            replay.Picture();
            replayed.Add((rig.Trace(replay, silent).Seed, rig.Trace(replay, silent).Screen));
        }

        Assert.Contains("over", ReplayRig.Message(replay));
        Assert.Equal(recorded, replayed);
        Assert.True(rig.ElapsedResets > 0);
    }

    /// <summary>Plays <c>buffers</c> buffers per picture.</summary>
    private sealed class Device(int buffers) : ISampleDevice
    {
        public int PendingBuffers { get; private set; }

        public void Submit(short[] samples) => PendingBuffers++;

        public void Refresh() => PendingBuffers = Math.Max(0, PendingBuffers - buffers);
    }

    /// <summary>At most 5 MB per hour with a mouse that never rests and a key change now and then, and 0.5 ms per update.</summary>
    [GameDataFact]
    public void A_recording_stays_small_and_fast()
    {
        using var rig = new ReplayRig(withData: true);
        rig.PutSave("s6-3-computer");
        var player = new RandomPlayer(7) { Loads = true };
        var output = new UnsteadyOutput(1);
        using var run = rig.Start(output, player.Held);
        var trace = rig.Play(run, player, output, 10_000);
        Assert.True(run.IsRunning);
        var perHour = new FileInfo(rig.OnlyRecording).Length / (double)trace.Count * 60 * 3600;
        Assert.True(perHour <= 5_000_000, $"{perHour:F0} bytes per hour.");

        // The recorder alone, with the questions of an update of a turn.
        using var recorder = new GameRecorder(rig.Errors);
        recorder.Start(() => RecordingHeader.Of(run.Flow!, new Formats.GameData(rig.Game), 'C'),
            start => RecordingFiles.Create(rig.Recordings, FlowRun.Clock, start));
        var watch = System.Diagnostics.Stopwatch.StartNew();
        const int updates = 6_000;
        var held = new bool[Scancode.Count];
        for (var i = 0; i < updates; i++)
        {
            recorder.BeginUpdate(ReplayRig.Frame, new ScreenInput { MouseX = i % 640, MouseY = i % 200 });
            held[Scancode.Left] = i % 10 == 0;
            for (var n = 0; n < 3; n++)
                recorder.Held(held);
            recorder.EndUpdate(run.Flow!, run.Shown);
        }

        var ms = watch.Elapsed.TotalMilliseconds / updates;
        Assert.True(recorder.Active);
        Assert.True(ms <= 0.5, $"{ms:F3} ms per update.");
        _measured.WriteLine($"{perHour / 1e6:F2} MB per hour, {ms:F4} ms per update");
    }

    private static List<UpdateTrace> Record(ReplayRig rig, RandomPlayer player, int updates)
    {
        var output = new UnsteadyOutput(1);
        using var run = rig.Start(output, player.Held);
        var trace = rig.Play(run, player, output, updates);
        run.WindowClosed();
        return trace;
    }
}
