namespace TTS.ServerManager.Platform;

/// <summary>Keeps secrets, such as a token cache. An implementation protects them at rest.</summary>
public interface ISecretStore
{
    /// <summary>Null when nothing is stored, or the stored data cannot be read.</summary>
    byte[]? Read(string name);

    /// <exception cref="ArgumentException">The name is not a plain name (<see cref="SecretName"/>).</exception>
    void Write(string name, byte[] data);

    void Delete(string name);
}
