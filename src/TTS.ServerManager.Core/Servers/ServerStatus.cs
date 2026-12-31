namespace TTS.ServerManager.Core.Servers;

/// <param name="State">What the server does now.</param>
/// <param name="Model">The model that answers at the address; null when none does.</param>
public sealed record ServerStatus(ServerState State, string? Model);
