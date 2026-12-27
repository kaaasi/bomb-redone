using System.Buffers;
using System.Security.Cryptography;
using System.Text;

namespace BombRedone.Desktop;

/// <summary>Kinds of the records of a recording (<see cref="RecordingWriter"/>). From 0x80 on a record has no payload.</summary>
internal enum RecordKind : byte
{
    /// <summary>What the program run started with (<see cref="RecordingHeader"/>); always the first record.</summary>
    Header = 1,

    /// <summary>Elapsed time and input of one update; the answers given during the update follow it.</summary>
    Update = 2,

    /// <summary>The held-key table, as the list of its held scancodes.</summary>
    Held = 3,

    /// <summary>Answer of <see cref="IPlaybackSoundOutput.TurnEnded"/>.</summary>
    TurnEnded = 4,

    /// <summary>The time of day that seeds Random.</summary>
    Clock = 5,

    /// <summary>Contents of BOMB.CFG.</summary>
    Config = 6,

    SaveNames = 7,
    SaveExists = 8,
    SaveRead = 9,
    SaveWrite = 10,
    SaveDelete = 11,

    /// <summary>RandSeed and checksum of the screen after an update.</summary>
    Checkpoint = 12,

    /// <summary>The program run ended regularly (<see cref="RecordingEnd"/>). A run that crashed has none.</summary>
    End = 13,

    /// <summary>
    /// The changed keys of a turn (<see cref="KeyBindings"/>), asked when the key overview opens, because it shows them. The
    /// held-key table is recorded after their translation.
    /// </summary>
    Bindings = 14,

    /// <summary>
    /// The gamepad is used or not, and the buttons of a turn (<see cref="PadBindings"/>), asked when the player selection or
    /// the load dialog opens. The buttons down are in <see cref="Update"/>.
    /// </summary>
    Gamepad = 15,

    /// <summary>The held-key table is the same as in the answer before.</summary>
    HeldSame = 0x80,
}

/// <summary>How a recorded program run ended.</summary>
internal enum RecordingEnd : byte
{
    /// <summary>The screens ended the program.</summary>
    ProgramEnded = 1,

    /// <summary>The player closed the window.</summary>
    WindowClosed = 2,
}

/// <summary>Outcome of a recorded access to files; the exceptions the game (or FolderSaveStorage) tells apart.</summary>
internal enum RecordedOutcome : byte
{
    Ok = 0,

    /// <summary>There is no such file (only <see cref="RecordKind.Config"/>).</summary>
    Missing = 1,
    FileNotFound = 2,
    DirectoryNotFound = 3,
    IoError = 4,
    AccessDenied = 5,
    BadArgument = 6,
    OtherError = 7,
}

/// <summary>Conversion between exceptions and <see cref="RecordedOutcome"/>. Messages are not kept: they hold paths of the player.</summary>
internal static class RecordedOutcomes
{
    public static RecordedOutcome Of(Exception e) => e switch
    {
        FileNotFoundException => RecordedOutcome.FileNotFound,
        DirectoryNotFoundException => RecordedOutcome.DirectoryNotFound,
        IOException => RecordedOutcome.IoError,
        UnauthorizedAccessException => RecordedOutcome.AccessDenied,
        ArgumentException => RecordedOutcome.BadArgument,
        _ => RecordedOutcome.OtherError,
    };

    /// <summary>The exception the game got, without its original message.</summary>
    public static Exception ToException(RecordedOutcome outcome, string what)
    {
        var message = $"{what}: recorded error {outcome}";
        return outcome switch
        {
            RecordedOutcome.FileNotFound => new FileNotFoundException(message),
            RecordedOutcome.DirectoryNotFound => new DirectoryNotFoundException(message),
            RecordedOutcome.IoError => new IOException(message),
            RecordedOutcome.AccessDenied => new UnauthorizedAccessException(message),
            RecordedOutcome.BadArgument => new ArgumentException(message),
            _ => new InvalidOperationException(message),
        };
    }
}

/// <summary>
/// Frame of a recording: 7 bytes "BOMBREC", the format version, then the records, each: kind (1 byte), length of the payload
/// (<see cref="PayloadWriter.Number"/>; not for kinds from 0x80 on), payload, checksum (2 bytes, little-endian).
/// </summary>
/// <remarks>
/// The checksum is the low half of a CRC-32 that runs over the whole file up to the end of the payload, so a lost, repeated
/// or exchanged record is found as well as a changed byte.
/// </remarks>
internal static class RecordingFormat
{
    /// <summary>File extension; blocked in .gitignore and originalschutz_pruefen.py (a recording may hold saved games).</summary>
    public const string Extension = ".bombrec";

    /// <summary>2: <see cref="RecordKind.Bindings"/>; 3: the gamepad (<see cref="RecordKind.Gamepad"/>, the buttons in each update).</summary>
    public const byte Version = 3;

    public static ReadOnlySpan<byte> Magic => "BOMBREC"u8;

    public const int ChecksumLength = 2;

    public static bool HasPayload(RecordKind kind) => (byte)kind < 0x80;

    private static readonly uint[] CrcTable = BuildCrcTable();

    /// <summary>Continues the CRC-32 (polynomial EDB88320h) over <paramref name="data"/>.</summary>
    public static uint Crc(uint crc, ReadOnlySpan<byte> data)
    {
        crc = ~crc;
        foreach (var b in data)
            crc = CrcTable[(byte)(crc ^ b)] ^ (crc >> 8);
        return ~crc;
    }

    private static uint[] BuildCrcTable()
    {
        var table = new uint[256];
        for (var i = 0u; i < 256; i++)
        {
            var c = i;
            for (var k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[i] = c;
        }

        return table;
    }
}

/// <summary>Builds the payload of a record.</summary>
internal sealed class PayloadWriter
{
    private readonly ArrayBufferWriter<byte> _buffer = new(64);

    public ReadOnlySpan<byte> Written => _buffer.WrittenSpan;

    public PayloadWriter Clear()
    {
        _buffer.ResetWrittenCount();
        return this;
    }

    public PayloadWriter Byte(byte value)
    {
        _buffer.GetSpan(1)[0] = value;
        _buffer.Advance(1);
        return this;
    }

    /// <summary>Seven bits per byte from the low end, bit 7 set in all but the last one.</summary>
    public PayloadWriter Number(ulong value)
    {
        for (; value >= 0x80; value >>= 7)
            Byte((byte)(value | 0x80));
        return Byte((byte)value);
    }

    /// <summary>A signed number, small magnitudes short (0, -1, 1, -2, ...).</summary>
    public PayloadWriter Signed(long value) => Number((ulong)(value << 1) ^ (ulong)(value >> 63));

    /// <summary>Length and bytes.</summary>
    public PayloadWriter Bytes(ReadOnlySpan<byte> data)
    {
        Number((ulong)data.Length);
        _buffer.Write(data);
        return this;
    }

    public PayloadWriter Text(string text) => Bytes(Encoding.UTF8.GetBytes(text));
}

/// <summary>Reads the payload of a record; <see cref="FormatException"/> if it does not fit.</summary>
internal ref struct PayloadReader(ReadOnlySpan<byte> data)
{
    private ReadOnlySpan<byte> _rest = data;

    public byte Byte()
    {
        if (_rest.IsEmpty)
            throw new FormatException("A record of the recording is too short.");
        var value = _rest[0];
        _rest = _rest[1..];
        return value;
    }

    public ulong Number()
    {
        var value = 0UL;
        for (var shift = 0; shift < 64; shift += 7)
        {
            var b = Byte();
            value |= (ulong)(b & 0x7F) << shift;
            if (b < 0x80)
                return value;
        }

        throw new FormatException("A number in the recording is too long.");
    }

    public long Signed()
    {
        var value = Number();
        return (long)(value >> 1) ^ -(long)(value & 1);
    }

    /// <summary>A number of items, each at least one byte long, so a damaged count cannot ask for much memory.</summary>
    public int Count()
    {
        var count = Number();
        return count <= (ulong)_rest.Length ? (int)count : throw new FormatException("A list in the recording is too long.");
    }

    public byte[] Bytes()
    {
        var length = Count();
        var value = _rest[..length].ToArray();
        _rest = _rest[length..];
        return value;
    }

    public string Text() => Encoding.UTF8.GetString(Bytes());

    /// <summary>The payload must be used up.</summary>
    public readonly void End()
    {
        if (!_rest.IsEmpty)
            throw new FormatException("A record of the recording is too long.");
    }
}

/// <summary>Checksums kept in a recording.</summary>
internal static class RecordingHash
{
    /// <summary>First 8 bytes of the SHA-256 as a number.</summary>
    public static ulong Short(ReadOnlySpan<byte> data)
    {
        Span<byte> hash = stackalloc byte[SHA256.HashSizeInBytes];
        SHA256.HashData(data, hash);
        return System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(hash);
    }
}
