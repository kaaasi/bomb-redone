namespace BombRedone.Desktop;

/// <summary>A recording read back: its records up to the end or to the first damage.</summary>
internal sealed class Recording
{
    /// <summary>
    /// Largest file read: over 40 hours of play (2.5 to 2.9 MB each). Anything larger is no recording of a game, or its replay
    /// would take days to come to its end.
    /// </summary>
    public const int MaxBytes = 128_000_000;

    private readonly byte[] _data;
    private readonly List<(RecordKind Kind, int Start, int Length)> _records;

    private Recording(byte[] data, RecordingHeader header, List<(RecordKind, int, int)> records, int? damagedAt)
    {
        _data = data;
        Header = header;
        _records = records;
        DamagedAt = damagedAt;
    }

    public RecordingHeader Header { get; }

    /// <summary>
    /// Offset of the first byte that is no complete, correct record; null if the file is whole. The update before the damage is
    /// left out, because answers given in it may be missing.
    /// </summary>
    public int? DamagedAt { get; }

    /// <summary>Records after the header.</summary>
    public int Count => _records.Count;

    public RecordKind KindOf(int index) => _records[index].Kind;

    public ReadOnlySpan<byte> PayloadOf(int index) => _data.AsSpan(_records[index].Start, _records[index].Length);

    /// <summary>Reads a file, also one a running game still writes.</summary>
    /// <exception cref="FormatException">The file is no recording, or its start is damaged.</exception>
    public static Recording Load(string path)
    {
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        var length = file.Length;
        var start = new byte[RecordingFormat.Magic.Length + 1];
        var read = file.ReadAtLeast(start, start.Length, throwOnEndOfStream: false);
        CheckStart(start.AsSpan(0, read));
        if (length > MaxBytes)
            throw new FormatException($"The recording is too large ({length / 1_000_000} MB, at most {MaxBytes / 1_000_000} MB).");
        // What a running game appends from here on is left out.
        var data = new byte[Math.Max(length, start.Length)];
        start.CopyTo(data, 0);
        read += file.ReadAtLeast(data.AsSpan(read), data.Length - read, throwOnEndOfStream: false);
        return Read(read == data.Length ? data : data[..read]);
    }

    /// <summary>The first bytes of the file: magic and version.</summary>
    private static void CheckStart(ReadOnlySpan<byte> start)
    {
        var magic = RecordingFormat.Magic.Length;
        if (start.Length <= magic || !start[..magic].SequenceEqual(RecordingFormat.Magic))
            throw new FormatException("The file is not a recording of Bomb Redone.");
        if (start[magic] != RecordingFormat.Version)
            throw new FormatException($"The recording has format {start[magic]}, this version reads format {RecordingFormat.Version}.");
    }

    /// <inheritdoc cref="Load"/>
    public static Recording Read(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        CheckStart(data);
        var start = RecordingFormat.Magic.Length + 1;

        var records = new List<(RecordKind Kind, int Start, int Length)>();
        var crc = RecordingFormat.Crc(0, data.AsSpan(0, start));
        var at = start;
        int? damagedAt = null;
        while (at < data.Length)
        {
            if (Next(data, at, ref crc) is not { } record)
            {
                damagedAt = at;
                break;
            }

            records.Add(record);
            at = record.Start + record.Length + RecordingFormat.ChecksumLength;
        }

        if (records.Count == 0 || records[0].Kind != RecordKind.Header)
            throw new FormatException("The start of the recording is damaged.");
        var header = RecordingHeader.Read(new PayloadReader(data.AsSpan(records[0].Start, records[0].Length)));
        records.RemoveAt(0);
        if (damagedAt is not null && records.FindLastIndex(r => r.Kind == RecordKind.Update) is >= 0 and var last)
            records.RemoveRange(last, records.Count - last);
        return new Recording(data, header, records, damagedAt);
    }

    /// <summary>The record at <paramref name="at"/>, or null if it is cut off or its checksum is wrong.</summary>
    private static (RecordKind Kind, int Start, int Length)? Next(byte[] data, int at, ref uint crc)
    {
        var kind = (RecordKind)data[at];
        var start = at + 1;
        var length = 0L;
        if (RecordingFormat.HasPayload(kind))
        {
            for (var shift = 0; ; shift += 7)
            {
                if (start >= data.Length || shift > 28)
                    return null;
                var b = data[start++];
                length |= (long)(b & 0x7F) << shift;
                if (b < 0x80)
                    break;
            }
        }

        if (length > data.Length - start - RecordingFormat.ChecksumLength)
            return null;
        var end = start + (int)length;
        crc = RecordingFormat.Crc(crc, data.AsSpan(at, end - at));
        return data[end] == (byte)crc && data[end + 1] == (byte)(crc >> 8) ? (kind, start, (int)length) : null;
    }
}
