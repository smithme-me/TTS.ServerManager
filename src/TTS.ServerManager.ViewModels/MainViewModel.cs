using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.ViewModels.Interfaces;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.ViewModels;

/// <summary>The main window: the pages, and the way to the settings.</summary>
public sealed partial class MainViewModel(IAppServices services, IDialogs dialogs) : ObservableObject
{
    public SettingsViewModel Settings { get; } = new(services, dialogs);

    public ServersViewModel Servers { get; } = new(
        services.Data.Servers, services.Platform.Hosts, services.Control,
        new SpeechTools(services.Data.Speech, services.Data.Sounds, services.Platform.Player, dialogs));

    // A load ends when each server that starts now is ready, so another one must be possible before that.
    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task StartAsync() => Servers.LoadCommand.ExecuteAsync(null);

    [RelayCommand(AllowConcurrentExecutions = true)]
    private Task RefreshAsync() => Servers.LoadCommand.ExecuteAsync(null);

    [RelayCommand]
    private Task OpenSettingsAsync() => dialogs.ShowSettingsAsync(Settings);
}
