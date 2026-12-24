namespace BombRedone.Desktop;

/// <summary>
/// Appends records to a recording (<see cref="RecordingFormat"/>). Each record goes to the stream in one write before
/// <see cref="Write"/> returns; on an unbuffered file (<see cref="RecordingFiles.Create"/>) the operating system has it then,
/// so it outlives a crash of the program.
/// </summary>
internal sealed class RecordingWriter : IDisposable
{
    private readonly Stream _stream;
    private byte[] _record = new byte[64];
    private uint _crc;

    /// <summary>Writes the start of the file.</summary>
    public RecordingWriter(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        _stream = stream;
        byte[] start = [.. RecordingFormat.Magic, RecordingFormat.Version];
        _crc = RecordingFormat.Crc(0, start);
        _stream.Write(start);
    }

    public void Write(RecordKind kind, ReadOnlySpan<byte> payload)
    {
        var needed = 1 + 10 + payload.Length + RecordingFormat.ChecksumLength;
        if (_record.Length < needed)
            _record = new byte[needed];
        var length = 0;
        _record[length++] = (byte)kind;
        if (RecordingFormat.HasPayload(kind))
        {
            var rest = (uint)payload.Length;
            for (; rest >= 0x80; rest >>= 7)
                _record[length++] = (byte)(rest | 0x80);
            _record[length++] = (byte)rest;
            payload.CopyTo(_record.AsSpan(length));
            length += payload.Length;
        }
        else if (!payload.IsEmpty)
        {
            throw new ArgumentException($"A record {kind} has no payload.", nameof(payload));
        }

        _crc = RecordingFormat.Crc(_crc, _record.AsSpan(0, length));
        _record[length++] = (byte)_crc;
        _record[length++] = (byte)(_crc >> 8);
        _stream.Write(_record, 0, length);
    }

    public void Dispose() => _stream.Dispose();
}
