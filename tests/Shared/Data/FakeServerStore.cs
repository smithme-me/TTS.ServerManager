using TTS.ServerManager.Data;

namespace TTS.ServerManager.Tests;

/// <summary>Servers in memory, with failures and waits that a test sets.</summary>
internal sealed class FakeServerStore : IServerStore
{
    public List<ManagedServer> Servers { get; } = [];

    /// <summary>Thrown by the next calls.</summary>
    public Exception? Error { get; set; }

    /// <summary>A load waits for this, so that a test decides when its answer arrives.</summary>
    public Task Gate { get; set; } = Task.CompletedTask;

    public async Task<IReadOnlyList<ManagedServer>> GetServersAsync(CancellationToken cancellationToken)
    {
        ManagedServer[] servers = [.. Servers];
        Exception? error = Error;
        await Gate;
        return error is null ? servers : throw error;
    }

    public Task SaveServersAsync(IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        if (Error is not null)
        {
            return Task.FromException(Error);
        }

        ManagedServer[] saved = [.. servers];
        Servers.Clear();
        Servers.AddRange(saved);
        return Task.CompletedTask;
    }
}
