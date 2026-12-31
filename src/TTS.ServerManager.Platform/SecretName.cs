namespace TTS.ServerManager.Platform;

/// <summary>A secret name becomes a file name, so it has ASCII letters, digits and <c>-</c> only.</summary>
public static class SecretName
{
    private const int MaxLength = 64;

    public static string Check(string name)
    {
        bool valid = name.Length is > 0 and <= MaxLength && name.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
        return valid ? name : throw new ArgumentException("A secret name has ASCII letters, digits and '-' only.", nameof(name));
    }
}
