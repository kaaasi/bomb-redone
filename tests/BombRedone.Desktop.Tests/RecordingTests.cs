using BombRedone.Core.Save;
using BombRedone.Core.Sound;
using BombRedone.Core.Turn;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop.Tests;

/// <summary>File format, recorder, kept files and messages of the recording (E12) without original files.</summary>
public sealed class RecordingTests : IDisposable
{
    private static readonly RecordingHeader Header = new("0.9.0+abc", 'D', false, "f1", true, "f2", ["1", "2", "3", "4"]);

    private readonly string _folder = Directory.CreateTempSubdirectory("bomb-recording-").FullName;
    private readonly StringWriter _errors = new();

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    /// <summary>A stream that fails after a number of writes, like a full disk.</summary>
    private sealed class FullDisk(int writes) : MemoryStream
    {
        private int _left = writes;

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_left-- <= 0)
                throw new IOException("There is not enough space on the disk.");
            base.Write(buffer, offset, count);
        }

        public override void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);
    }

    /// <summary>A recording with nothing in it.</summary>
    internal static void CreateRecording(string folder, DateTime now) =>
        RecordingFiles.Create(folder, now, file => file.Dispose());

    private static byte[] Sample()
    {
        var stream = new MemoryStream();
        using (var writer = new RecordingWriter(stream))
        {
            var payload = new PayloadWriter();
            Header.Write(payload);
            writer.Write(RecordKind.Header, payload.Written);
            for (var i = 0; i < 20; i++)
            {
                writer.Write(RecordKind.Update, [0]);
                writer.Write(RecordKind.HeldSame, []);
            }

            writer.Write(RecordKind.SaveRead, new byte[300]);
        }

        return stream.ToArray();
    }

    [Fact]
    public void Numbers_and_texts_come_back()
    {
        ulong[] numbers = [0, 1, 127, 128, 16384, uint.MaxValue, ulong.MaxValue];
        long[] signed = [0, -1, 1, 63, -64, 64, long.MinValue, long.MaxValue];
        var writer = new PayloadWriter();
        foreach (var n in numbers)
            writer.Number(n);
        foreach (var n in signed)
            writer.Signed(n);
        writer.Text("Ä.TWS").Bytes([1, 2]);

        var reader = new PayloadReader(writer.Written);
        foreach (var n in numbers)
            Assert.Equal(n, reader.Number());
        foreach (var n in signed)
            Assert.Equal(n, reader.Signed());
        Assert.Equal("Ä.TWS", reader.Text());
        Assert.Equal([1, 2], reader.Bytes());
        reader.End();
    }

    [Fact]
    public void Records_come_back_with_the_header()
    {
        var recording = Recording.Read(Sample());

        Assert.Null(recording.DamagedAt);
        Assert.Equal(41, recording.Count);
        Assert.Equal(RecordKind.HeldSame, recording.KindOf(1));
        Assert.Equal(300, recording.PayloadOf(40).Length);
        Assert.Null(recording.Header.Mismatch(Header));
        Assert.Equal('D', recording.Header.Drive);
    }

    [Fact]
    public void Every_cut_is_no_crash_and_leaves_out_the_last_update_if_a_record_is_torn()
    {
        var whole = Sample();
        for (var length = 0; length < whole.Length; length++)
        {
            Recording recording;
            try
            {
                recording = Recording.Read(whole[..length]);
            }
            catch (FormatException)
            {
                Assert.True(length < 60, $"Refused with {length} bytes.");
                continue;
            }

            if (recording.DamagedAt is not null && recording.Count > 0)
                Assert.Equal(RecordKind.HeldSame, recording.KindOf(recording.Count - 1));
        }
    }

    [Fact]
    public void Every_changed_byte_is_found()
    {
        var whole = Sample();
        for (var at = 0; at < whole.Length; at++)
        {
            var data = whole.ToArray();
            data[at] ^= 0x10;
            try
            {
                Assert.True(Recording.Read(data).DamagedAt <= at, $"Byte {at} not found.");
            }
            catch (FormatException)
            {
                Assert.True(at < 60);
            }
        }
    }

    [Fact]
    public void A_missing_record_is_found_by_the_running_checksum()
    {
        var whole = Sample();
        // The updates are alike, 5 bytes each (kind, length, payload, checksum), HeldSame 3: cut one pair out.
        var first = whole.Length - (300 + 5) - 20 * 8;
        var recording = Recording.Read([.. whole[..(first + 16)], .. whole[(first + 24)..]]);

        Assert.Equal(first + 16, recording.DamagedAt);
    }

    [Fact]
    public void Each_input_is_with_the_operating_system_before_the_game_goes_on()
    {
        using var recorder = new GameRecorder(_errors);
        recorder.Start(() => Header, start => RecordingFiles.Create(_folder, FlowRun.Clock, start));
        var path = Assert.Single(Directory.GetFiles(_folder));

        // Read through another handle, nothing flushed or closed.
        void Last(RecordKind kind)
        {
            var now = Recording.Load(path);
            Assert.Null(now.DamagedAt);
            Assert.Equal(kind, now.KindOf(now.Count - 1));
        }

        recorder.BeginUpdate(ReplayRig.Frame, new ScreenInput(true) { Keys = [BiosKey.Enter] });
        Last(RecordKind.Update);
        recorder.Held(new bool[Scancode.Count]);
        Last(RecordKind.Held);
        recorder.Held(new bool[Scancode.Count]);
        Last(RecordKind.HeldSame);
        recorder.Clock(FlowRun.Clock);
        Last(RecordKind.Clock);
        recorder.Config(() => [1]);
        Last(RecordKind.Config);
        ((IPlaybackSoundOutput)recorder.Sound(new UnsteadyOutput(1))).TurnEnded(Core.Setup.PlayerControl.Computer);
        Last(RecordKind.TurnEnded);
        var storage = recorder.Storage(new MemorySaveStorage());
        storage.Write("A", [1]);
        Last(RecordKind.SaveWrite);
        storage.Names();
        Last(RecordKind.SaveNames);
        storage.Exists("A");
        Last(RecordKind.SaveExists);
        storage.Read("A");
        Last(RecordKind.SaveRead);
        storage.Delete("A");
        Last(RecordKind.SaveDelete);
        Assert.Throws<FileNotFoundException>(() => storage.Read("A"));
        Last(RecordKind.SaveRead);
    }

    /// <summary>Fails with the exceptions of a folder.</summary>
    private sealed class FailingStorage(Exception e) : ISaveStorage
    {
        public IReadOnlyList<string> Names() => throw e;

        public bool Exists(string name) => throw e;

        public byte[] Read(string name) => throw e;

        public void Write(string name, byte[] data) => throw e;

        public void Delete(string name) => throw e;
    }

    public static TheoryData<Exception> StorageErrors => [new FileNotFoundException("p"), new DirectoryNotFoundException("p"),
        new IOException("p"), new UnauthorizedAccessException("p"), new ArgumentException("p")];

    /// <summary>Errors of the saved games come back as the same exception, without the message (it may hold a path).</summary>
    [Theory]
    [MemberData(nameof(StorageErrors))]
    public void Errors_of_the_saved_games_and_BOMB_CFG_replay(Exception error)
    {
        var stream = new MemoryStream();
        using (var recorder = new GameRecorder(_errors))
        {
            recorder.Start(() => Header, start => start(stream));
            Ask(recorder.Storage(new FailingStorage(error)), error.GetType());
            Assert.Throws(error.GetType(), () => recorder.Config(() => throw error));
        }

        var replay = new GameReplay(Recording.Read(stream.ToArray()));
        Ask(replay.Storage(), error.GetType());
        Assert.Throws(error.GetType(), () => replay.Config());
        Assert.False(replay.HasMore);

        static void Ask(ISaveStorage storage, Type type)
        {
            Assert.Throws(type, () => storage.Names());
            Assert.Throws(type, () => storage.Exists("A"));
            Assert.Throws(type, () => storage.Read("A"));
            Assert.Throws(type, () => storage.Write("A", [1]));
            Assert.Throws(type, () => storage.Delete("A"));
        }
    }

    [Fact]
    public void The_replay_keeps_written_saves_in_memory_and_refuses_others()
    {
        var stream = new MemoryStream();
        using (var recorder = new GameRecorder(_errors))
        {
            recorder.Start(() => Header, start => start(stream));
            var storage = recorder.Storage(new MemorySaveStorage());
            storage.Write("A", [1]);
            storage.Write("B", [2]);
            storage.Delete("B");
            storage.Write("C", [3]);
        }

        var replay = new GameReplay(Recording.Read(stream.ToArray()));
        var replayed = replay.Storage();
        replayed.Write("A", [1]);
        replayed.Write("B", [2]);
        replayed.Delete("B");
        Assert.Equal(["A"], replay.Written.Names());
        Assert.Equal([1], replay.Written.Read("A"));
        Assert.True(Assert.Throws<ReplayStoppedException>(() => replayed.Write("C", [4])).Deviation);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(30)]
    public void When_writing_fails_the_game_goes_on_without_a_recording(int writes)
    {
        var recorder = new GameRecorder(_errors);
        recorder.Start(() => Header, start => start(new FullDisk(writes)));
        var held = new bool[Scancode.Count];
        for (var i = 0; i < 40; i++)
        {
            recorder.BeginUpdate(ReplayRig.Frame, ScreenInput.None);
            Assert.Same(held, recorder.Held(held));
        }

        Assert.False(recorder.Active);
        Assert.Equal(FlowRun.Clock, recorder.Clock(FlowRun.Clock));
        Assert.Single(_errors.ToString().Split('\n', StringSplitOptions.RemoveEmptyEntries));
    }

    [Fact]
    public void Without_a_folder_to_write_to_the_game_starts_without_a_recording()
    {
        // A file where the folder should be.
        using var rig = new ReplayRig(withData: false);
        File.WriteAllText(rig.Recordings, "");
        using var run = rig.Start(new UnsteadyOutput(1));

        run.Update(ReplayRig.Frame, ScreenInput.None);

        Assert.True(run.IsRunning);
        Assert.StartsWith("Keine Aufzeichnung: ", rig.Errors.ToString());
    }

    /// <summary>
    /// Synthetic files pass the start check (their checksums are given), but the main menu finds no fonts in them: a crash
    /// within an update that the replay reaches too.
    /// </summary>
    [Fact]
    public void A_crash_replays_without_original_files()
    {
        using var rig = new ReplayRig(withData: false);
        var output = new UnsteadyOutput(1);
        using var run = rig.Start(output);
        var updates = 0;
        var error = Assert.ThrowsAny<Exception>(() =>
        {
            for (; updates < 5_000; updates++)
                run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true));
        });

        using var replay = rig.Start(output, replay: rig.OnlyRecording);
        var replayed = 0;
        var again = Assert.Throws(error.GetType(), () =>
        {
            for (; replayed < 5_000; replayed++)
                replay.Update(ReplayRig.Frame, ScreenInput.None);
        });

        Assert.Equal(updates, replayed);
        Assert.Equal(error.Message, again.Message);
    }

    public static TheoryData<string, string> Refusals => new()
    {
        { "build", "recorded with version 0.8.0+old" },
        { "original", "BOMB.OVR is not the one" },
        { "font", "another 8 x 8 font" },
        { "bossfont", "another 8 x 16 font" },
        { "missing", "Could not find file" },
        { "empty", "No file was given" },
        { "text", "not a recording" },
        { "format", "has format 9" },
    };

    [Theory]
    [MemberData(nameof(Refusals))]
    public void A_recording_that_does_not_fit_is_refused_with_the_reason(string what, string reason)
    {
        using var rig = new ReplayRig(withData: false);
        using (var run = rig.Start(new UnsteadyOutput(1)))
        {
            for (var i = 0; i < 10; i++)
                run.Update(ReplayRig.Frame, ScreenInput.None);
            run.WindowClosed();
        }

        var file = Path.Combine(_folder, "x.bombrec");
        var bytes = File.ReadAllBytes(rig.OnlyRecording);
        switch (what)
        {
            case "missing":
                break;
            case "empty":
                file = "";
                break;
            case "text":
                File.WriteAllText(file, "hello");
                break;
            case "format":
                bytes[7] = 9;
                File.WriteAllBytes(file, bytes);
                break;
            default:
                RecordingCopy.Write(rig.OnlyRecording, file, (kind, payload) =>
                {
                    if (kind != RecordKind.Header)
                        return payload;
                    var header = RecordingHeader.Read(new PayloadReader(payload));
                    header = what switch
                    {
                        "build" => header with { Build = "0.8.0+old" },
                        "original" => header with { Originals = [header.Originals[0], "0", .. header.Originals.Skip(2)] },
                        "font" => header with { ReferenceFont = !header.ReferenceFont },
                        _ => header with { BossFontSha256 = "0" },
                    };
                    var writer = new PayloadWriter();
                    header.Write(writer);
                    return writer.Written.ToArray();
                });
                break;
        }

        using var replay = rig.Start(new UnsteadyOutput(1), replay: file);

        Assert.False(replay.Replaying);
        Assert.Contains("cannot be replayed", ReplayRig.Message(replay));
        Assert.Contains(reason, ReplayRig.Message(replay));
        Assert.Equal(1, replay.ExitCode);
        Assert.Single(Directory.GetFiles(rig.Recordings));
        // A key still held does not close the message, the next one does.
        replay.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true));
        Assert.True(replay.IsRunning);
        replay.Update(ReplayRig.Frame, ScreenInput.None);
        replay.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true));
        Assert.False(replay.IsRunning);
    }

    [Fact]
    public void The_build_names_version_and_commit() => Assert.Matches(@"^0\.9\.0\+[0-9a-f]{40}$", RecordingHeader.CurrentBuild);

    [Fact]
    public void The_last_ten_recordings_stay_and_other_files_are_left_alone()
    {
        string[] others = ["einstellungen.txt", "mein-fehler.bombrec", "2026-12-24_110000.txt"];
        foreach (var name in others)
            File.WriteAllText(Path.Combine(_folder, name), "");
        for (var day = 1; day <= 15; day++)
            CreateRecording(_folder, new DateTime(2026, 12, day, 9, 8, 7));

        var names = Directory.GetFiles(_folder).Select(f => Path.GetFileName(f)!).Except(others).Order(StringComparer.Ordinal);

        Assert.Equal(Enumerable.Range(6, 10).Select(day => $"2026-12-{day:00}_090807.bombrec"), names);
        Assert.All(others, name => Assert.True(File.Exists(Path.Combine(_folder, name))));
    }

    [Fact]
    public void Runs_of_the_same_second_get_files_of_their_own()
    {
        for (var i = 0; i < 12; i++)
            CreateRecording(_folder, FlowRun.Clock);

        var names = Directory.GetFiles(_folder).Select(f => Path.GetFileName(f)!).ToList();
        Assert.Equal(RecordingFiles.Kept, names.Count);
        Assert.Contains("2026-12-13_120000_12.bombrec", names);
        Assert.DoesNotContain("2026-12-13_120000.bombrec", names);
    }

    [Fact]
    public void The_replay_parameter_takes_a_file_and_the_parameters_of_the_original_stay_ignored()
    {
        Assert.Null(ProgramOptions.Parse([]).Replay);
        Assert.Null(ProgramOptions.Parse(["NEW", "SKIP", "/PT"]).Replay);
        Assert.Equal("a b.bombrec", ProgramOptions.Parse(["--replay", "a b.bombrec"]).Replay);
        Assert.Equal("", ProgramOptions.Parse(["--replay"]).Replay);
        Assert.Equal("a", ProgramOptions.Parse(["--replay", "a", "--replay", "b"]).Replay);
    }

    /// <summary>#463 P3-3: with the file forgotten, <c>--report</c> is not taken for it.</summary>
    [Fact]
    public void Both_parameters_are_read_in_any_order()
    {
        Assert.Equal(new ProgramOptions(null, true), ProgramOptions.Parse(["NEW", "--Report"]));
        Assert.Equal(new ProgramOptions("a", true), ProgramOptions.Parse(["--report", "--REPLAY", "a"]));
        Assert.Equal(new ProgramOptions("a", true), ProgramOptions.Parse(["--replay", "a", "--report"]));
        Assert.Equal(new ProgramOptions("", true), ProgramOptions.Parse(["--replay", "--report"]));
        Assert.Equal(new ProgramOptions("", false), ProgramOptions.Parse(["--replay", "--replay"]));
        Assert.Equal(new ProgramOptions("./--report", false), ProgramOptions.Parse(["--replay", "./--report"]));
    }

    [Fact]
    public void The_marker_covers_only_the_bottom_right_corner()
    {
        var rgba = new uint[320 * 200];
        ReplayScreen.Mark(rgba, 320, 200, BitmapFontSubstitute.Create());

        for (var i = 0; i < rgba.Length; i++)
            Assert.Equal(i / 320 >= 192 && i % 320 >= 272, rgba[i] != 0);
        Assert.Contains(0xFFFFFFFF, rgba);
        Assert.Contains(0xFF0000C0, rgba);
    }

    [Fact]
    public void Long_messages_are_wrapped_to_the_width_of_the_screen()
    {
        var screen = new ReplayScreen(BitmapFontSubstitute.Create(), "It is ü " + new string('x', 95) + " end");

        Assert.All(screen.Lines, l => Assert.True(l.Length <= 40, l));
        Assert.Contains(screen.Lines, l => l.StartsWith("It is ?", StringComparison.Ordinal));
        Assert.Contains(screen.Lines, l => l.EndsWith(" end", StringComparison.Ordinal));
        screen.Draw(new UI.Surface());
    }

    /// <summary>A run without original data (title screen) and a copy of its recording with some records changed.</summary>
    private string Changed(ReplayRig rig, Func<RecordKind, int, byte[], byte[]> change, int updates = 40)
    {
        using (var run = rig.Start(new UnsteadyOutput(1)))
        {
            for (var i = 0; i < updates; i++)
                run.Update(ReplayRig.Frame, ScreenInput.None);
            run.WindowClosed();
        }

        var file = Path.Combine(_folder, "changed.bombrec");
        var seen = new Dictionary<RecordKind, int>();
        RecordingCopy.Write(rig.OnlyRecording, file, (kind, payload) =>
        {
            seen[kind] = seen.GetValueOrDefault(kind) + 1;
            return change(kind, seen[kind], payload);
        });
        return file;
    }

    private static byte[] WithHeader(byte[] payload, Func<RecordingHeader, RecordingHeader> change)
    {
        var writer = new PayloadWriter();
        change(RecordingHeader.Read(new PayloadReader(payload))).Write(writer);
        return writer.Written.ToArray();
    }

    /// <summary>Fails the test instead of stopping all if <paramref name="act"/> does not come to an end.</summary>
    private static void WithinLimit(Action act)
    {
        var task = Task.Run(act);
        Assert.True(task.Wait(TimeSpan.FromSeconds(20)), "No end.");
    }

    /// <summary>
    /// #458 P3-1: a time no window delivers would be made up for tick by tick. It is damage, although the checksums are right.
    /// </summary>
    [Theory]
    [InlineData(900_000_000_000 * TimeSpan.TicksPerSecond)]
    [InlineData(365 * TimeSpan.TicksPerDay)]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    public void A_time_no_window_delivers_stops_the_replay(long ticks)
    {
        using var rig = new ReplayRig(withData: false);
        var file = Changed(rig, (kind, n, payload) =>
            kind == RecordKind.Update && n == 20 ? new PayloadWriter().Byte(1).Signed(ticks).Written.ToArray() : payload);

        using var replay = rig.Start(new UnsteadyOutput(1), replay: file);
        WithinLimit(() => Assert.Equal(19, rig.Replay(replay, new UnsteadyOutput(1)).Count));

        Assert.Contains("The recording is damaged in update 20: The time of the update is wrong.", ReplayRig.Message(replay));
    }

    /// <summary>Pauses far longer than the window reports (MonoGame: 0.5 s) replay.</summary>
    [Fact]
    public void A_long_pause_replays()
    {
        using var rig = new ReplayRig(withData: false);
        using (var run = rig.Start(new UnsteadyOutput(1)))
        {
            run.Update(TimeSpan.FromSeconds(10), ScreenInput.None);
            run.Update(TimeSpan.Zero, ScreenInput.None);
            run.WindowClosed();
        }

        using var replay = rig.Start(new UnsteadyOutput(1), replay: rig.OnlyRecording);
        Assert.Equal(2, rig.Replay(replay, new UnsteadyOutput(1)).Count);
        Assert.Contains("The replay is over", ReplayRig.Message(replay));
    }

    /// <summary>#458 P3-1: the message always fits on the screen, with the line that tells how to leave it.</summary>
    [Theory]
    [InlineData(2_000)]
    [InlineData(20_000_000)]
    public void A_huge_build_is_refused_at_once(int length)
    {
        using var rig = new ReplayRig(withData: false);
        var file = Changed(rig, (kind, _, payload) => kind == RecordKind.Header
            ? WithHeader(payload, h => h with { Build = new string('x', length) }) : payload);

        WithinLimit(() =>
        {
            using var replay = rig.Start(new UnsteadyOutput(1), replay: file);
            Assert.Contains("cannot be replayed. The version in the recording is too long.", ReplayRig.Message(replay));
        });
    }

    [Fact]
    public void A_message_of_any_length_fits_on_the_screen()
    {
        foreach (var message in new[] { new string('x', 5_000_000), string.Concat(Enumerable.Repeat("word ", 1_000_000)) })
        {
            ReplayScreen? screen = null;
            WithinLimit(() => screen = new ReplayScreen(BitmapFontSubstitute.Create(), message));
            Assert.True(screen!.Lines.Count <= 200 / 8, $"{screen.Lines.Count} lines");
            Assert.Equal("Press any key to quit.", screen.Lines[^1]);
            Assert.EndsWith("...", screen.Lines[^3]);
        }
    }

    /// <summary>#458 P3-1: a file of another kind or without end is refused before it is read (the files here are sparse).</summary>
    [Theory]
    [InlineData(false, "The file is not a recording")]
    [InlineData(true, "The recording is too large")]
    public void A_huge_file_is_refused_unread(bool magic, string reason)
    {
        var path = Path.Combine(_folder, "huge.bombrec");
        using (var file = File.Create(path))
        {
            if (magic)
                file.Write([.. RecordingFormat.Magic, RecordingFormat.Version]);
            file.SetLength(300_000_000);
        }

        var before = GC.GetAllocatedBytesForCurrentThread();
        var error = Assert.Throws<FormatException>(() => Recording.Load(path));
        Assert.StartsWith(reason, error.Message);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1_000_000);
    }

    private static string[] RecordingNames(string folder) =>
        [.. Directory.GetFiles(folder).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal)];

    /// <summary>
    /// #458 P3-3: after a clock that was fast the new runs follow the newest file, so the last ten runs stay and not the ten
    /// of the wrong time.
    /// </summary>
    [Fact]
    public void After_the_clock_was_set_back_the_last_ten_runs_still_stay()
    {
        using var rig = new ReplayRig(withData: false);
        Directory.CreateDirectory(rig.Recordings);
        for (var i = 0; i < 10; i++)
            File.WriteAllText(Path.Combine(rig.Recordings, $"2030-01-01_1200{i:00}.bombrec"), "");
        for (var i = 0; i < 3; i++)
            rig.Start(new UnsteadyOutput(1), clock: new DateTime(2026, 12, 24, 20, i, 0)).Dispose();

        Assert.Equal([.. Enumerable.Range(3, 7).Select(i => $"2030-01-01_1200{i:00}.bombrec"),
            "2030-01-01_120009_2.bombrec", "2030-01-01_120009_3.bombrec", "2030-01-01_120009_4.bombrec"],
            RecordingNames(rig.Recordings));
    }

    /// <summary>A disk with room for some bytes only.</summary>
    private sealed class SmallDisk(string path, int room) : FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, 0)
    {
        public override void Write(ReadOnlySpan<byte> buffer) => Write(buffer.ToArray(), 0, buffer.Length);

        public override void Write(byte[] buffer, int offset, int count)
        {
            var fits = (int)Math.Min(count, room - Length);
            base.Write(buffer, offset, fits);
            if (fits < count)
                throw new IOException("No space left on device");
        }
    }

    /// <summary>
    /// #458 P3-2: on a full disk no fragment stays and no older recording goes; only a recording with a whole header counts.
    /// </summary>
    [Theory]
    [InlineData(0, false)]
    [InlineData(4, false)]
    [InlineData(100, false)]
    [InlineData(5_000, true)]
    public void A_full_disk_costs_no_older_recording(int room, bool started)
    {
        using var rig = new ReplayRig(withData: false);
        Directory.CreateDirectory(rig.Recordings);
        for (var i = 0; i < 10; i++)
            File.WriteAllText(Path.Combine(rig.Recordings, $"2026-12-01_1200{i:00}.bombrec"), "");
        var before = RecordingNames(rig.Recordings);

        for (var i = 0; i < 3; i++)
        {
            using var run = rig.Start(new UnsteadyOutput(1), create: path => new SmallDisk(path, room));
            for (var n = 0; n < 1_000; n++)
                run.Update(ReplayRig.Frame, new ScreenInput { MouseX = n });
            Assert.True(run.IsRunning);
            Assert.Equal(started, run.RecordingName is not null);
        }

        Assert.Equal(started ? 7 : 10, before.Intersect(RecordingNames(rig.Recordings)).Count());
        Assert.Equal(10, RecordingNames(rig.Recordings).Length);
        Assert.Equal(3, rig.Errors.ToString().Split("Keine Aufzeichnung: No space left on device").Length - 1);
        if (started)
            Assert.All(RecordingNames(rig.Recordings)[7..], f => Recording.Load(Path.Combine(rig.Recordings, f)));
    }

    [Fact]
    public void A_foreign_name_is_never_deleted_or_followed()
    {
        string[] others = ["2030-01-01_120000 kept.bombrec", "x2030-01-01_120000.bombrec", "report-2030-01-01_120000.txt",
            "2030-01-01_120000.bombrec.bak", "2030-01-01_120000_1234567.bombrec", "٢٠٣٠-01-01_120000.bombrec"];
        foreach (var name in others)
            File.WriteAllText(Path.Combine(_folder, name), "");
        for (var i = 0; i < 12; i++)
            CreateRecording(_folder, FlowRun.Clock.AddMinutes(i));

        Assert.All(others, name => Assert.True(File.Exists(Path.Combine(_folder, name)), name));
        Assert.Contains("2026-12-13_121100.bombrec", RecordingNames(_folder));
        Assert.Equal(others.Length + 10, RecordingNames(_folder).Length);
    }

    /// <summary>The hour that comes twice in autumn: the order of the runs stays.</summary>
    [Fact]
    public void In_the_hour_that_comes_twice_the_order_stays()
    {
        var clock = new DateTime(2026, 10, 25, 2, 50, 0);
        for (var i = 0; i < 10; i++)
            CreateRecording(_folder, clock.AddMinutes(i));
        CreateRecording(_folder, new DateTime(2026, 10, 25, 2, 5, 0));
        CreateRecording(_folder, new DateTime(2026, 10, 25, 2, 6, 0));
        CreateRecording(_folder, new DateTime(2026, 10, 25, 3, 0, 0));

        Assert.Equal([.. Enumerable.Range(3, 7).Select(i => $"2026-10-25_025{i}00.bombrec"), "2026-10-25_025900_2.bombrec",
            "2026-10-25_025900_3.bombrec", "2026-10-25_030000.bombrec"], RecordingNames(_folder));
    }

    /// <summary>#458 P3-4: every field of the input and the time come back, whatever they are.</summary>
    [Fact]
    public void Any_input_comes_back()
    {
        var random = new Random(1);
        var stream = new MemoryStream();
        var inputs = new List<(TimeSpan Elapsed, ScreenInput Input)>();
        using (var recorder = new GameRecorder(_errors))
        {
            recorder.Start(() => Header, start => start(stream));
            for (var i = 0; i < 20_000; i++)
            {
                var same = i > 0 && random.Next(3) == 0;
                var elapsed = same ? inputs[^1].Elapsed : TimeSpan.FromTicks(random.NextInt64(0, 10 * TimeSpan.TicksPerSecond));
                var input = new ScreenInput(random.Next(2) == 0, random.Next(2) == 0, (MouseButtons)random.Next(4))
                {
                    Keys = [.. Enumerable.Range(0, random.Next(4)).Select(_ => (ushort)random.Next(0x10000))],
                    MouseX = random.Next(3) == 0 && i > 0 ? inputs[^1].Input.MouseX : random.Next(-5_000, 5_000),
                    MouseY = random.Next(3) == 0 && i > 0 ? inputs[^1].Input.MouseY : random.Next(-5_000, 5_000),
                    Pad = random.Next(3) switch
                    {
                        0 => null,
                        1 when i > 0 => inputs[^1].Input.Pad,
                        _ => new PadInput((PadButtons)random.Next((int)PadButtons.All + 1)),
                    },
                };
                inputs.Add((elapsed, input));
                recorder.BeginUpdate(elapsed, input);
            }
        }

        var replay = new GameReplay(Recording.Read(stream.ToArray()));
        using var rig = new ReplayRig(withData: false);
        using var run = rig.Start(new UnsteadyOutput(1), record: false);
        foreach (var (elapsed, input) in inputs)
        {
            var (time, got) = replay.BeginUpdate(run.Flow!);
            Assert.Equal(elapsed, time);
            Assert.Equal(input.Keys, got.Keys);
            Assert.Equal((input.KeyPressed, input.BothShiftsDown, input.Mouse, input.MouseX, input.MouseY, input.Pad),
                (got.KeyPressed, got.BothShiftsDown, got.Mouse, got.MouseX, got.MouseY, got.Pad));
        }

        Assert.False(replay.HasMore);
    }

    /// <summary>#458 P3-4: the boss screen of a replay shows the drive of the recording, not that of this computer.</summary>
    [Fact]
    public void The_drive_comes_from_the_recording()
    {
        using var rig = new ReplayRig(withData: false);
        var file = Changed(rig, (kind, n, payload) => kind switch
        {
            RecordKind.Header => WithHeader(payload, h => h with { Drive = 'Q' }),
            RecordKind.Update when n == 30 => new PayloadWriter().Byte(0x22).Number(1).Number(BossKeyScreen.F10).Written.ToArray(),
            _ => payload,
        });

        using var replay = rig.Start(new UnsteadyOutput(1), replay: file);
        while (replay.Replaying && replay.Flow!.BossKey.Boss is null)
            replay.Update(ReplayRig.Frame, ScreenInput.None);

        Assert.Equal(@"Q:\>", replay.Flow!.BossKey.Boss!.Prompt);
    }

    /// <summary>#458 P3-4: a program that ends as recorded but with another exit code is a deviation.</summary>
    [Fact]
    public void Another_exit_code_is_a_deviation()
    {
        using var rig = new ReplayRig(withData: false);
        using (var run = rig.Start(new UnsteadyOutput(1)))
        {
            run.Update(ReplayRig.Frame, ScreenInput.None);
            run.Update(ReplayRig.Frame, new ScreenInput(KeyPressed: true) { Keys = [BossKeyScreen.F10] });
            for (var i = 0; run.IsRunning; i++)
            {
                Assert.True(i < 100);
                run.Update(ReplayRig.Frame, i % 2 == 0 ? ScreenInput.None
                    : new ScreenInput(KeyPressed: true) { Keys = [BiosKey.Escape] });
            }
        }

        var file = Path.Combine(_folder, "changed.bombrec");
        foreach (var exitCode in (int[])[0, 1])
        {
            RecordingCopy.Write(rig.OnlyRecording, file, (kind, payload) => kind == RecordKind.End
                ? new PayloadWriter().Byte((byte)RecordingEnd.ProgramEnded).Number(0).Signed(exitCode).Written.ToArray() : payload);
            using var replay = rig.Start(new UnsteadyOutput(1), replay: file);
            rig.Replay(replay, new UnsteadyOutput(1));

            Assert.Contains(exitCode == 0 ? "ended here as recorded" : "the program ended in another way", ReplayRig.Message(replay));
            Assert.Equal(exitCode, replay.ExitCode);
        }
    }
}
