using System.Globalization;

namespace TTS.ServerManager.ViewModels;

internal static class Accents
{
    /// <summary><c>#RRGGBB</c> in upper case, from that form with or without the <c>#</c>; null for anything else.</summary>
    public static string? Normalize(string? text)
    {
        string hex = (text ?? "").Trim().TrimStart('#');
        bool valid = hex.Length == 6 && int.TryParse(hex, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);
        return valid ? "#" + hex.ToUpperInvariant() : null;
    }
}
