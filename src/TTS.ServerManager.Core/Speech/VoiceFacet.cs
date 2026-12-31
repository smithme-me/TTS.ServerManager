namespace TTS.ServerManager.Core.Speech;

/// <summary>One quality of a voice, on a scale with 5 levels.</summary>
/// <param name="Name">For the user.</param>
/// <param name="Low">The name of the lowest level.</param>
/// <param name="High">The name of the highest level.</param>
/// <param name="Words">For each level; the middle one says nothing, so that the model can choose.</param>
public sealed record VoiceFacet(string Name, string Low, string High, IReadOnlyList<string> Words)
{
    public const int Middle = 2;

    public const int Highest = 4;

    /// <summary>What the voice is.</summary>
    public static IReadOnlyList<VoiceFacet> Sound { get; } =
    [
        new("Pitch", "Low", "High", ["very low-pitched", "low-pitched", "", "high-pitched", "very high-pitched"]),
        new("Brightness", "Dark", "Bright", ["very dark", "warm", "", "bright", "very bright and crisp"]),
        new("Roughness", "Smooth", "Rough", ["very smooth", "smooth", "", "slightly raspy", "very raspy and gravelly"]),
        new("Breath", "Clear", "Breathy", ["very clear", "clear", "", "slightly breathy", "very breathy"]),
        new("Nasality", "Chest", "Nasal", ["very chesty", "chesty", "", "slightly nasal", "very nasal"]),
    ];

    /// <summary>How the voice speaks.</summary>
    public static IReadOnlyList<VoiceFacet> Delivery { get; } =
    [
        new("Speed", "Slow", "Fast", ["very slowly", "slowly", "", "fast", "very fast"]),
        new("Volume", "Whisper", "Powerful", ["in a whisper", "softly", "", "loudly", "very loudly and powerfully"]),
        new("Energy", "Calm", "Energetic", ["very calmly", "calmly", "", "with energy", "with very high energy"]),
        new("Expression", "Flat", "Dramatic", ["in a monotone", "with little emotion", "", "expressively", "very dramatically"]),
    ];
}
