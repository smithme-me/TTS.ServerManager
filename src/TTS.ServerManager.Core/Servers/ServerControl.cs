using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.Core.Servers;

/// <summary>
/// Starts and stops the servers of the list, and knows what they do. The window and the command both use it.
/// <c>onChange</c> runs after a server begins to start, and after a stop.
/// </summary>
public sealed class ServerControl(ISpeechApi speech, IServerHosts hosts, TimeProvider time, Func<Task> onChange)
{
    /// <summary>The first start downloads a model of up to 5 GB.</summary>
    private static readonly TimeSpan s_longestStart = TimeSpan.FromMinutes(30);

    private static readonly TimeSpan s_step = TimeSpan.FromSeconds(2);

    /// <summary>In the order of the servers.</summary>
    public async Task<IReadOnlyList<ServerStatus>> GetStatusesAsync(IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        string?[] models = await Task.WhenAll(servers.Select(s => speech.GetModelAsync(s.Address, cancellationToken)));

        // Only for a server that does not answer: the question can start WSL.
        InstallMethod[] methods = [.. servers.Where((_, i) => models[i] is null).Select(s => s.Install).OfType<InstallMethod>().Distinct()];
        IReadOnlyList<int>[] ports = await Task.WhenAll(methods.Select(m => hosts.GetPortsAsync(m, cancellationToken)));
        var running = methods.Zip(ports).ToDictionary(p => p.First, p => p.Second);
        return [.. servers.Select((s, i) => new ServerStatus(StateOf(s, models[i], running), models[i]))];
    }

    /// <summary>The other servers that this app runs now.</summary>
    public async Task<IReadOnlyList<ManagedServer>> GetRunningOthersAsync(
        ManagedServer server, IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        ManagedServer[] others = [.. servers.Where(s => s.Install is not null && s.Address != server.Address)];
        IReadOnlyList<ServerStatus> statuses = await GetStatusesAsync(others, cancellationToken);
        return [.. others.Where((_, i) => statuses[i].State != ServerState.Stopped)];
    }

    /// <summary>True when the graphics card cannot hold the server together with the others.</summary>
    public static bool IsTooMuch(ManagedServer server, IReadOnlyList<ManagedServer> running) =>
        running.Count > 0 && running.Append(server).Sum(ServerRules.MemoryOf) > ServerRules.HighestMemory;

    /// <summary>Ends when the server answers. A cancel stops the wait, and not the server.</summary>
    /// <returns>False when the server already ran.</returns>
    /// <exception cref="DataException">The server cannot start, or it ended before it answered.</exception>
    public async Task<bool> StartAsync(ManagedServer server, IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        if (server.Install is null)
        {
            // A caller can then use the same command for each server of the list.
            return await speech.GetModelAsync(server.Address, cancellationToken) is null
                ? throw Problem($"{server.Name} does not answer at {server.Address}. This app cannot start it.")
                : false;
        }

        InstallMethod method = MethodOf(server);
        string model = server.Model ?? throw Problem($"{server.Name} has no model. Choose one in the settings of the server.");
        string? loaded = await speech.GetModelAsync(server.Address, cancellationToken);
        if (loaded is not null)
        {
            return loaded == model ? false : throw Problem($"Another model already answers at {server.Address}: {loaded}.");
        }

        int port = ServerRules.PortOf(server);
        if (!(await hosts.GetPortsAsync(method, cancellationToken)).Contains(port))
        {
            await LaunchAsync(server, servers, new ServerLaunch(port, model, ServerRules.MemoryOf(server)), cancellationToken);
        }

        await WaitAsync(server, model, cancellationToken);
        return true;
    }

    /// <summary>Ends when the graphics card is free. It also stops a server on the port that another program started there.</summary>
    /// <returns>False when no server ran.</returns>
    /// <exception cref="DataException">The server did not stop, or the user must stop it.</exception>
    public async Task<bool> StopAsync(ManagedServer server, CancellationToken cancellationToken)
    {
        InstallMethod method = MethodOf(server);
        int port = ServerRules.PortOf(server);
        if (!(await hosts.GetPortsAsync(method, cancellationToken)).Contains(port))
        {
            return false;
        }

        if (await hosts.StopAsync(method, port, cancellationToken) is { } problem)
        {
            throw Problem($"{server.Name} did not stop: {problem}");
        }

        await onChange();
        return true;
    }

    private async Task LaunchAsync(
        ManagedServer server, IReadOnlyList<ManagedServer> servers, ServerLaunch launch, CancellationToken cancellationToken)
    {
        IReadOnlyList<ManagedServer> running = await GetRunningOthersAsync(server, servers, cancellationToken);
        if (IsTooMuch(server, running))
        {
            string names = string.Join(", ", running.Select(s => s.Name));
            throw Problem($"The graphics card has no room for {server.Name} next to {names}. Stop the other server first.");
        }

        if (await hosts.StartAsync(MethodOf(server), launch, cancellationToken) is { } problem)
        {
            throw Problem($"{server.Name} did not start: {problem}");
        }

        await onChange();
    }

    private async Task WaitAsync(ManagedServer server, string model, CancellationToken cancellationToken)
    {
        InstallMethod method = MethodOf(server);
        int port = ServerRules.PortOf(server);
        long start = time.GetTimestamp();
        while (await speech.GetModelAsync(server.Address, cancellationToken) != model)
        {
            if (!(await hosts.GetPortsAsync(method, cancellationToken)).Contains(port))
            {
                string log = await hosts.GetLogAsync(method, port, cancellationToken);
                throw Problem($"{server.Name} did not start: {ServerLog.Reason(log)}");
            }

            if (time.GetElapsedTime(start) > s_longestStart)
            {
                throw Problem($"{server.Name} did not answer in {s_longestStart.TotalMinutes} minutes. It can still start.");
            }

            await Task.Delay(s_step, time, cancellationToken);
        }
    }

    private static ServerState StateOf(ManagedServer server, string? model, Dictionary<InstallMethod, IReadOnlyList<int>> running)
    {
        if (model is not null)
        {
            return server.Install is null || model == server.Model ? ServerState.Running : ServerState.Blocked;
        }

        bool hasProcess = server.Install is { } method && running[method].Contains(ServerRules.PortOf(server));
        return hasProcess ? ServerState.Starting : ServerState.Stopped;
    }

    private static InstallMethod MethodOf(ManagedServer server) =>
        server.Install ?? throw Problem($"{server.Name} is an existing server. This app cannot stop it.");

    private static DataException Problem(string message) => new(message, innerException: null);
}
