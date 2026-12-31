namespace TTS.ServerManager.Platform;

/// <summary>The methods of one OS. Without a host, the OS cannot run a server.</summary>
public sealed class ServerHosts(params IServerHost[] hosts) : IServerHosts
{
    public IReadOnlyList<InstallMethod> Methods { get; } = [.. hosts.Select(h => h.Method)];

    public async Task<IReadOnlyList<InstallOption>> CheckAsync(CancellationToken cancellationToken) =>
        await Task.WhenAll(hosts.Select(h => h.CheckAsync(cancellationToken)));

    public Task<bool> InstallAsync(InstallMethod method, Action<string> onLine, CancellationToken cancellationToken) =>
        HostOf(method).InstallAsync(onLine, cancellationToken);

    public Task<IReadOnlyList<int>> GetPortsAsync(InstallMethod method, CancellationToken cancellationToken) =>
        HostOf(method).GetPortsAsync(cancellationToken);

    public Task<string?> StartAsync(InstallMethod method, ServerLaunch launch, CancellationToken cancellationToken) =>
        HostOf(method).StartAsync(launch, cancellationToken);

    public Task<string?> StopAsync(InstallMethod method, int port, CancellationToken cancellationToken) =>
        HostOf(method).StopAsync(port, cancellationToken);

    public Task<string> GetLogAsync(InstallMethod method, int port, CancellationToken cancellationToken) =>
        HostOf(method).GetLogAsync(port, cancellationToken);

    /// <summary>A list from another OS can have a method that this one does not have.</summary>
    private IServerHost HostOf(InstallMethod method) => hosts.FirstOrDefault(h => h.Method == method) ?? new MissingHost(method);
}
