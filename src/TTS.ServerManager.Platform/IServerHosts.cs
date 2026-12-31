namespace TTS.ServerManager.Platform;

/// <summary>The places on this computer that can run a server: it finds them, installs vLLM-Omni there, and runs the servers.</summary>
public interface IServerHosts
{
    /// <summary>The methods of this OS, the preferred one first. Empty where the OS cannot run a server. It can start WSL.</summary>
    Task<IReadOnlyList<InstallOption>> CheckAsync(CancellationToken cancellationToken);

    /// <summary>Makes the one install that all servers of the method share, or finds that it is already there.</summary>
    /// <returns>False for a failure; the last lines then say why.</returns>
    /// <exception cref="OperationCanceledException">A later install continues with the downloads that are already there.</exception>
    Task<bool> InstallAsync(InstallMethod method, Action<string> onLine, CancellationToken cancellationToken);

    /// <summary>The ports of all vLLM servers there, also of one that still loads its model, or that another program started.</summary>
    Task<IReadOnlyList<int>> GetPortsAsync(InstallMethod method, CancellationToken cancellationToken);

    /// <summary>Starts a server that continues after this app ends. It does not wait for the model.</summary>
    /// <returns>Null, or why it did not start.</returns>
    Task<string?> StartAsync(InstallMethod method, ServerLaunch launch, CancellationToken cancellationToken);

    /// <summary>Ends when the server is gone and the graphics card is free. Without a server on the port, it does nothing.</summary>
    /// <returns>Null, or why it did not stop.</returns>
    Task<string?> StopAsync(InstallMethod method, int port, CancellationToken cancellationToken);

    /// <summary>The last lines that the server wrote; empty without a log.</summary>
    Task<string> GetLogAsync(InstallMethod method, int port, CancellationToken cancellationToken);
}
