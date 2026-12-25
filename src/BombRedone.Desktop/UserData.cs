namespace BombRedone.Desktop;

/// <summary>
/// The folder of the remake's own files (decision R8-D4 of the user, 25.12.2026): window settings (<see cref="WindowMemory"/>),
/// recordings (<see cref="RecordingFiles"/>) and error reports (<see cref="ReportFiles"/>). Whoever writes there creates it
/// first. If that fails, the game goes on without the file; there is no other place.
/// </summary>
internal static class UserData
{
    public const string FolderName = "userdata";

    /// <summary>
    /// Next to the program, whatever the working directory is. <see cref="AppContext.BaseDirectory"/> is the folder of the
    /// program file also if it is published as a single file, unless that extracts all its content
    /// (IncludeAllContentForSelfExtract, not used here); <c>gamedata</c> is found the same way.
    /// </summary>
    public static string Folder { get; } = Path.Combine(AppContext.BaseDirectory, FolderName);
}
