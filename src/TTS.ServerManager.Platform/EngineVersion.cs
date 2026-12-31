namespace TTS.ServerManager.Platform;

public static class EngineVersion
{
    /// <summary>The version of vLLM-Omni that a new install gets. vLLM must have the same version.</summary>
    public const string New = "0.34.0";

    /// <summary>From the answer of a script that finds the install; null when there is none.</summary>
    public static string? Of(ProgramResult? answer) =>
        answer is { ExitCode: 0 } && answer.Output.Trim() is { Length: > 0 } version ? version : null;
}
