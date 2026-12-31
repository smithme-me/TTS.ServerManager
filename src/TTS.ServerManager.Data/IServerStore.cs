namespace TTS.ServerManager.Data;

/// <summary>The list of servers. A method throws <see cref="DataException"/> for a failure that the user can read about.</summary>
public interface IServerStore
{
    /// <exception cref="DataException">The list is there but cannot be read. A save would then lose it.</exception>
    Task<IReadOnlyList<ManagedServer>> GetServersAsync(CancellationToken cancellationToken);

    Task SaveServersAsync(IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken);
}
