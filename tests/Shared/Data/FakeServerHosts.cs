using System.Globalization;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.Tests;

/// <summary>Docker is stopped, and WSL has vLLM-Omni already. A server answers as soon as it starts, unless a test changes that.</summary>
internal sealed class FakeServerHosts(FakeSpeechApi speech) : IServerHosts
{
    public const string Version = "0.34.0";

    public List<InstallOption> Options { get; } =
        [new(InstallMethod.Docker, InstallState.Stopped, Version: null), new(InstallMethod.Wsl, InstallState.Ready, Version)];

    public int Checks { get; private set; }

    public Func<Action<string>, CancellationToken, Task<bool>> OnInstallAsync { get; set; } = (_, _) => Task.FromResult(true);

    /// <summary>The ports of the servers that run, for all methods.</summary>
    public HashSet<int> Ports { get; } = [];

    public List<ServerLaunch> Launches { get; } = [];

    /// <summary>What happens after a start. By default, the server answers with its model.</summary>
    public Action<ServerLaunch>? OnStart { get; set; }

    /// <summary>Why a start or a stop fails.</summary>
    public string? Problem { get; set; }

    public string Log { get; set; } = "";

    public Task<IReadOnlyList<InstallOption>> CheckAsync(CancellationToken cancellationToken)
    {
        Checks++;
        return Task.FromResult<IReadOnlyList<InstallOption>>([.. Options]);
    }

    public async Task<bool> InstallAsync(InstallMethod method, Action<string> onLine, CancellationToken cancellationToken)
    {
        bool isDone = await OnInstallAsync(onLine, cancellationToken);
        if (isDone)
        {
            Options[Options.FindIndex(o => o.Method == method)] = new InstallOption(method, InstallState.Ready, Version);
        }

        return isDone;
    }

    public Task<IReadOnlyList<int>> GetPortsAsync(InstallMethod method, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<int>>([.. Ports]);

    public Task<string?> StartAsync(InstallMethod method, ServerLaunch launch, CancellationToken cancellationToken)
    {
        if (Problem is null)
        {
            Launches.Add(launch);
            Ports.Add(launch.Port);
            Action<ServerLaunch> onStart = OnStart ?? Answer;
            onStart(launch);
        }

        return Task.FromResult(Problem);
    }

    public Task<string?> StopAsync(InstallMethod method, int port, CancellationToken cancellationToken)
    {
        if (Problem is null)
        {
            Ports.Remove(port);
            speech.Models.Remove(AddressOf(port));
        }

        return Task.FromResult(Problem);
    }

    public Task<string> GetLogAsync(InstallMethod method, int port, CancellationToken cancellationToken) => Task.FromResult(Log);

    private void Answer(ServerLaunch launch) => speech.Models[AddressOf(launch.Port)] = launch.Model;

    private static string AddressOf(int port) => "http://127.0.0.1:" + port.ToString(CultureInfo.InvariantCulture);
}
