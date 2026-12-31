namespace TTS.ServerManager.Data.Speech;

/// <summary>The body of <c>/v1/audio/speech</c>. The fields after the format are those that vLLM-Omni adds to the OpenAI API.</summary>
internal sealed record SpeechRequest(
    string Model,
    string Input,
    string? Voice,
    string? Instructions,
    string ResponseFormat,
    string? TaskType,
    string? Language,
    string? RefAudio,
    string? RefText,
    bool? XVectorOnlyMode);
