using System.Globalization;
using System.Text.RegularExpressions;

namespace BombRedone.Desktop;

/// <summary>
/// The files of the recordings (decision R8-D1 = A of the user, 23.12.2026): every program run writes one, the last
/// <see cref="Kept"/> stay. Only files with a name given here are deleted; a renamed one is the player's.
/// </summary>
internal static partial class RecordingFiles
{
    /// <summary>Recordings kept, the one being written included.</summary>
    public const int Kept = 10;

    /// <summary><c>%LOCALAPPDATA%\BombRedone</c>, the folder of the remake's own files; null if the system names none.</summary>
    public static string? DefaultFolder()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrEmpty(local) ? null : Path.Combine(local, "BombRedone");
    }

    /// <summary>Deletes the oldest recordings and creates the file for a run that starts at <paramref name="now"/>.</summary>
    /// <returns>An unbuffered file: each write goes to the operating system before it returns.</returns>
    public static FileStream Create(string folder, DateTime now)
    {
        Directory.CreateDirectory(folder);
        DeleteOld(folder);
        var name = now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
        for (var n = 1; ; n++)
        {
            var path = Path.Combine(folder, (n == 1 ? name : $"{name}_{n}") + RecordingFormat.Extension);
            try
            {
                return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0);
            }
            catch (IOException) when (n < 100 && File.Exists(path))
            {
                // Another run started within the same second.
            }
        }
    }

    private static void DeleteOld(string folder)
    {
        var files = Directory.EnumerateFiles(folder)
            .Select(path => (Path: path, Match: OwnName().Match(Path.GetFileName(path))))
            .Where(f => f.Match.Success)
            .OrderByDescending(f => f.Match.Groups[1].Value, StringComparer.Ordinal)
            .ThenByDescending(f => f.Match.Groups[2].Success ? int.Parse(f.Match.Groups[2].Value, CultureInfo.InvariantCulture) : 1);
        foreach (var (path, _) in files.Skip(Kept - 1))
        {
            try
            {
                File.Delete(path);
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                // In use (a second game, a replay) or protected: the next start tries again.
            }
        }
    }

    [GeneratedRegex(@"^(\d{4}-\d{2}-\d{2}_\d{6})(?:_(\d{1,3}))?\.bombrec$", RegexOptions.CultureInvariant)]
    private static partial Regex OwnName();
}
