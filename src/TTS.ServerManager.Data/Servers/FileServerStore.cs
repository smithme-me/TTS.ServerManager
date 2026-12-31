using System.Text.Json;

namespace TTS.ServerManager.Data.Servers;

/// <summary>The servers in one JSON file.</summary>
internal sealed class FileServerStore(string file) : IServerStore
{
    public async Task<IReadOnlyList<ManagedServer>> GetServersAsync(CancellationToken cancellationToken)
    {
        if (!File.Exists(file))
        {
            return [];
        }

        try
        {
            ServerFile? saved = JsonSerializer.Deserialize(
                await File.ReadAllTextAsync(file, cancellationToken), ServerJsonContext.Default.ServerFile);

            ManagedServer[] servers = [.. (saved?.Servers ?? []).OfType<ManagedServer>()];
            if (saved?.Servers.Count != servers.Length)
            {
                throw new JsonException("A server has no content.");
            }

            return Array.Find(servers, s => !HasWebAddress(s)) is { } wrong
                ? throw new JsonException($"The address of {wrong.Name} is not a web address.")
                : servers;
        }
        catch (JsonException ex)
        {
            throw new DataException($"The list of servers is damaged. Correct or delete {file}. {ex.Message}", ex);
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            throw new DataException($"The list of servers cannot be read: {ex.Message}", ex);
        }
    }

    public async Task SaveServersAsync(IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        string temp = file + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file) ?? throw new InvalidOperationException($"The file {file} has no folder."));
            await File.WriteAllTextAsync(
                temp, JsonSerializer.Serialize(new ServerFile(servers), ServerJsonContext.Default.ServerFile), cancellationToken);

            File.Move(temp, file, overwrite: true);
        }
        catch (Exception ex) when (IsFileError(ex))
        {
            throw new DataException($"The list of servers cannot be saved: {ex.Message}", ex);
        }
    }

    private static bool HasWebAddress(ManagedServer server) =>
        Uri.TryCreate(server.Address, UriKind.Absolute, out Uri? uri) && uri.Scheme is "http" or "https";

    private static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException;
}
