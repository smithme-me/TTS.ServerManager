namespace TTS.ServerManager.Core.Servers;

public enum ServerState
{
    Stopped,

    /// <summary>The process runs, and loads its model.</summary>
    Starting,
    Running,

    /// <summary>Another model answers at the address.</summary>
    Blocked,

    /// <summary>Only the app that stops the server knows this.</summary>
    Stopping,
}
