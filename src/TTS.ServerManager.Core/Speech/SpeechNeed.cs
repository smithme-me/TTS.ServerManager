namespace TTS.ServerManager.Core.Speech;

/// <summary>What a model needs besides the text.</summary>
public enum SpeechNeed
{
    /// <summary>The name of one of its voices.</summary>
    Voice,

    /// <summary>The description of a new voice.</summary>
    Description,

    /// <summary>A voice to copy.</summary>
    Sample,
}
