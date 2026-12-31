using TTS.ServerManager.Core.Speech;

namespace TTS.ServerManager.Core.Tests;

public sealed class VoiceTraitsTests
{
    [Fact]
    public void No_choice_gives_no_description() => Assert.Equal("", new VoiceTraits { Accent = " ", Sound = ["", ""] }.Describe());

    [Fact]
    public void Each_choice_becomes_a_part_of_the_description()
    {
        var voice = new VoiceTraits
        {
            Gender = VoiceChoice.Genders[1],
            Age = VoiceChoice.Ages[4],
            Mood = VoiceChoice.Moods[1],
            Use = VoiceChoice.Uses[0],
            Accent = " Irish. ",
            More = "It laughs often. ",
            Sound = ["low-pitched", "", "slightly raspy", "clear"],
            Delivery = ["slowly", "softly"],
        };

        Assert.Equal(
            "An elderly male voice. The accent is Irish. The voice is low-pitched, slightly raspy and clear. It speaks slowly and softly. "
            + "The mood is gentle. It is suitable for the narration of an audiobook. It laughs often.",
            voice.Describe());
    }

    [Fact]
    public void An_accent_with_a_placeholder_stays_as_it_is() =>
        Assert.Equal("The accent is {0} {x}.", new VoiceTraits { Accent = "{0} {x}" }.Describe());

    [Fact]
    public void Each_facet_has_words_for_each_level_but_the_middle()
    {
        Assert.All(VoiceFacet.Sound.Concat(VoiceFacet.Delivery), f =>
        {
            Assert.Equal(VoiceFacet.Highest + 1, f.Words.Count);
            Assert.Equal([VoiceFacet.Middle], f.Words.Index().Where(w => w.Item.Length == 0).Select(w => w.Index));
        });
    }

    [Fact]
    public void Each_standard_text_has_its_own_name() =>
        Assert.Equal(SamplePassage.All.Count, SamplePassage.All.Where(p => p.Text.Length > 100).DistinctBy(p => p.Name).Count());
}
