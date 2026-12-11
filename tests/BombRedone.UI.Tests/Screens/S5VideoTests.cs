using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// The ZMBV reader <see cref="S5Video"/> with a synthetic AVI (no original data): a key frame, a delta frame with a moved
/// block, XOR data and a palette delta, and an empty chunk that repeats the frame. The real videos are checked against
/// ffmpeg in docs/analyse/bildvergleich-s5.md section 1.
/// </summary>
public sealed class S5VideoTests
{
    private const int Width = 4, Height = 2;

    [Fact]
    public void Key_frame_delta_frame_and_repeated_frame_are_decoded()
    {
        var palette = new byte[768];
        palette[3] = 252;
        byte[] key = [1, 2, 3, 4, 5, 6, 7, 8];

        var zlib = new MemoryStream();
        var deflate = new ZLibStream(zlib, CompressionLevel.Optimal, leaveOpen: true);
        deflate.Write(palette);
        deflate.Write(key);
        deflate.Flush();
        var first = zlib.ToArray();

        // Blocks of 2 × 2: block 0 copies from x + 1 (dx = 1) and has XOR data, block 1 copies itself; vectors padded to 4.
        var paletteDelta = new byte[768];
        paletteDelta[4] = 8;
        deflate.Write(paletteDelta);
        deflate.Write([1 << 1 | 1, 0, 0, 0]);
        deflate.Write([0x10, 0, 0, 0x20]);
        deflate.Flush();
        var second = zlib.ToArray()[first.Length..];

        byte[] keyChunk = [1, 0, 1, 1, 4, 2, 2, .. first];
        byte[] deltaChunk = [2, .. second];
        var path = WriteAvi([keyChunk, deltaChunk, []]);
        List<S5VideoFrame> frames;
        try
        {
            frames = S5Video.Read(path);
        }
        finally
        {
            File.Delete(path);
        }

        Assert.Equal(3, frames.Count);
        Assert.Equal(key, frames[0].Pixels);
        Assert.Equal(252, frames[0].Palette[3]);
        Assert.Equal([2 ^ 0x10, 3, 3, 4, 6 ^ 0, 7 ^ 0x20, 7, 8], frames[1].Pixels);
        Assert.Equal(8, frames[1].Palette[4]);
        Assert.Equal(frames[1].Pixels, frames[2].Pixels);
    }

    [Fact]
    public void A_file_that_is_no_avi_is_refused()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllBytes(path, new byte[64]);
            Assert.Throws<InvalidDataException>(() => S5Video.Read(path));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string WriteAvi(byte[][] chunks)
    {
        var strf = new byte[40];
        BinaryPrimitives.WriteInt32LittleEndian(strf, 40);
        BinaryPrimitives.WriteInt32LittleEndian(strf.AsSpan(4), Width);
        BinaryPrimitives.WriteInt32LittleEndian(strf.AsSpan(8), Height);
        var hdrl = List("hdrl", List("strl", Chunk("strf", strf)));
        var movi = List("movi", [.. chunks.SelectMany(c => Chunk("00dc", c))]);
        byte[] body = [.. Encoding.ASCII.GetBytes("AVI "), .. hdrl, .. movi];
        var path = Path.GetTempFileName();
        File.WriteAllBytes(path, Chunk("RIFF", body));
        return path;
    }

    private static byte[] List(string type, byte[] content) => Chunk("LIST", [.. Encoding.ASCII.GetBytes(type), .. content]);

    private static byte[] Chunk(string id, byte[] content)
    {
        var size = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(size, content.Length);
        byte[] pad = content.Length % 2 == 1 ? [0] : [];
        return [.. Encoding.ASCII.GetBytes(id), .. size, .. content, .. pad];
    }
}
