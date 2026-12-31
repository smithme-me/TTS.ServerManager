using TTS.ServerManager.Data;

namespace TTS.ServerManager.Tests;

/// <summary>The model that answers at each address, which speaks at once.</summary>
internal sealed class FakeSpeechApi : ISpeechApi
{
    public Dictionary<string, string> Models { get; } = [];

    public IReadOnlyList<string> Voices { get; set; } = [];

    public List<SpeechOrder> Orders { get; } = [];

    /// <summary>What the server does with an order. By default, it gives a sound.</summary>
    public Func<CancellationToken, Task<byte[]>> OnSpeakAsync { get; set; } = _ => Task.FromResult<byte[]>([1, 2, 3]);

    public Task<string?> GetModelAsync(string address, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Models.GetValueOrDefault(address));
    }

    public Task<IReadOnlyList<string>> GetVoicesAsync(string address, CancellationToken cancellationToken) => Task.FromResult(Voices);

    public Task<byte[]> SpeakAsync(string address, SpeechOrder order, CancellationToken cancellationToken)
    {
        Orders.Add(order);
        return OnSpeakAsync(cancellationToken);
    }
}
