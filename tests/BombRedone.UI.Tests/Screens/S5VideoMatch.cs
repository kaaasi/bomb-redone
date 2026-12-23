namespace BombRedone.UI.Tests.Screens;

/// <summary>
/// Compares the frames of a video of session 5 (<see cref="S5Video"/>) with the screens the remake passes through
/// (spur bilder-s5, docs/analyse/bildvergleich-s5.md section 1): only the frame and the field (8..312 × 28..192, the
/// header comes from the turn view) and only the palette indices (the DAC rotates and runs on its own clock).
/// </summary>
internal static class S5VideoMatch
{
    private const int Left = 8, Top = 28, Right = 312, Bottom = 192;

    /// <summary>
    /// Pairs (video frame, remake screen) that are equal in the field, in order: each video frame is looked up among the
    /// remake screens from the last match on. A video frame without a partner was taken between two remake screens
    /// (the original draws on while the video takes its frame; the remake reports screens only at its frame points).
    /// </summary>
    public static List<(int Video, int Remake)> Matches(IReadOnlyList<byte[]> remake, IReadOnlyList<S5VideoFrame> video)
    {
        var index = new Dictionary<string, List<int>>();
        for (var k = 0; k < remake.Count; k++)
        {
            var key = Key(remake[k]);
            if (!index.TryGetValue(key, out var list))
                index[key] = list = [];
            list.Add(k);
        }

        var result = new List<(int, int)>();
        var from = 0;
        for (var v = 0; v < video.Count; v++)
        {
            if (!index.TryGetValue(Key(video[v].Pixels), out var list))
                continue;
            var k = list.FindIndex(i => i >= from);
            if (k < 0)
                continue;
            from = list[k];
            result.Add((v, from));
        }

        return result;
    }

    /// <summary>Distinct remake screens that the video shows (screens shown by several video frames count once).</summary>
    public static int DistinctRemakeScreens(List<(int Video, int Remake)> matches) => matches.Select(m => m.Remake).Distinct().Count();

    /// <summary>
    /// The first of the equal screens (field) that end at <paramref name="index"/>: a landslide that moves nothing reports the
    /// same screen before and after it (#428), and <see cref="Matches"/> finds the first.
    /// </summary>
    public static int FirstEqual(IReadOnlyList<byte[]> remake, int index)
    {
        var key = Key(remake[index]);
        while (index > 0 && Key(remake[index - 1]) == key)
            index--;
        return index;
    }

    private static string Key(byte[] pixels)
    {
        var field = new byte[(Right - Left + 1) * (Bottom - Top + 1)];
        for (var y = Top; y <= Bottom; y++)
            Array.Copy(pixels, y * 320 + Left, field, (y - Top) * (Right - Left + 1), Right - Left + 1);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(field));
    }
}
