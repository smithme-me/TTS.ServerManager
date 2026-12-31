namespace TTS.ServerManager.CLI;

/// <param name="Stopped">The names of the servers that ran.</param>
internal sealed record StopResult(IReadOnlyList<string> Stopped);
