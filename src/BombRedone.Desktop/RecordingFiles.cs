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
        var name = now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
        var own = Own(folder);
        // Runs of the same second are numbered on, also when the first ones are deleted already.
        var number = own.Where(f => f.Time == name).Select(f => f.Number).DefaultIfEmpty(0).Max() + 1;
        foreach (var (path, _, _) in own.Skip(Kept - 1))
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

        for (var tries = 0; ; tries++, number++)
        {
            var path = Path.Combine(folder, (number == 1 ? name : $"{name}_{number}") + RecordingFormat.Extension);
            try
            {
                return new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0);
            }
            catch (IOException) when (tries < 10 && File.Exists(path))
            {
                // Another game started at the same moment.
            }
        }
    }

    /// <summary>The recordings with a name given here, the newest first.</summary>
    private static List<(string Path, string Time, int Number)> Own(string folder) =>
        [.. Directory.EnumerateFiles(folder)
            .Select(path => (Path: path, Match: OwnName().Match(Path.GetFileName(path))))
            .Where(f => f.Match.Success)
            .Select(f => (f.Path, Time: f.Match.Groups[1].Value,
                Number: f.Match.Groups[2].Success ? int.Parse(f.Match.Groups[2].Value, CultureInfo.InvariantCulture) : 1))
            .OrderByDescending(f => f.Time, StringComparer.Ordinal)
            .ThenByDescending(f => f.Number)];

    [GeneratedRegex(@"^(\d{4}-\d{2}-\d{2}_\d{6})(?:_(\d{1,6}))?\.bombrec$", RegexOptions.CultureInvariant)]
    private static partial Regex OwnName();
}
