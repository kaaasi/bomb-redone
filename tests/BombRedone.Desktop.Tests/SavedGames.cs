using BombRedone.Tests.Support;

namespace BombRedone.Desktop.Tests;

/// <summary>
/// Saved games of the reference repository (original/spielstaende), found like the UI tests find them
/// (LoadResumePictureTests.StandPath): BOMB_SPIELSTAENDE, spielstaende next to gamedata, ~/referenz/original/spielstaende.
/// </summary>
internal static class SavedGames
{
    public static string Path(string name)
    {
        var gamedata = new DirectoryInfo(TestGameData.Load().RootDirectory);
        var resolved = gamedata.ResolveLinkTarget(returnFinalTarget: true) as DirectoryInfo ?? gamedata;
        var candidates = new[]
        {
            Environment.GetEnvironmentVariable("BOMB_SPIELSTAENDE"),
            resolved.Parent is { } parent ? System.IO.Path.Combine(parent.FullName, "spielstaende") : null,
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "referenz", "original",
                "spielstaende"),
        };
        foreach (var dir in candidates.Where(d => !string.IsNullOrEmpty(d)))
        {
            var path = System.IO.Path.Combine(dir!, name);
            if (File.Exists(path))
                return path;
        }

        throw new FileNotFoundException($"{name} not found (BOMB_SPIELSTAENDE, spielstaende next to gamedata, " +
            "~/referenz/original/spielstaende). Load it with tools/claude/fetch-reference.sh (without arguments).");
    }
}
