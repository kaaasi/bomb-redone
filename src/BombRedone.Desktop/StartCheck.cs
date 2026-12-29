using System.Reflection;
using BombRedone.Formats;
using BombRedone.UI.Screens;

namespace BombRedone.Desktop;

/// <summary>
/// The first screen of a program run (decisions R7-D3 = A and R7-D5 = C): with matching original files the game
/// (<see cref="GameFlow"/>), otherwise <see cref="MissingOriginalsScreen"/>, which ends the program with any key. Without the
/// window, so tests can run it.
/// </summary>
public static class StartCheck
{
    /// <summary>The version of the remake (Directory.Build.props), three parts, e.g. "0.9.0".</summary>
    public static string Version { get; } = Format(typeof(StartCheck).Assembly.GetName().Version);

    /// <summary>Title of the window: product and version.</summary>
    public static string WindowTitle => "Bomb Redone " + Version;

    internal static string Format(Version? version) =>
        version is null ? "0.0.0" : $"{version.Major}.{Math.Max(0, version.Minor)}.{Math.Max(0, version.Build)}";

    /// <summary>Checks the original files and builds the first screen.</summary>
    /// <param name="locate">Finds the original files (<see cref="GameData.Locate"/>).</param>
    /// <param name="createFlow">Builds the game for the checked files; only called if the check passes.</param>
    /// <param name="errors">The message goes here too (console).</param>
    /// <param name="expectedSha256">Checksums to check against; null for <see cref="GameDataCheck.RequiredSha256"/> (tests pass their own).</param>
    /// <param name="loadFont">Loads the font of the message; null for <see cref="BitmapFontSource.Load()"/> (tests pass their own).</param>
    /// <param name="expectedFolder">Folder named if none was found; null for <see cref="GameData.ExpectedFolder"/> (tests pass their own).</param>
    /// <returns>The game (null if the check failed) and the first screen.</returns>
    public static (GameFlow? Flow, IScreen First) Create(Func<GameData> locate, Func<GameData, GameFlow> createFlow,
        TextWriter errors, IReadOnlyDictionary<string, string>? expectedSha256 = null,
        Func<BitmapFont>? loadFont = null, string? expectedFolder = null)
    {
        ArgumentNullException.ThrowIfNull(locate);
        ArgumentNullException.ThrowIfNull(createFlow);
        ArgumentNullException.ThrowIfNull(errors);
        var result = GameDataCheck.Run(locate, expectedSha256 ?? GameDataCheck.RequiredSha256);
        if (result.IsValid)
        {
            var flow = createFlow(result.Data!);
            return (flow, flow.KeyHelp);
        }

        var screen = new MissingOriginalsScreen(LoadMessageFont(loadFont), Version, result,
            expectedFolder ?? GameData.ExpectedFolder, waitForRelease: true);
        errors.WriteLine(screen.PlainText);
        return (null, screen);
    }

    // A reference font file with a wrong checksum (or an unreadable one) must not stop the message: use the substitute.
    private static BitmapFont LoadMessageFont(Func<BitmapFont>? loadFont)
    {
        try
        {
            return loadFont is null ? BitmapFontSource.Load().Font : loadFont();
        }
        catch (Exception e) when (e is FormatException or IOException or UnauthorizedAccessException)
        {
            return BitmapFontSubstitute.Create();
        }
    }
}
