namespace TTS.ServerManager.Data;

/// <summary>The web API of a speech server.</summary>
public interface ISpeechApi
{
    /// <summary>The model that the server has loaded. Null when no server answers there.</summary>
    Task<string?> GetModelAsync(string address, CancellationToken cancellationToken);

    /// <summary>The names of the voices of the server. Empty when it has none, or does not say.</summary>
    Task<IReadOnlyList<string>> GetVoicesAsync(string address, CancellationToken cancellationToken);

    /// <returns>A WAV file.</returns>
    /// <exception cref="DataException">The server refused the order.</exception>
    /// <exception cref="HttpRequestException">The server is away.</exception>
    Task<byte[]> SpeakAsync(string address, SpeechOrder order, CancellationToken cancellationToken);
}
