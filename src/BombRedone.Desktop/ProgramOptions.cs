namespace BombRedone.Desktop;

/// <summary>
/// Parameters of the remake. Everything unknown is ignored, also the parameters of the original, which the remake does not
/// have (decision R6-D6).
/// </summary>
/// <param name="Replay">File to replay; empty if <c>--replay</c> came without one; null: play.</param>
public sealed record ProgramOptions(string? Replay = null)
{
    public const string ReplayParameter = "--replay";

    public static ProgramOptions Parse(IReadOnlyList<string> args)
    {
        ArgumentNullException.ThrowIfNull(args);
        for (var i = 0; i < args.Count; i++)
        {
            if (args[i].Equals(ReplayParameter, StringComparison.OrdinalIgnoreCase))
                return new ProgramOptions(i + 1 < args.Count ? args[i + 1] : "");
        }

        return new ProgramOptions();
    }
}
