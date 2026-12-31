using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>Speech that a server made in this run of the app.</summary>
public sealed partial class ClipViewModel : ObservableObject
{
    /// <summary>True for the clip that played last, also after its end, because the player does not report the end.</summary>
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StopCommand))]
    private bool _isPlaying;

    internal ClipViewModel(SpeakViewModel page, string path, string text, string voice)
    {
        Path = path;
        Text = text;
        Voice = voice;
        PlayCommand = new RelayCommand(() => page.Play(this));
        StopCommand = new RelayCommand(page.StopSound, () => IsPlaying);
        SaveCommand = new AsyncRelayCommand(() => page.SaveAsync(path));
        RemoveCommand = new AsyncRelayCommand(() => page.RemoveAsync(this));
    }

    public string Text { get; }

    internal string Path { get; }

    /// <summary>The description, the name or the sample of the voice.</summary>
    public string Voice { get; }

    public IRelayCommand PlayCommand { get; }

    public IRelayCommand StopCommand { get; }

    public IAsyncRelayCommand SaveCommand { get; }

    public IAsyncRelayCommand RemoveCommand { get; }
}
