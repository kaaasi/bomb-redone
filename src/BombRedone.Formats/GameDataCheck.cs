using System.Security.Cryptography;

namespace BombRedone.Formats;

/// <summary>What is wrong with the original files found at program start.</summary>
public enum GameDataProblemKind
{
    /// <summary>No folder <c>gamedata</c> with <c>BOMB.EXE</c> was found (<see cref="GameData.Locate"/> failed).</summary>
    FolderMissing,

    /// <summary>A required file is not in the folder.</summary>
    FileMissing,

    /// <summary>A required file is present but its SHA-256 is not that of Tank Wars 3.2.</summary>
    ChecksumMismatch,

    /// <summary>A required file is present but cannot be read (locked, no permission).</summary>
    Unreadable,
}

/// <summary>One problem of the start check.</summary>
/// <param name="Kind">What is wrong.</param>
/// <param name="FileName">DOS name of the file; the folder name <see cref="GameData.FolderName"/> for <see cref="GameDataProblemKind.FolderMissing"/>.</param>
public sealed record GameDataProblem(GameDataProblemKind Kind, string FileName);

/// <summary>Result of <see cref="GameDataCheck.Run"/>.</summary>
/// <param name="Data">The original files found; null if no folder was found.</param>
/// <param name="Problems">Empty if every required file is present and matches.</param>
public sealed record GameDataCheckResult(GameData? Data, IReadOnlyList<GameDataProblem> Problems)
{
    /// <summary>True if the remake can start with <see cref="Data"/>.</summary>
    public bool IsValid => Data is not null && Problems.Count == 0;
}

/// <summary>
/// Start check of the original files (decisions R7-D3 = A and R7-D5 = C of 16.12.2026): the player provides the files of
/// Tank Wars 3.2 himself; at start the remake checks the four files it and its tests read against the SHA-256 values of
/// release 3.2. The other files of the package, <c>BOMB.CFG</c> and saved games (<c>*.TWS</c>) are not checked.
/// </summary>
public static class GameDataCheck
{
    /// <summary>
    /// SHA-256 of the required files. [ORIGINAL] Values of original/SHA256SUMS in the reference repository
    /// kaaasi/bomb-referenz (package bomb32.zip of release 3.2); the same values as ORIGINAL_SHA256 in
    /// .github/scripts/originalschutz_pruefen.py.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> RequiredSha256 = new Dictionary<string, string>
    {
        ["BOMB.EXE"] = "659ace6b9a97c30191a8f65cf25f22322c087166909e9fa1d522e529adbafd9d",
        ["BOMB.OVR"] = "8186d7d4190350992a2a1b7036d9ba62cc4e300c3e9fd3ce901eddbcad5b466f",
        ["BOMB1.RAW"] = "58043d41950338eae50dde4012facf1011f8c97d1659b98b37355b85d6e64a60",
        ["BOMB2.RAW"] = "b827bfbc3a687c6f043c0201de8d345ad455943d10d2b0fcf5eb73fd33033b08",
    };

    /// <summary>Names of the required files in a fixed order (the order of the messages).</summary>
    public static readonly IReadOnlyList<string> RequiredFiles = ["BOMB.EXE", "BOMB.OVR", "BOMB1.RAW", "BOMB2.RAW"];

    /// <summary>Checks the required files of <paramref name="data"/> against <see cref="RequiredSha256"/>.</summary>
    public static IReadOnlyList<GameDataProblem> Verify(GameData data) => Verify(data, RequiredSha256);

    /// <summary>
    /// Checks that every file of <paramref name="expectedSha256"/> (DOS name → lower-case hex SHA-256) is present in
    /// <paramref name="data"/> and has that checksum. Problems come in the order of the dictionary.
    /// </summary>
    public static IReadOnlyList<GameDataProblem> Verify(GameData data, IReadOnlyDictionary<string, string> expectedSha256)
    {
        ArgumentNullException.ThrowIfNull(data);
        ArgumentNullException.ThrowIfNull(expectedSha256);
        var problems = new List<GameDataProblem>();
        foreach (var (name, expected) in expectedSha256)
        {
            var path = data.Find(name);
            if (path is null)
            {
                problems.Add(new GameDataProblem(GameDataProblemKind.FileMissing, name));
                continue;
            }

            string actual;
            try
            {
                using var stream = File.OpenRead(path);
                actual = Convert.ToHexStringLower(SHA256.HashData(stream));
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException)
            {
                problems.Add(new GameDataProblem(GameDataProblemKind.Unreadable, name));
                continue;
            }

            if (!string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase))
                problems.Add(new GameDataProblem(GameDataProblemKind.ChecksumMismatch, name));
        }

        return problems;
    }

    /// <summary>
    /// Finds the original files with <paramref name="locate"/> (normally <see cref="GameData.Locate"/>) and checks them.
    /// Never throws for a missing folder: that becomes <see cref="GameDataProblemKind.FolderMissing"/>.
    /// </summary>
    public static GameDataCheckResult Run(Func<GameData> locate) => Run(locate, RequiredSha256);

    /// <inheritdoc cref="Run(Func{GameData})"/>
    public static GameDataCheckResult Run(Func<GameData> locate, IReadOnlyDictionary<string, string> expectedSha256)
    {
        ArgumentNullException.ThrowIfNull(locate);
        GameData data;
        try
        {
            data = locate();
        }
        catch (DirectoryNotFoundException)
        {
            return new GameDataCheckResult(null, [new GameDataProblem(GameDataProblemKind.FolderMissing, GameData.FolderName)]);
        }

        return new GameDataCheckResult(data, Verify(data, expectedSha256));
    }
}
