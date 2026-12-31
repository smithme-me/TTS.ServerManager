namespace TTS.ServerManager.Core.Speech;

/// <summary>What the kinds of Qwen3-TTS accept. Each other model only has voices with a name.</summary>
public static class SpeechRules
{
    private const string Design = "VoiceDesign";
    private const string Clone = "Base";
    private const string Ready = "CustomVoice";

    public const string AnyLanguage = "Auto";

    public static IReadOnlyList<string> Languages { get; } =
    [
        AnyLanguage, "English", "Chinese", "French", "German", "Italian", "Japanese", "Korean", "Portuguese", "Russian", "Spanish",
    ];

    /// <summary>The <c>task_type</c> of the request; null for a model that is not Qwen3-TTS.</summary>
    public static string? TaskTypeOf(string model)
    {
        bool isQwen = model.Contains("Qwen3-TTS", StringComparison.OrdinalIgnoreCase);
        return isQwen ? Array.Find([Design, Clone, Ready], t => model.EndsWith(t, StringComparison.OrdinalIgnoreCase)) : null;
    }

    public static SpeechNeed NeedOf(string model) => TaskTypeOf(model) switch
    {
        Design => SpeechNeed.Description,
        Clone => SpeechNeed.Sample,
        _ => SpeechNeed.Voice,
    };

    /// <summary>True when the user can say how a ready voice speaks.</summary>
    public static bool HasStyle(string model) => TaskTypeOf(model) == Ready;
}
