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
        using var recorder = new GameRecorder(() => RecordingFiles.Create(_folder, FlowRun.Clock), _errors);
        recorder.Start(() => Header);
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
        using (var recorder = new GameRecorder(() => stream, _errors))
        {
            recorder.Start(() => Header);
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
        using (var recorder = new GameRecorder(() => stream, _errors))
        {
            recorder.Start(() => Header);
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
        var recorder = new GameRecorder(() => new FullDisk(writes), _errors);
        recorder.Start(() => Header);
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
            RecordingFiles.Create(_folder, new DateTime(2026, 12, day, 9, 8, 7)).Dispose();

        var names = Directory.GetFiles(_folder).Select(f => Path.GetFileName(f)!).Except(others).Order(StringComparer.Ordinal);

        Assert.Equal(Enumerable.Range(6, 10).Select(day => $"2026-12-{day:00}_090807.bombrec"), names);
        Assert.All(others, name => Assert.True(File.Exists(Path.Combine(_folder, name))));
    }

    [Fact]
    public void Runs_of_the_same_second_get_files_of_their_own()
    {
        for (var i = 0; i < 12; i++)
            RecordingFiles.Create(_folder, FlowRun.Clock).Dispose();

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
}
