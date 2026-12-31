namespace TTS.ServerManager.Core.Speech;

/// <summary>The answers of the guide. Null and empty values say nothing.</summary>
public sealed record VoiceTraits
{
    public VoiceChoice? Gender { get; init; }

    public VoiceChoice? Age { get; init; }

    public VoiceChoice? Mood { get; init; }

    public VoiceChoice? Use { get; init; }

    public string Accent { get; init; } = "";

    /// <summary>Sentences of the user, for the end.</summary>
    public string More { get; init; } = "";

    /// <summary>The words of the chosen levels of <see cref="VoiceFacet.Sound"/>.</summary>
    public IReadOnlyList<string> Sound { get; init; } = [];

    /// <summary>The words of the chosen levels of <see cref="VoiceFacet.Delivery"/>.</summary>
    public IReadOnlyList<string> Delivery { get; init; } = [];

    /// <summary>The description for the model; empty when nothing is chosen.</summary>
    public string Describe()
    {
        string who = Join(" ", " ", [Age?.Words ?? "", Gender?.Words ?? ""]);
        string article = who.StartsWith('e') ? "An" : "A";
        return Join(" ", " ",
        [
            Sentence($"{article} {{0}} voice.", who),
            Sentence("The accent is {0}.", Accent.Trim().TrimEnd('.')),
            Sentence("The voice is {0}.", Join(", ", " and ", Sound)),
            Sentence("It speaks {0}.", Join(", ", " and ", Delivery)),
            Sentence("The mood is {0}.", Mood?.Words ?? ""),
            Sentence("It is suitable for {0}.", Use?.Words ?? ""),
            More.Trim(),
        ]);
    }

    private static string Sentence(string form, string words) =>
        words.Length == 0 ? "" : form.Replace("{0}", words, StringComparison.Ordinal);

    private static string Join(string separator, string last, IReadOnlyList<string> words)
    {
        string[] said = [.. words.Where(w => w.Length > 0)];
        return said.Length < 2 ? string.Concat(said) : string.Join(separator, said.SkipLast(1)) + last + said[^1];
    }
}
