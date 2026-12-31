using TTS.ServerManager.Core.Speech;

namespace TTS.ServerManager.Core.Tests;

public sealed class SpeechRulesTests
{
    [Theory]
    [InlineData("Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", "VoiceDesign", SpeechNeed.Description, false)]
    [InlineData("Qwen/Qwen3-TTS-12Hz-0.6B-Base", "Base", SpeechNeed.Sample, false)]
    [InlineData("qwen/qwen3-tts-12hz-1.7b-customvoice", "CustomVoice", SpeechNeed.Voice, true)]
    [InlineData("other/Speech-Base", null, SpeechNeed.Voice, false)]
    [InlineData("kokoro", null, SpeechNeed.Voice, false)]
    [InlineData("", null, SpeechNeed.Voice, false)]
    public void The_name_of_the_model_tells_what_it_needs(string model, string? taskType, SpeechNeed need, bool hasStyle)
    {
        Assert.Equal(taskType, SpeechRules.TaskTypeOf(model));
        Assert.Equal(need, SpeechRules.NeedOf(model));
        Assert.Equal(hasStyle, SpeechRules.HasStyle(model));
    }
}
