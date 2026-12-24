namespace BombRedone.Desktop;

/// <summary>
/// Parameters of the remake. Everything unknown is ignored, also the parameters of the original, which the remake does not
/// have (decision R6-D6).
/// </summary>
/// <param name="Replay">File to replay; empty if <c>--replay</c> came without one; null: play.</param>
/// <param name="Report">An error report also at the end of a run without a crash, and in a replay at all (<see cref="ErrorReport"/>).</param>
public sealed record ProgramOptions(string? Replay = null, bool Report = false)
{
    public const string ReplayParameter = "--replay";

    public const string ReportParameter = "--report";

    /// <summary>
    /// The first <c>--replay</c> counts. A parameter after it is no file name: the file was forgotten (one of that name can be
    /// given with its folder).
    /// </summary>
    public static ProgramOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        var options = new ProgramOptions();
        for (var i = 0; i < args.Count; i++)
        {
            if (Is(args[i], ReportParameter))
            {
                options = options with { Report = true };
            }
            else if (Is(args[i], ReplayParameter))
            {
                var file = i + 1 < args.Count && !Is(args[i + 1], ReportParameter) && !Is(args[i + 1], ReplayParameter)
                    ? args[++i]
                    : "";
                options = options with { Replay = options.Replay ?? file };
            }
        }

        return options;
    }

    private static bool Is(string arg, string parameter) => arg.Equals(parameter, StringComparison.OrdinalIgnoreCase);
}
