using System.Globalization;
using System.Text.RegularExpressions;

namespace BombRedone.Desktop;

/// <summary>
/// Files of one kind named by their time, "&lt;prefix&gt;2026-12-24_190512&lt;extension&gt;", of which the last ones stay: the
/// recordings (<see cref="RecordingFiles"/>) and the reports (<see cref="ReportFiles"/>). Only files with such a name are
/// deleted; a renamed one is the player's.
/// </summary>
/// <remarks>
/// The names are the only order. A new file therefore always follows the newest one there is: after a clock that was fast (or
/// in the hour that comes twice in autumn) it takes the time of that one with the next number, "_2", "_3" and so on. With its
/// own time it would count as the oldest and be the next to go.
/// </remarks>
/// <param name="kept">Files kept, the new one included.</param>
internal sealed class NumberedFiles(string prefix, string extension, int kept)
{
    private readonly Regex _name = new(
        $@"^{Regex.Escape(prefix)}([0-9]{{4}}-[0-9]{{2}}-[0-9]{{2}}_[0-9]{{6}})(?:_([0-9]{{1,6}}))?{Regex.Escape(extension)}\z",
        RegexOptions.CultureInvariant);

    /// <summary>The files in <paramref name="folder"/>, the oldest first.</summary>
    public IReadOnlyList<string> In(string folder) => [.. Sorted(folder).Select(f => f.Path)];

    /// <summary>Creates the next file; deletes nothing.</summary>
    /// <param name="create">Creates the file, which must not exist; null for the disk (tests pass their own).</param>
    public (Stream File, string Path) Create(string folder, DateTime now, Func<string, Stream>? create = null)
    {
        Directory.CreateDirectory(folder);
        var time = now.ToString("yyyy-MM-dd_HHmmss", CultureInfo.InvariantCulture);
        var number = 1;
        if (Sorted(folder) is [.., var newest] && string.CompareOrdinal(newest.Time, time) >= 0)
            (time, number) = (newest.Time, newest.Number + 1);
        for (var tries = 0; ; tries++, number++)
        {
            var path = Path.Combine(folder, prefix + (number == 1 ? time : $"{time}_{number}") + extension);
            try
            {
                return ((create ?? OnDisk)(path), path);
            }
            catch (IOException) when (tries < 10 && File.Exists(path))
            {
                // Another game took this name at the same moment.
            }
        }
    }

    /// <summary>
    /// Deletes the oldest files over the limit, never <paramref name="written"/>. One that is in use or protected stays, and
    /// the next one goes instead.
    /// </summary>
    /// <param name="delete">Deletes a file, false if it stays; null for the disk (tests pass their own).</param>
    public void DeleteOld(string folder, string written, Func<string, bool>? delete = null)
    {
        IReadOnlyList<string> files;
        try
        {
            files = In(folder);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return; // The new file is written; the next one tries again.
        }

        var tooMany = files.Count - kept;
        foreach (var path in files)
        {
            if (tooMany <= 0)
                return;
            if (path != written && (delete ?? TryDelete)(path))
                tooMany--;
        }
    }

    public static bool TryDelete(string path)
    {
        try
        {
            File.Delete(path);
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>An unbuffered file: each write goes to the operating system before it returns.</summary>
    private static FileStream OnDisk(string path) =>
        new(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read, bufferSize: 0);

    private List<(string Path, string Time, int Number)> Sorted(string folder) =>
        [.. Directory.EnumerateFiles(folder)
            .Select(path => (Path: path, Match: _name.Match(Path.GetFileName(path))))
            .Where(f => f.Match.Success)
            .Select(f => (f.Path, Time: f.Match.Groups[1].Value,
                Number: f.Match.Groups[2].Success ? int.Parse(f.Match.Groups[2].Value, CultureInfo.InvariantCulture) : 1))
            .OrderBy(f => f.Time, StringComparer.Ordinal)
            .ThenBy(f => f.Number)];
}
