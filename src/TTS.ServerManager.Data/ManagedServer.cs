using TTS.ServerManager.Platform;

namespace TTS.ServerManager.Data;

/// <summary>A speech server in the list of the user.</summary>
/// <param name="Name">Unique in the list.</param>
/// <param name="Address">Where the apps find it, such as <c>http://127.0.0.1:8880</c>. Unique in the list.</param>
/// <param name="Install">How this app runs the server; null for a server that the user installed.</param>
public sealed record ManagedServer(string Name, string Address, InstallMethod? Install)
{
    /// <summary>The one model of the server, as on Hugging Face. Null for a server that the user installed, or without a choice yet.</summary>
    public string? Model { get; init; }

    /// <summary>The part of the graphics memory that the server reserves; null for the default.</summary>
    public int? MemoryPercent { get; init; }
}
