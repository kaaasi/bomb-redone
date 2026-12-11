using System.Buffers.Binary;
using System.IO.Compression;

namespace BombRedone.UI.Tests.Screens;

/// <summary>One frame of a DOSBox video: palette indices (row by row) and the palette (256 × RGB, 8 bit).</summary>
internal sealed record S5VideoFrame(byte[] Pixels, byte[] Palette);

/// <summary>
/// Reader for the videos of DOSBox session 5 (spur bilder-s5, docs/analyse/bildvergleich-s5.md): AVI with the DOSBox
/// codec ZMBV (Zip Motion Blocks Video) in 8 bit. The CI has no ffmpeg and the videos never enter the repository
/// (AGENTS.md 2.1), so the tests decode them themselves. Only what DOSBox 0.74 writes is supported: 8-bit frames, zlib
/// compression, one zlib stream per key frame (each frame ends with a sync flush), palette with every key frame and as
/// XOR delta (flag 2) in the other frames. Checked against <c>ffmpeg -i &lt;avi&gt; -pix_fmt pal8</c> (report section 1).
/// </summary>
internal static class S5Video
{
    private const int KeyFrame = 1, DeltaPalette = 2;

    /// <summary>All frames in order; an empty chunk repeats the previous frame (DOSBox drops a frame that did not change).</summary>
    public static List<S5VideoFrame> Read(string path)
    {
        var data = File.ReadAllBytes(path);
        if (Tag(data, 0) != "RIFF" || Tag(data, 8) != "AVI ")
            throw new InvalidDataException("Not an AVI file.");
        var (width, height) = (0, 0);
        var chunks = new List<byte[]>();
        Walk(data, 12, data.Length, ref width, ref height, chunks);
        if (width <= 0 || height <= 0)
            throw new InvalidDataException("No video format.");

        var frames = new List<S5VideoFrame>();
        var pixels = new byte[width * height];
        var previous = new byte[width * height];
        var palette = new byte[768];
        MemoryStream? compressed = null;
        ZLibStream? inflater = null;
        var (blockWidth, blockHeight) = (0, 0);
        for (var c = 0; c < chunks.Count; c++)
        {
            var chunk = chunks[c];
            if (chunk.Length == 0)
            {
                if (frames.Count == 0)
                    throw new InvalidDataException("Empty first frame.");
                frames.Add(frames[^1]);
                continue;
            }

            var flags = chunk[0];
            if ((flags & KeyFrame) != 0)
            {
                if (chunk[3] != 1 || chunk[4] != 4)
                    throw new InvalidDataException($"Unsupported ZMBV key frame (compression {chunk[3]}, format {chunk[4]}).");
                (blockWidth, blockHeight) = (chunk[5], chunk[6]);

                // A new zlib stream: the compressed data of this key frame and of all frames up to the next one.
                compressed = new MemoryStream();
                for (var k = c; k < chunks.Count; k++)
                {
                    var next = chunks[k];
                    if (k > c && next.Length > 0 && (next[0] & KeyFrame) != 0)
                        break;
                    if (next.Length > 0)
                        compressed.Write(next, k == c ? 7 : 1, next.Length - (k == c ? 7 : 1));
                }

                compressed.Position = 0;
                inflater = new ZLibStream(compressed, CompressionMode.Decompress);
                ReadExactly(inflater, palette);
                ReadExactly(inflater, pixels);
            }
            else
            {
                if (inflater is null)
                    throw new InvalidDataException("Delta frame before the first key frame.");
                if ((flags & DeltaPalette) != 0)
                {
                    var delta = new byte[768];
                    ReadExactly(inflater, delta);
                    for (var i = 0; i < 768; i++)
                        palette[i] ^= delta[i];
                }

                DecodeDelta(inflater, previous, pixels, width, height, blockWidth, blockHeight);
            }

            frames.Add(new S5VideoFrame(pixels.ToArray(), palette.ToArray()));
            Array.Copy(pixels, previous, pixels.Length);
        }

        return frames;
    }

    /// <summary>Motion vectors per block (dx, dy shifted left by one, bit 0 of dx = XOR data follows), then the XOR data.</summary>
    private static void DecodeDelta(Stream inflater, byte[] previous, byte[] pixels, int width, int height, int blockWidth,
        int blockHeight)
    {
        var blocksX = (width + blockWidth - 1) / blockWidth;
        var blocksY = (height + blockHeight - 1) / blockHeight;
        var vectors = new byte[(blocksX * blocksY * 2 + 3) & ~3];
        ReadExactly(inflater, vectors);
        var block = 0;
        for (var by = 0; by < blocksY; by++)
        {
            for (var bx = 0; bx < blocksX; bx++, block++)
            {
                var x0 = bx * blockWidth;
                var y0 = by * blockHeight;
                var w = Math.Min(blockWidth, width - x0);
                var h = Math.Min(blockHeight, height - y0);
                var dx = (sbyte)vectors[2 * block] >> 1;
                var dy = (sbyte)vectors[2 * block + 1] >> 1;
                var xored = (vectors[2 * block] & 1) != 0;
                for (var j = 0; j < h; j++)
                {
                    var sy = y0 + j + dy;
                    for (var i = 0; i < w; i++)
                    {
                        var sx = x0 + i + dx;
                        pixels[(y0 + j) * width + x0 + i] =
                            sy < 0 || sy >= height || sx < 0 || sx >= width ? (byte)0 : previous[sy * width + sx];
                    }
                }

                if (!xored)
                    continue;
                var xor = new byte[w * h];
                ReadExactly(inflater, xor);
                for (var j = 0; j < h; j++)
                {
                    for (var i = 0; i < w; i++)
                        pixels[(y0 + j) * width + x0 + i] ^= xor[j * w + i];
                }
            }
        }
    }

    /// <summary>Collects the video chunks (##dc / ##db) of the movi list and the size from the stream format (strf).</summary>
    private static void Walk(byte[] data, int start, int end, ref int width, ref int height, List<byte[]> chunks)
    {
        var p = start;
        while (p + 8 <= end)
        {
            var id = Tag(data, p);
            var size = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(p + 4));
            var body = p + 8;
            if (id is "LIST" or "RIFF")
            {
                Walk(data, body + 4, Math.Min(end, body + size), ref width, ref height, chunks);
            }
            else if (id == "strf" && width == 0 && size >= 40)
            {
                width = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(body + 4));
                height = Math.Abs(BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(body + 8)));
            }
            else if (id.Length == 4 && id[2] == 'd' && (id[3] == 'c' || id[3] == 'b'))
            {
                chunks.Add(data.AsSpan(body, size).ToArray());
            }

            p = body + size + (size & 1);
        }
    }

    private static string Tag(byte[] data, int at) => System.Text.Encoding.ASCII.GetString(data, at, 4);

    private static void ReadExactly(Stream stream, byte[] buffer) => stream.ReadExactly(buffer);
}
