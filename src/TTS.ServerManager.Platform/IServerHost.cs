namespace TTS.ServerManager.Platform;

/// <summary>One method of <see cref="IServerHosts"/>, which describes the members.</summary>
public interface IServerHost
{
    InstallMethod Method { get; }

    Task<InstallOption> CheckAsync(CancellationToken cancellationToken);

    Task<bool> InstallAsync(Action<string> onLine, CancellationToken cancellationToken);

    Task<IReadOnlyList<int>> GetPortsAsync(CancellationToken cancellationToken);

    Task<string?> StartAsync(ServerLaunch launch, CancellationToken cancellationToken);

    Task<string?> StopAsync(int port, CancellationToken cancellationToken);

    Task<string> GetLogAsync(int port, CancellationToken cancellationToken);
}
