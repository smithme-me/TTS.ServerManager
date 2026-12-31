using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;

namespace TTS.ServerManager.CLI;

/// <summary>A server in the JSON result. Other programs read these names.</summary>
/// <param name="Name">For the other commands.</param>
/// <param name="Address">Where the server answers.</param>
/// <param name="Model">The model of the server; for a server that the user runs, the one that answers. Null when it is not known.</param>
/// <param name="State">stopped, starting, running, or blocked when another model answers at the address.</param>
/// <param name="IsManaged">False for a server that the user runs, which the tool cannot start or stop.</param>
internal sealed record ServerEntry(string Name, string Address, string? Model, string State, bool IsManaged)
{
    public static ServerEntry From(ManagedServer server, ServerStatus status)
    {
        string state = status.State switch
        {
            ServerState.Running => "running",
            ServerState.Starting => "starting",
            ServerState.Blocked => "blocked",
            _ => "stopped",
        };

        bool isManaged = server.Install is not null;
        return new ServerEntry(server.Name, server.Address, isManaged ? server.Model : status.Model, state, isManaged);
    }
}
