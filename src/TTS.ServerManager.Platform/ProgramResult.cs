namespace TTS.ServerManager.Platform;

/// <summary>How a program ended, with what it wrote to its standard output.</summary>
public sealed record ProgramResult(int ExitCode, string Output)
{
    /// <summary>What it wrote to its standard error.</summary>
    public string Error { get; init; } = "";
}
