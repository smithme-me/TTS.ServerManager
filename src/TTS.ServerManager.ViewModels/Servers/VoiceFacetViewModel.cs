using CommunityToolkit.Mvvm.ComponentModel;
using TTS.ServerManager.Core.Speech;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>One axis of the voice chart, and its slider.</summary>
public sealed partial class VoiceFacetViewModel : ObservableObject
{
    /// <summary>The highest level, in the type that a slider needs.</summary>
    public const double SliderEnd = VoiceFacet.Highest;

    private readonly VoiceFacet _facet;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Words), nameof(Tip))]
    private int _level = VoiceFacet.Middle;

    internal VoiceFacetViewModel(VoiceFacet facet) => _facet = facet;

    public static int MiddleLevel => VoiceFacet.Middle;

    public static int HighestLevel => VoiceFacet.Highest;

    public string Name => _facet.Name;

    public string Low => _facet.Low;

    public string High => _facet.High;

    /// <summary>Empty in the middle.</summary>
    public string Words => _facet.Words[Math.Clamp(Level, 0, VoiceFacet.Highest)];

    /// <summary>For the slider.</summary>
    public string Tip => Level == VoiceFacet.Middle ? "In the middle, so not in the description" : Words;
}
