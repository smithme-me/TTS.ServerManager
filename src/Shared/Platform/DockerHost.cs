namespace TTS.ServerManager.Platform;

/// <summary>The shared install is the image: each server is a container of it.</summary>
internal sealed class DockerHost : IServerHost
{
    private const string Docker = "docker";

    public InstallMethod Method => InstallMethod.Docker;

    public async Task<InstallOption> CheckAsync(CancellationToken cancellationToken)
    {
        InstallState state = DockerEngine.StateOf(await AskAsync(DockerEngine.Question, cancellationToken));
        ProgramResult? image = state == InstallState.Ready ? await AskAsync(DockerEngine.ImageQuestion, cancellationToken) : null;
        return new InstallOption(Method, state, image is { ExitCode: 0 } ? EngineVersion.New : null);
    }

    public Task<bool> InstallAsync(Action<string> onLine, CancellationToken cancellationToken) =>
        Programs.FollowAsync(Docker, DockerEngine.Pull, input: "", onLine, cancellationToken);

    public async Task<IReadOnlyList<int>> GetPortsAsync(CancellationToken cancellationToken) =>
        DockerEngine.PortsOf(await AskAsync(DockerEngine.Names, cancellationToken));

    public async Task<string?> StartAsync(ServerLaunch launch, CancellationToken cancellationToken)
    {
        // The container of the last run is still there when that run failed: it has the log.
        await AskAsync(DockerEngine.Remove(launch.Port), cancellationToken);
        IReadOnlyList<int> ports = await GetPortsAsync(cancellationToken);
        return ports.Contains(launch.Port) ? null : await DoAsync(DockerEngine.Run(launch), cancellationToken);
    }

    public async Task<string?> StopAsync(int port, CancellationToken cancellationToken)
    {
        IReadOnlyList<int> ports = await GetPortsAsync(cancellationToken);
        string? problem = ports.Contains(port) ? await DoAsync(DockerEngine.Stop(port), cancellationToken) : null;
        await AskAsync(DockerEngine.Remove(port), cancellationToken);
        return problem;
    }

    public async Task<string> GetLogAsync(int port, CancellationToken cancellationToken)
    {
        ProgramResult? log = await AskAsync(DockerEngine.Log(port), cancellationToken);
        return log?.Output + log?.Error;
    }

    private static Task<ProgramResult?> AskAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        Programs.RunAsync(Docker, arguments, input: "", cancellationToken);

    private static Task<string?> DoAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken) =>
        Programs.DoAsync(Docker, arguments, input: "", cancellationToken);
}
