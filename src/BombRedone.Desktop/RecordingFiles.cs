namespace BombRedone.Desktop;

/// <summary>
/// The files of the recordings (decision R8-D1 = A of the user, 23.12.2026): every program run writes one, the last
/// <see cref="Kept"/> stay.
/// </summary>
internal static class RecordingFiles
{
    /// <summary>Recordings kept, the one being written included.</summary>
    public const int Kept = 10;

    private static readonly NumberedFiles Files = new("", RecordingFormat.Extension, Kept);

    /// <summary><c>%LOCALAPPDATA%\BombRedone</c>, the folder of the remake's own files; null if the system names none.</summary>
    public static string? DefaultFolder()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        return string.IsNullOrEmpty(local) ? null : Path.Combine(local, "BombRedone");
    }

    /// <summary>
    /// Creates the file of a run that starts at <paramref name="now"/> and has <paramref name="start"/> write the start of the
    /// recording, then deletes the oldest ones. If the start cannot be written (disk full), the folder stays as it was: no
    /// fragment, and no older recording lost (#458).
    /// </summary>
    /// <param name="create">See <see cref="NumberedFiles.Create"/>.</param>
    /// <returns>Path of the file.</returns>
    public static string Create(string folder, DateTime now, Action<Stream> start, Func<string, Stream>? create = null)
    {
        var (file, path) = Files.Create(folder, now, create);
        try
        {
            start(file);
        }
        catch (Exception)
        {
            file.Dispose();
            NumberedFiles.TryDelete(path);
            throw;
        }

        Files.DeleteOld(folder, path);
        return path;
    }
}
