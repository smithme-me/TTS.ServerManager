using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Core.Speech;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>The form that writes the description of a voice from its parts.</summary>
public sealed partial class VoiceGuideViewModel : ObservableObject
{
    private const string Any = "Any";

    private readonly VoiceFacetViewModel[] _sound = [.. VoiceFacet.Sound.Select(f => new VoiceFacetViewModel(f))];
    private readonly VoiceFacetViewModel[] _delivery = [.. VoiceFacet.Delivery.Select(f => new VoiceFacetViewModel(f))];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _gender = Any;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _age = Any;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _mood = Any;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _use = Any;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _accent = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Text))]
    private string _more = "";

    internal VoiceGuideViewModel()
    {
        Facets = [.. _sound, .. _delivery];
        foreach (VoiceFacetViewModel facet in Facets)
        {
            facet.PropertyChanged += (_, _) => OnPropertyChanged(nameof(Text));
        }
    }

    public IReadOnlyList<string> Genders { get; } = NamesOf(VoiceChoice.Genders);

    public IReadOnlyList<string> Ages { get; } = NamesOf(VoiceChoice.Ages);

    public IReadOnlyList<string> Moods { get; } = NamesOf(VoiceChoice.Moods);

    public IReadOnlyList<string> Uses { get; } = NamesOf(VoiceChoice.Uses);

    public IReadOnlyList<VoiceFacetViewModel> Facets { get; }

    /// <summary>The description; empty when nothing is chosen.</summary>
    public string Text => new VoiceTraits
    {
        Gender = Find(VoiceChoice.Genders, Gender),
        Age = Find(VoiceChoice.Ages, Age),
        Mood = Find(VoiceChoice.Moods, Mood),
        Use = Find(VoiceChoice.Uses, Use),
        Accent = Accent,
        More = More,
        Sound = [.. _sound.Select(f => f.Words)],
        Delivery = [.. _delivery.Select(f => f.Words)],
    }.Describe();

    [RelayCommand]
    private void Reset()
    {
        Gender = Age = Mood = Use = Any;
        Accent = More = "";
        foreach (VoiceFacetViewModel facet in Facets)
        {
            facet.Level = VoiceFacet.Middle;
        }
    }

    private static IReadOnlyList<string> NamesOf(IReadOnlyList<VoiceChoice> choices) => [Any, .. choices.Select(c => c.Name)];

    private static VoiceChoice? Find(IReadOnlyList<VoiceChoice> choices, string name) => choices.FirstOrDefault(c => c.Name == name);
}
