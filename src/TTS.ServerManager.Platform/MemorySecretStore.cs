using System.Collections.Concurrent;

namespace TTS.ServerManager.Platform;

/// <summary>Keeps the secrets for this run only, where the OS has no protected store that the app uses.</summary>
public sealed class MemorySecretStore : ISecretStore
{
    private readonly ConcurrentDictionary<string, byte[]> _secrets = new(StringComparer.Ordinal);

    public byte[]? Read(string name) => _secrets.GetValueOrDefault(SecretName.Check(name));

    public void Write(string name, byte[] data) => _secrets[SecretName.Check(name)] = data;

    public void Delete(string name) => _secrets.TryRemove(SecretName.Check(name), out _);
}
