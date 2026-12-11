using BombRedone.Core.Save;

namespace BombRedone.Desktop;

/// <summary>
/// Saved games as files <c>NAME.TWS</c> in one folder (the game folder, docs/analyse/speichern.md SP13). Names are
/// compared without case like DOS; a new file gets the name in upper case.
/// </summary>
public sealed class FolderSaveStorage : ISaveStorage
{
    private const string Extension = ".TWS";
    private readonly string _folder;

    public FolderSaveStorage(string folder)
    {
        ArgumentException.ThrowIfNullOrEmpty(folder);
        _folder = folder;
    }

    public IReadOnlyList<string> Names() =>
        [.. Directory.EnumerateFiles(_folder)
            .Where(f => Path.GetExtension(f).Equals(Extension, StringComparison.OrdinalIgnoreCase))
            .Select(Path.GetFileNameWithoutExtension)
            .OfType<string>()];

    public bool Exists(string name) => PathOf(name) is not null;

    public byte[] Read(string name) =>
        File.ReadAllBytes(PathOf(name) ?? throw new FileNotFoundException(name + Extension));

    public void Write(string name, byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        File.WriteAllBytes(PathOf(name) ?? Path.Combine(_folder, name.ToUpperInvariant() + Extension), data);
    }

    public void Delete(string name)
    {
        if (PathOf(name) is { } path)
            File.Delete(path);
    }

    /// <summary>The existing file of <paramref name="name"/>, found without case; null if there is none.</summary>
    private string? PathOf(string name)
    {
        ArgumentNullException.ThrowIfNull(name);
        if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            throw new ArgumentException("A save name is a file name without folder.", nameof(name));
        return Directory.EnumerateFiles(_folder).FirstOrDefault(f =>
            Path.GetFileName(f).Equals(name + Extension, StringComparison.OrdinalIgnoreCase));
    }
}
