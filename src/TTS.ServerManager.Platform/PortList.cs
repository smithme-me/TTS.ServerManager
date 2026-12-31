using System.Globalization;

namespace TTS.ServerManager.Platform;

public static class PortList
{
    /// <summary>One port on each line of the answer. Other lines are not ports; a failure has none.</summary>
    public static IReadOnlyList<int> Of(ProgramResult? answer)
    {
        string[] lines = answer is { ExitCode: 0 } ? answer.Output.Split('\n', StringSplitOptions.TrimEntries) : [];
        return [.. lines.Select(Parse).Where(p => p > 0).Distinct()];
    }

    private static int Parse(string line) => int.TryParse(line, NumberStyles.None, CultureInfo.InvariantCulture, out int port) ? port : 0;
}
