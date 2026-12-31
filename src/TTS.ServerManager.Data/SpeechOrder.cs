namespace TTS.ServerManager.Data;

/// <summary>A text to speak. Null values are for models that do not have them, and do not go to the server.</summary>
/// <param name="Model">The model that the server has loaded.</param>
/// <param name="Text">What to say.</param>
public sealed record SpeechOrder(string Model, string Text)
{
    /// <summary>The kind of a Qwen3-TTS model.</summary>
    public string? TaskType { get; init; }

    public string? Language { get; init; }

    /// <summary>The name of a voice that the server has.</summary>
    public string? Voice { get; init; }

    /// <summary>The description of a new voice, or how a ready voice speaks.</summary>
    public string? Instructions { get; init; }

    /// <summary>The voice to copy, as <see cref="ISoundFiles.ReadSampleAsync"/> gives it.</summary>
    public string? Sample { get; init; }

    /// <summary>What the sample says. Without it, the server copies only the sound of the voice, and not its style.</summary>
    public string? SampleText { get; init; }
}
