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

    /// <summary>
    /// Starts the run of the program with all its files in <see cref="Folder"/>, and tells <paramref name="report"/> the name
    /// of the recording. Apart from the window, so that it can be tested without one.
    /// </summary>
    /// <param name="inputs">Everything but the folders.</param>
    public static (ProgramRun Run, WindowMemory Memory) StartRun(ProgramInputs inputs, ErrorReport report)
    {
        var run = new ProgramRun(inputs with { RecordingFolder = Folder, SettingsFolder = Folder });
        report.Recording(run.RecordingName);
        return (run, new WindowMemory(Folder, run.IsReplay, inputs.Errors));
    }
}
