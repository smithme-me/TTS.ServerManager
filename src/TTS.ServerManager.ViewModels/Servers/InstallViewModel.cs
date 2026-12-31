using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>The dialog that installs vLLM-Omni for all servers of one method.</summary>
public sealed partial class InstallViewModel : ObservableObject
{
    private readonly InstallMethod _method;
    private readonly IServerHosts _hosts;

    /// <summary>What the install writes, one line for each step.</summary>
    [ObservableProperty]
    private string _log = "";

    [ObservableProperty]
    private string? _outcome;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(InstallCommand))]
    private bool _isDone;

    internal InstallViewModel(InstallMethod method, IServerHosts hosts)
    {
        _method = method;
        _hosts = hosts;
    }

    public string Plan => InstallText.Plan(_method);

    private bool CanInstall() => !IsDone;

    [RelayCommand(CanExecute = nameof(CanInstall), IncludeCancelCommand = true)]
    private async Task InstallAsync(CancellationToken cancellationToken)
    {
        Log = "";
        Outcome = null;
        try
        {
            IsDone = await _hosts.InstallAsync(_method, AddLine, cancellationToken);
            Outcome = IsDone ? "vLLM-Omni is installed." : "The install failed. The last lines say why.";
        }
        catch (OperationCanceledException)
        {
            Outcome = "The install stopped. The next install uses the downloads that are already complete.";
        }
    }

    private void AddLine(string line) => Log += line + "\n";
}
