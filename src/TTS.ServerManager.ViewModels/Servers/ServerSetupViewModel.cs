using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>The dialog for a server that this app runs: its name, its port, its model, and where it runs.</summary>
public sealed partial class ServerSetupViewModel : ObservableObject
{
    private readonly IReadOnlyList<ManagedServer> _others;
    private readonly IServerHosts _hosts;
    private readonly ManagedServer? _old;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NameError))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _name;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PortError))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _port;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(MemoryError))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _memory;

    [ObservableProperty]
    private SpeechModelViewModel _model;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasNoOptions))]
    private IReadOnlyList<InstallOptionViewModel>? _options;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private InstallOptionViewModel? _selected;

    /// <summary>The old server is null for a new one.</summary>
    internal ServerSetupViewModel(IReadOnlyList<ManagedServer> servers, ManagedServer? old, IServerHosts hosts)
    {
        _others = [.. servers.Where(s => s != old)];
        _old = old;
        _hosts = hosts;
        _name = old?.Name ?? "";
        _port = TextOf(old is null ? ServerRules.FreePort(servers) : ServerRules.PortOf(old));
        _memory = TextOf(old is null ? ServerRules.DefaultMemory : ServerRules.MemoryOf(old));
        Models = [.. ModelsFor(old?.Model).Select(m => new SpeechModelViewModel(m))];
        _model = Models.FirstOrDefault(m => m.Model.Id == old?.Model) ?? Models[0];
    }

    public event EventHandler? RequestClose;

    public string Title => _old is null ? "Create a new server" : "Change the server";

    public string ConfirmText => _old is null ? "Create" : "Save";

    public IReadOnlyList<SpeechModelViewModel> Models { get; }

    /// <summary>Null while the box is empty: the user did nothing wrong yet.</summary>
    public string? NameError => Name.Length == 0 ? null : ServerRules.NameProblem(Name, _others);

    public string? PortError => ServerRules.PortProblem(Port, _others);

    public string? MemoryError => ServerRules.MemoryProblem(Memory);

    /// <summary>True on an OS that cannot run a server. False until the check is done.</summary>
    public bool HasNoOptions => Options is { Count: 0 };

    /// <summary>Null until the user confirms.</summary>
    internal ManagedServer? Result { get; private set; }

    /// <summary>What the last check found.</summary>
    internal IReadOnlyList<InstallOption> Found => [.. (Options ?? []).Select(o => o.Option)];

    /// <summary>
    /// The user can start Docker and check again. The choice stays if it is still possible; the first choice is a method that
    /// already has vLLM-Omni.
    /// </summary>
    [RelayCommand]
    private async Task CheckAsync()
    {
        InstallMethod? before = Selected?.Option.Method ?? _old?.Install;
        IReadOnlyList<InstallOption> found = await _hosts.CheckAsync(CancellationToken.None);
        InstallOptionViewModel[] options = [.. found.Select(o => new InstallOptionViewModel(o))];
        Options = options;
        InstallOptionViewModel[] ready = [.. options.Where(o => o.IsReady)];
        Selected = ready.FirstOrDefault(o => o.Option.Method == before)
            ?? ready.FirstOrDefault(o => o.Option.Version is not null)
            ?? ready.FirstOrDefault();
    }

    private bool CanConfirm()
    {
        bool hasPlace = ServerRules.NameProblem(Name, _others) is null && PortError is null;
        return hasPlace && MemoryError is null && Selected is { IsReady: true };
    }

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (ServerRules.ParsePort(Port) is { } port && Selected is { } selected)
        {
            Result = new ManagedServer(Name.Trim(), ServerRules.LocalAddress(port), selected.Option.Method)
            {
                Model = Model.Model.Id,
                MemoryPercent = ServerRules.ParseMemory(Memory),
            };

            RequestClose?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke(this, EventArgs.Empty);

    /// <summary>With the model that the server has now, also when the app does not know it.</summary>
    private static IEnumerable<SpeechModel> ModelsFor(string? id) =>
        id is null || SpeechModel.All.Any(m => m.Id == id) ? SpeechModel.All : SpeechModel.All.Prepend(new SpeechModel(id, id, ""));

    private static string TextOf(int number) => number.ToString(CultureInfo.InvariantCulture);
}
