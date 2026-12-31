using System.Globalization;

namespace TTS.ServerManager.Platform;

/// <summary>The servers in the home folder of a Linux user. The program must be a bash that reads its script from its input.</summary>
internal sealed class HomeHost(InstallMethod method, string program, params string[] arguments) : IServerHost
{
    public InstallMethod Method => method;

    public async Task<InstallOption> CheckAsync(CancellationToken cancellationToken) =>
        new(method, InstallState.Ready, EngineVersion.Of(await AskAsync(HomeInstallScript.Find, cancellationToken)));

    public Task<bool> InstallAsync(Action<string> onLine, CancellationToken cancellationToken) =>
        Programs.FollowAsync(program, arguments, HomeInstallScript.Install, onLine, cancellationToken);

    public async Task<IReadOnlyList<int>> GetPortsAsync(CancellationToken cancellationToken) =>
        PortList.Of(await AskAsync(HomeServerScript.Ports, cancellationToken));

    public Task<string?> StartAsync(ServerLaunch launch, CancellationToken cancellationToken) =>
        Programs.DoAsync(
            program,
            [.. arguments, launch.PortText, launch.Model, launch.TalkerShare, launch.DecoderShare],
            HomeServerScript.Start,
            cancellationToken);

    public Task<string?> StopAsync(int port, CancellationToken cancellationToken) =>
        Programs.DoAsync(program, [.. arguments, TextOf(port)], HomeServerScript.Stop, cancellationToken);

    public async Task<string> GetLogAsync(int port, CancellationToken cancellationToken) =>
        (await AskAsync(HomeServerScript.Log, cancellationToken, TextOf(port)))?.Output ?? "";

    private Task<ProgramResult?> AskAsync(string script, CancellationToken cancellationToken, params string[] scriptArguments) =>
        Programs.RunAsync(program, [.. arguments, .. scriptArguments], script, cancellationToken);

    private static string TextOf(int port) => port.ToString(CultureInfo.InvariantCulture);
}
