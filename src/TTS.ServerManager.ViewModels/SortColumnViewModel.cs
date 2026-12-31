using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TTS.ServerManager.ViewModels;

/// <summary>A column header. A click sorts ascending, the next one descending, and the third goes back to the order of the list.</summary>
public sealed partial class SortColumnViewModel : ObservableObject
{
    [ObservableProperty]
    private bool _isAscending;

    [ObservableProperty]
    private bool _isDescending;

    internal SortColumnViewModel(string label, Action<SortColumnViewModel> sort)
    {
        Label = label;
        SortCommand = new RelayCommand(() => sort(this));
    }

    public string Label { get; }

    public IRelayCommand SortCommand { get; }
}
