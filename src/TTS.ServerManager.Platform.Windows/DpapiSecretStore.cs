using System.Security.Cryptography;

namespace TTS.ServerManager.Platform.Windows;

/// <summary>One file for each secret, which DPAPI encrypts for the current Windows user.</summary>
public sealed class DpapiSecretStore(string directory) : ISecretStore
{
    private static readonly byte[] s_entropy = "TTS.ServerManager.Secrets"u8.ToArray();
    private readonly Lock _lock = new();

    public byte[]? Read(string name)
    {
        string file = FileOf(name);
        lock (_lock)
        {
            if (!File.Exists(file))
            {
                return null;
            }

            try
            {
                return ProtectedData.Unprotect(File.ReadAllBytes(file), s_entropy, DataProtectionScope.CurrentUser);
            }
            catch (CryptographicException)
            {
                // Written by another user or machine, or damaged.
                return null;
            }
            catch (IOException)
            {
                return null;
            }
        }
    }

    public void Write(string name, byte[] data)
    {
        string file = FileOf(name);
        lock (_lock)
        {
            Directory.CreateDirectory(directory);
            string temp = file + ".tmp";
            File.WriteAllBytes(temp, ProtectedData.Protect(data, s_entropy, DataProtectionScope.CurrentUser));
            File.Move(temp, file, overwrite: true);
        }
    }

    public void Delete(string name)
    {
        string file = FileOf(name);
        lock (_lock)
        {
            if (File.Exists(file))
            {
                File.Delete(file);
            }
        }
    }

    private string FileOf(string name) => Path.Combine(directory, SecretName.Check(name) + ".secret");
}
