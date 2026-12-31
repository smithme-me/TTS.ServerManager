using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>What each server does now. <c>changed</c> shows it.</summary>
internal sealed class ServerRuns(ServerControl control, Action changed)
{
    private readonly Dictionary<string, ServerStatus> _statuses = [];
    private readonly Dictionary<string, CancellationTokenSource> _starts = [];

    /// <summary>Null until the first check.</summary>
    public ServerStatus? StatusOf(ManagedServer server) => _statuses.GetValueOrDefault(server.Address);

    /// <summary>Also waits for the servers that start now, so that their rows change when they are ready.</summary>
    public async Task RefreshAsync(IReadOnlyList<ManagedServer> servers)
    {
        IReadOnlyList<ServerStatus> found = await control.GetStatusesAsync(servers, CancellationToken.None);
        ManagedServer[] free = [.. servers.Where(s => !IsBusy(s))];
        foreach ((ManagedServer server, ServerStatus status) in servers.Zip(found).Where(p => free.Contains(p.First)))
        {
            _statuses[server.Address] = status;
        }

        changed();
        await Task.WhenAll(free.Where(s => StatusOf(s)?.State == ServerState.Starting).Select(s => FollowAsync(s, servers)));
    }

    /// <summary>Another program started the server, or this app before it ended. The one that started it says why it failed.</summary>
    private async Task FollowAsync(ManagedServer server, IReadOnlyList<ManagedServer> servers)
    {
        try
        {
            await StartAsync(server, servers);
        }
        catch (DataException)
        {
            // The row shows that it stopped.
        }
    }

    /// <summary>A stop of the server also ends this, without an error.</summary>
    public async Task StartAsync(ManagedServer server, IReadOnlyList<ManagedServer> servers)
    {
        using var stop = new CancellationTokenSource();
        _starts[server.Address] = stop;
        Show(server, ServerState.Starting);
        try
        {
            await control.StartAsync(server, servers, stop.Token);
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested)
        {
            // The stop shows what the server does.
        }
        finally
        {
            _starts.Remove(server.Address);
            if (!stop.IsCancellationRequested)
            {
                await CheckAsync(server);
            }
        }
    }

    public async Task StopAsync(ManagedServer server)
    {
        if (_starts.TryGetValue(server.Address, out CancellationTokenSource? start))
        {
            await start.CancelAsync();
        }

        Show(server, ServerState.Stopping);
        try
        {
            await control.StopAsync(server, CancellationToken.None);
        }
        finally
        {
            await CheckAsync(server);
        }
    }

    private bool IsBusy(ManagedServer server) =>
        _starts.ContainsKey(server.Address) || StatusOf(server)?.State == ServerState.Stopping;

    private async Task CheckAsync(ManagedServer server)
    {
        IReadOnlyList<ServerStatus> found = await control.GetStatusesAsync([server], CancellationToken.None);
        _statuses[server.Address] = found[0];
        changed();
    }

    private void Show(ManagedServer server, ServerState state)
    {
        _statuses[server.Address] = new ServerStatus(state, Model: null);
        changed();
    }
}
