namespace TTS.ServerManager.Platform;

/// <summary>A method that this OS does not have.</summary>
internal sealed class MissingHost(InstallMethod method) : IServerHost
{
    private const string Problem = "This computer cannot run a server of this kind.";

    public InstallMethod Method => method;

    public Task<InstallOption> CheckAsync(CancellationToken cancellationToken) =>
        Task.FromResult(new InstallOption(method, InstallState.Missing, Version: null));

    public Task<bool> InstallAsync(Action<string> onLine, CancellationToken cancellationToken)
    {
        onLine(Problem);
        return Task.FromResult(false);
    }

    public Task<IReadOnlyList<int>> GetPortsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<int>>([]);

    public Task<string?> StartAsync(ServerLaunch launch, CancellationToken cancellationToken) => Task.FromResult<string?>(Problem);

    public Task<string?> StopAsync(int port, CancellationToken cancellationToken) => Task.FromResult<string?>(Problem);

    public Task<string> GetLogAsync(int port, CancellationToken cancellationToken) => Task.FromResult("");
}
