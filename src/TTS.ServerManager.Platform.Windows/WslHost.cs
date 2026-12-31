namespace TTS.ServerManager.Platform.Windows;

/// <summary>The home folder in the default distribution of WSL. It looks for the distribution each time: the user can add one.</summary>
internal sealed class WslHost : IServerHost
{
    private const string Wsl = "wsl";
    private const string Problem = "WSL has no Linux distribution.";

    public InstallMethod Method => InstallMethod.Wsl;

    public async Task<InstallOption> CheckAsync(CancellationToken cancellationToken)
    {
        HomeHost? home = await FindHomeAsync(cancellationToken);
        return home is null ? new InstallOption(Method, InstallState.Missing, Version: null) : await home.CheckAsync(cancellationToken);
    }

    public async Task<bool> InstallAsync(Action<string> onLine, CancellationToken cancellationToken)
    {
        if (await FindHomeAsync(cancellationToken) is { } home)
        {
            return await home.InstallAsync(onLine, cancellationToken);
        }

        onLine(Problem);
        return false;
    }

    public async Task<IReadOnlyList<int>> GetPortsAsync(CancellationToken cancellationToken)
    {
        HomeHost? home = await FindHomeAsync(cancellationToken);
        return home is null ? [] : await home.GetPortsAsync(cancellationToken);
    }

    public async Task<string?> StartAsync(ServerLaunch launch, CancellationToken cancellationToken)
    {
        HomeHost? home = await FindHomeAsync(cancellationToken);
        return home is null ? Problem : await home.StartAsync(launch, cancellationToken);
    }

    public async Task<string?> StopAsync(int port, CancellationToken cancellationToken)
    {
        HomeHost? home = await FindHomeAsync(cancellationToken);
        return home is null ? Problem : await home.StopAsync(port, cancellationToken);
    }

    public async Task<string> GetLogAsync(int port, CancellationToken cancellationToken)
    {
        HomeHost? home = await FindHomeAsync(cancellationToken);
        return home is null ? "" : await home.GetLogAsync(port, cancellationToken);
    }

    private static async Task<HomeHost?> FindHomeAsync(CancellationToken cancellationToken)
    {
        string? distribution = DistributionOf(await Programs.RunAsync(Wsl, ["--list", "--quiet"], input: "", cancellationToken));
        return distribution is null ? null : new HomeHost(InstallMethod.Wsl, Wsl, "--distribution", distribution, "--exec", "bash", "-s");
    }

    /// <summary>The list has the default distribution first. Windows has <c>wsl.exe</c> also when WSL is not installed.</summary>
    internal static string? DistributionOf(ProgramResult? list) =>
        list is { ExitCode: 0 } ? list.Output.Split('\n').Select(line => line.Trim()).FirstOrDefault(IsForUsers) : null;

    // Docker Desktop keeps its engine in distributions that have no shell for a user.
    private static bool IsForUsers(string name) => name.Length > 0 && !name.StartsWith("docker-desktop", StringComparison.OrdinalIgnoreCase);
}
