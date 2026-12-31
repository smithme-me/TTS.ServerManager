using System.Text.RegularExpressions;

namespace TTS.ServerManager.Platform;

/// <summary>Finds the reason in the log of a server that ended.</summary>
public static partial class ServerLog
{
    private const int MostLines = 3;

    /// <summary>The last line of a program that failed. Docker ends with a line about its help, which is not the reason.</summary>
    public static string? Last(IEnumerable<string> lines) =>
        lines.Select(l => l.Trim()).LastOrDefault(l => l.Length > 0 && !l.StartsWith("Run 'docker", StringComparison.Ordinal));

    /// <summary>The first errors, because the later ones only say that a part ended. Without one, something stopped the server.</summary>
    public static string Reason(string log)
    {
        string[] lines = [.. Color().Replace(log, "").Split('\n').Select(l => Source().Replace(l, "").Trim()).Where(l => l.Length > 0)];
        string[] errors = [.. lines.Where(l => Error().IsMatch(l)).Distinct(StringComparer.Ordinal).Take(MostLines)];
        return errors.Length > 0
            ? string.Join('\n', errors)
            : string.Join('\n', ["It ended without an error. Perhaps another program stopped it. The end of its log:", .. lines.TakeLast(MostLines)]);
    }

    [GeneratedRegex(@"\x1b\[[0-9;]*m")]
    private static partial Regex Color();

    /// <summary>What vLLM writes before the text: the process, the level, the time and the source file.</summary>
    [GeneratedRegex(@"^(\([^)]*pid=\d+\)\s*)?((INFO|WARNING|ERROR)\s+[\d-]+ [\d:]+\s+\[[^\]]*\]\s*)?")]
    private static partial Regex Source();

    [GeneratedRegex(@"^[\w.]*(Error|Exception): .")]
    private static partial Regex Error();
}
