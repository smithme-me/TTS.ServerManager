namespace TTS.ServerManager.Core.Servers;

/// <param name="Id">The name on Hugging Face.</param>
/// <param name="Name">For the user.</param>
/// <param name="Use">What the model does.</param>
public sealed record SpeechModel(string Id, string Name, string Use)
{
    /// <summary>The models that a new server can have. A list can also have another one, from the file.</summary>
    public static IReadOnlyList<SpeechModel> All { get; } =
    [
        new("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", "VoiceDesign 1.7B", "Makes a new voice from a description."),
        new("Qwen/Qwen3-TTS-12Hz-1.7B-Base", "Base 1.7B", "Voice clone: speaks in the voice of a sample."),
        new("Qwen/Qwen3-TTS-12Hz-0.6B-Base", "Base 0.6B", "Voice clone, with less memory and less quality."),
        new("Qwen/Qwen3-TTS-12Hz-1.7B-CustomVoice", "CustomVoice 1.7B", "Speaks in one of the voices of the model."),
        new("Qwen/Qwen3-TTS-12Hz-0.6B-CustomVoice", "CustomVoice 0.6B", "Ready voices, with less memory and less quality."),
    ];

    public static string NameOf(string id) => All.FirstOrDefault(m => m.Id == id)?.Name ?? id;
}
