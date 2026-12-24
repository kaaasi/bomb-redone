using System.Reflection;
using System.Security.Cryptography;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>What a program run depends on from its start; a replay is only right with the same.</summary>
/// <param name="Build">Version with commit (<see cref="CurrentBuild"/>).</param>
/// <param name="Drive">Drive letter of the boss screen.</param>
/// <param name="ReferenceFont">The 8 × 8 font is the reference font, not the substitute.</param>
/// <param name="FontSha256">Checksum of the 8 × 8 font.</param>
/// <param name="ReferenceBossFont">The 8 × 16 font is the reference font, not the stand-in.</param>
/// <param name="BossFontSha256">Checksum of the 8 × 16 font.</param>
/// <param name="Originals">Checksums of the four original files, in the order of <see cref="GameDataCheck.RequiredFiles"/>.</param>
internal sealed record RecordingHeader(string Build, char Drive, bool ReferenceFont, string FontSha256,
    bool ReferenceBossFont, string BossFontSha256, IReadOnlyList<string> Originals)
{
    /// <summary>Longest version read, twice as long as <see cref="CurrentBuild"/>: it is shown when it does not match.</summary>
    private const int MaxBuild = 100;

    /// <summary>
    /// Version of the program with the commit it was built from, "0.9.0+&lt;sha&gt;". The SDK puts the commit there
    /// (SourceRevisionId); a build from changed sources names the commit it started from, which only the checkpoints reveal.
    /// </summary>
    public static string CurrentBuild { get; } = typeof(RecordingHeader).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? StartCheck.Version;

    /// <summary>The header of this program run.</summary>
    public static RecordingHeader Of(GameFlow flow, GameData data, char drive)
    {
        var font = new List<byte>();
        for (var c = 0; c < flow.DefaultFont.Font.CharCount; c++)
            font.AddRange(flow.DefaultFont.Font.GetRows((byte)c));
        var bossFont = new List<byte>();
        for (var c = 0; c < 256; c++)
            bossFont.AddRange(flow.BossFont.GetRows((byte)c));
        return new RecordingHeader(CurrentBuild, drive, flow.DefaultFont.Origin == BitmapFontOrigin.Reference, Sha256([.. font]),
            flow.BossFont.IsReference, Sha256([.. bossFont]),
            [.. GameDataCheck.RequiredFiles.Select(name => Sha256(File.ReadAllBytes(data.Require(name))))]);
    }

    /// <summary>Why a run with <paramref name="current"/> cannot replay this one (English, ASCII); null if it can.</summary>
    public string? Mismatch(RecordingHeader current)
    {
        if (Build != current.Build)
            return $"It was recorded with version {Build}, this is {current.Build}.";
        for (var i = 0; i < GameDataCheck.RequiredFiles.Count; i++)
        {
            if (Originals[i] != current.Originals[i])
                return $"The original file {GameDataCheck.RequiredFiles[i]} is not the one of the recording.";
        }

        if (ReferenceFont != current.ReferenceFont || FontSha256 != current.FontSha256)
            return FontMismatch("8 x 8", ReferenceFont, current.ReferenceFont);
        if (ReferenceBossFont != current.ReferenceBossFont || BossFontSha256 != current.BossFontSha256)
            return FontMismatch("8 x 16", ReferenceBossFont, current.ReferenceBossFont);
        return null;
    }

    private static string FontMismatch(string size, bool recorded, bool current) =>
        $"It was recorded with another {size} font ({Name(recorded)}, here {Name(current)}).";

    private static string Name(bool reference) => reference ? "reference font" : "substitute font";

    public void Write(PayloadWriter payload)
    {
        payload.Text(Build).Byte((byte)Drive);
        payload.Byte(ReferenceFont ? (byte)1 : (byte)0).Text(FontSha256);
        payload.Byte(ReferenceBossFont ? (byte)1 : (byte)0).Text(BossFontSha256);
        foreach (var sha in Originals)
            payload.Text(sha);
    }

    public static RecordingHeader Read(PayloadReader payload)
    {
        var build = payload.Text();
        if (build.Length > MaxBuild)
            throw new FormatException("The version in the recording is too long.");
        var drive = (char)payload.Byte();
        var referenceFont = payload.Byte() != 0;
        var font = payload.Text();
        var referenceBossFont = payload.Byte() != 0;
        var bossFont = payload.Text();
        var originals = new string[GameDataCheck.RequiredFiles.Count];
        for (var i = 0; i < originals.Length; i++)
            originals[i] = payload.Text();
        payload.End();
        return new RecordingHeader(build, drive, referenceFont, font, referenceBossFont, bossFont, originals);
    }

    private static string Sha256(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));
}
