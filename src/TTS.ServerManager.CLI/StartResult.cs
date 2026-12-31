namespace TTS.ServerManager.CLI;

/// <param name="Name">The server.</param>
/// <param name="Address">Where it answers.</param>
/// <param name="Model">For the requests.</param>
/// <param name="Started">False when it already ran, so that the caller knows if it must stop it later.</param>
/// <param name="Stopped">The names of the servers that made room for it.</param>
internal sealed record StartResult(string Name, string Address, string? Model, bool Started, IReadOnlyList<string> Stopped);
