namespace TTS.ServerManager.Platform;

/// <param name="Method">How a server runs.</param>
/// <param name="State">If the method can be used now.</param>
/// <param name="Version">The version of the shared install of vLLM-Omni; null when there is none, or when the state hides it.</param>
public sealed record InstallOption(InstallMethod Method, InstallState State, string? Version);
