namespace TTS.ServerManager.Core.Speech;

/// <summary>A choice of the guide.</summary>
/// <param name="Name">For the user.</param>
/// <param name="Words">For the model.</param>
public sealed record VoiceChoice(string Name, string Words)
{
    public static IReadOnlyList<VoiceChoice> Genders { get; } =
    [
        new("Female", "female"), new("Male", "male"), new("Neutral", "gender-neutral"),
    ];

    public static IReadOnlyList<VoiceChoice> Ages { get; } =
    [
        new("Child", "very young, childlike"),
        new("Teenager", "teenage"),
        new("Young adult", "young adult"),
        new("Middle-aged", "middle-aged"),
        new("Elderly", "elderly"),
    ];

    public static IReadOnlyList<VoiceChoice> Moods { get; } =
    [
        new("Cheerful", "cheerful"),
        new("Gentle", "gentle"),
        new("Soothing", "soothing"),
        new("Playful", "playful"),
        new("Confident", "confident"),
        new("Serious", "serious"),
        new("Mysterious", "mysterious"),
        new("Sad", "sad"),
        new("Nervous", "nervous"),
        new("Angry", "angry"),
    ];

    public static IReadOnlyList<VoiceChoice> Uses { get; } =
    [
        new("Audiobook", "the narration of an audiobook"),
        new("Documentary", "the narration of a documentary"),
        new("News", "a news broadcast"),
        new("Podcast", "a podcast"),
        new("Advertisement", "an advertisement"),
        new("Voice assistant", "a voice assistant"),
        new("Animated character", "an animated character"),
        new("Game character", "a character in a game"),
    ];
}
