using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels.Interfaces;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>The servers of the user. Without one, the page asks for an existing server or a new one.</summary>
public sealed partial class ServersViewModel : ObservableObject
{
    private readonly IServerStore _store;
    private readonly IServerHosts _hosts;
    private readonly ServerControl _control;
    private readonly ServerRuns _runs;
    private readonly IDialogs _dialogs;
    private readonly SpeechTools _tools;
    private readonly Dictionary<string, SpeakViewModel> _speakers = [];
    private readonly LatestRequest _load = new();
    private readonly LatestRequest _check = new();
    private readonly TableSort<ServerViewModel> _sort;
    private IReadOnlyList<InstallOption> _installs = [];
    private bool _isChangingRows;

    /// <summary>Null until a load works: a save without the old list would lose it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsEmpty), nameof(HasServers))]
    [NotifyCanExecuteChangedFor(nameof(AddCommand), nameof(CreateCommand))]
    private IReadOnlyList<ManagedServer>? _servers;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RemoveCommand), nameof(CopyAddressCommand), nameof(InstallCommand), nameof(EditCommand))]
    [NotifyCanExecuteChangedFor(nameof(StartCommand), nameof(StopCommand))]
    private ServerViewModel? _selected;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AddCommand), nameof(CreateCommand), nameof(RemoveCommand), nameof(InstallCommand), nameof(EditCommand))]
    private bool _isBusy;

    [ObservableProperty]
    private string? _error;

    /// <summary>The tab for the selected server; null without one.</summary>
    [ObservableProperty]
    private SpeakViewModel? _speak;

    /// <summary>The tab that is open: the list, or the use of the selected server.</summary>
    [ObservableProperty]
    private int _page;

    internal ServersViewModel(IServerStore store, IServerHosts hosts, ServerControl control, SpeechTools tools)
    {
        _store = store;
        _hosts = hosts;
        _control = control;
        _runs = new ServerRuns(control, ShowRows);
        _dialogs = tools.Dialogs;
        _tools = tools;
        _sort = new TableSort<ServerViewModel>(
            ShowRows, ("Name", r => r.Name), ("Model", r => r.Model), ("Address", r => r.Address), ("Runs in", r => r.Kind), ("State", r => r.State));
    }

    public ObservableCollection<ServerViewModel> Rows { get; } = [];

    public SortColumnViewModel NameColumn => _sort.Columns[0];

    public SortColumnViewModel ModelColumn => _sort.Columns[1];

    public SortColumnViewModel AddressColumn => _sort.Columns[2];

    public SortColumnViewModel KindColumn => _sort.Columns[3];

    public SortColumnViewModel StateColumn => _sort.Columns[4];

    /// <summary>For the tray: the servers of this app that use the graphics card.</summary>
    public string Summary
    {
        get
        {
            string text = string.Join(", ", Rows.Where(r => r.CanStop || r.IsWorking).Select(r => $"{r.Name}: {r.State}"));
            return text.Length == 0 ? "No server runs" : text;
        }
    }

    public bool IsEmpty => Servers is { Count: 0 };

    public bool HasServers => Servers is { Count: > 0 };

    private bool CanChange() => Servers is not null && !IsBusy;

    private bool HasSelection() => Selected is not null;

    private bool CanRemove() => HasSelection() && CanChange();

    private bool CanEdit() => Selected is { CanEdit: true } && CanChange();

    private bool CanStart() => Selected is { CanStart: true };

    private bool CanStop() => Selected is { CanStop: true };

    private bool CanInstall() => Selected is { NeedsInstall: true } && !IsBusy;

    /// <summary>A second load while the first one runs takes over: the result of the first one is dropped.</summary>
    [RelayCommand(AllowConcurrentExecutions = true)]
    private async Task LoadAsync()
    {
        await RunAsync(() => _store.GetServersAsync(CancellationToken.None));
        await Task.WhenAll(CheckInstallsAsync(), CheckStatusesAsync());
    }

    [RelayCommand(CanExecute = nameof(CanChange), AllowConcurrentExecutions = true)]
    private async Task AddAsync()
    {
        if (Servers is { } servers)
        {
            var dialog = new AddServerViewModel(servers);
            await _dialogs.ShowAsync(dialog);
            if (dialog.Result is { } result)
            {
                await SaveAndSelectAsync([.. servers, result], result);
                await CheckStatusesAsync();
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanChange), AllowConcurrentExecutions = true)]
    private async Task CreateAsync()
    {
        if (Servers is { } servers)
        {
            await SetUpAsync(servers, old: null);
        }
    }

    [RelayCommand(CanExecute = nameof(CanEdit), AllowConcurrentExecutions = true)]
    private async Task EditAsync()
    {
        if (Selected is { Server: var old } && Servers is { } servers)
        {
            await SetUpAsync(servers, old);
        }
    }

    /// <summary>Ends when the server answers. The user can start another one before that.</summary>
    [RelayCommand(CanExecute = nameof(CanStart), AllowConcurrentExecutions = true)]
    private Task StartAsync() => ReportAsync(async () =>
    {
        Error = null;
        if (Selected is { Server: var server } && Servers is { } servers && await MakeRoomAsync(server, servers))
        {
            await _runs.StartAsync(server, servers);
        }
    });

    [RelayCommand(CanExecute = nameof(CanStop), AllowConcurrentExecutions = true)]
    private Task StopAsync() => ReportAsync(() =>
    {
        Error = null;
        return Selected is { Server: var server } ? _runs.StopAsync(server) : Task.CompletedTask;
    });

    /// <summary>The servers of a method share the install, so this changes the state of all of them.</summary>
    [RelayCommand(CanExecute = nameof(CanInstall))]
    private async Task InstallAsync()
    {
        if (Selected?.Server.Install is { } method)
        {
            await _dialogs.ShowAsync(new InstallViewModel(method, _hosts));
            await CheckInstallsAsync();
        }
    }

    /// <summary>Changes the list only: a server that runs continues.</summary>
    [RelayCommand(CanExecute = nameof(CanRemove))]
    private async Task RemoveAsync()
    {
        if (Selected is not { } row || Servers is not { } servers)
        {
            return;
        }

        string note = row.CanStop ? "It runs now and continues, but this app cannot stop it after that." : "This does not change the server itself.";
        if (await _dialogs.ConfirmAsync("Remove server", $"Remove {row.Name} from the list? {note}", "Remove"))
        {
            await SaveAsync([.. servers.Where(s => s != row.Server)]);
        }
    }

    [RelayCommand(CanExecute = nameof(HasSelection))]
    private void CopyAddress()
    {
        if (Selected is { } row)
        {
            _dialogs.Copy(row.Address);
        }
    }

    /// <summary>The new values take the place of the old server; it is null for a new one, which goes to the end.</summary>
    private async Task SetUpAsync(IReadOnlyList<ManagedServer> servers, ManagedServer? old)
    {
        var dialog = new ServerSetupViewModel(servers, old, _hosts);
        await _dialogs.ShowAsync(dialog);
        _installs = dialog.Found;
        if (dialog.Result is not { } result)
        {
            ShowRows();
            return;
        }

        await SaveAndSelectAsync(old is null ? [.. servers, result] : [.. servers.Select(s => s == old ? result : s)], result);
        if (Error is null && CanInstall())
        {
            await InstallAsync();
        }

        await CheckStatusesAsync();
    }

    /// <summary>Asks before it stops other servers.</summary>
    /// <returns>False when the user keeps them.</returns>
    private async Task<bool> MakeRoomAsync(ManagedServer server, IReadOnlyList<ManagedServer> servers)
    {
        IReadOnlyList<ManagedServer> running = await _control.GetRunningOthersAsync(server, servers, CancellationToken.None);
        if (!ServerControl.IsTooMuch(server, running))
        {
            return true;
        }

        string names = string.Join(", ", running.Select(s => s.Name));
        string message = $"The graphics card has no room for {server.Name} next to {names}. Stop {names} first?";
        if (!await _dialogs.ConfirmAsync("Start server", message, "Stop and start"))
        {
            return false;
        }

        await Task.WhenAll(running.Select(_runs.StopAsync));
        return true;
    }

    /// <summary>
    /// Ends when each server that starts now is ready, which can take minutes. The commands that call this therefore permit a second run.
    /// </summary>
    private Task CheckStatusesAsync() => ReportAsync(() => Servers is { Count: > 0 } servers ? _runs.RefreshAsync(servers) : Task.CompletedTask);

    private async Task ReportAsync(Func<Task> work)
    {
        try
        {
            await work();
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            Error = Errors.Describe(ex);
        }
    }

    private async Task SaveAndSelectAsync(IReadOnlyList<ManagedServer> servers, ManagedServer selected)
    {
        await SaveAsync(servers);
        Selected = Rows.FirstOrDefault(r => r.Server == selected) ?? Selected;
    }

    /// <summary>Not a part of the load: the start of WSL can take 10 seconds, and the list is of use before that.</summary>
    private async Task CheckInstallsAsync()
    {
        if (Servers?.Any(s => s.Install is not null) != true)
        {
            return;
        }

        Func<bool> isLatest = _check.Start();
        IReadOnlyList<InstallOption> found = await _hosts.CheckAsync(CancellationToken.None);
        if (isLatest())
        {
            _installs = found;
            ShowRows();
        }
    }

    private Task SaveAsync(IReadOnlyList<ManagedServer> servers) => RunAsync(async () =>
    {
        await _store.SaveServersAsync(servers, CancellationToken.None);
        return servers;
    });

    /// <summary>Shows the list that the work gives, if no newer work started. A failure keeps the rows.</summary>
    private async Task RunAsync(Func<Task<IReadOnlyList<ManagedServer>>> work)
    {
        Func<bool> isLatest = _load.Start();
        IsBusy = true;
        Error = null;
        try
        {
            IReadOnlyList<ManagedServer> servers = await work();
            if (isLatest())
            {
                Servers = servers;
                ShowRows();
            }
        }
        catch (Exception ex) when (Errors.IsExpected(ex))
        {
            if (isLatest())
            {
                Error = Errors.Describe(ex);
            }
        }
        finally
        {
            if (isLatest())
            {
                IsBusy = false;
            }
        }
    }

    private ServerViewModel RowOf(ManagedServer server) =>
        new(server, _installs.FirstOrDefault(i => i.Method == server.Install), _runs.StatusOf(server));

    partial void OnSelectedChanged(ServerViewModel? value)
    {
        if (!_isChangingRows)
        {
            ShowSpeaker();
        }
    }

    partial void OnSpeakChanged(SpeakViewModel? value) => Page = value is null ? 0 : Page;

    /// <summary>Each server keeps its texts and its speech while the app runs.</summary>
    private void ShowSpeaker()
    {
        if (Selected is not { } row)
        {
            Speak = null;
        }
        else if (_speakers.TryGetValue(row.Address, out SpeakViewModel? speaker))
        {
            speaker.Show(row);
            Speak = speaker;
        }
        else
        {
            Speak = _speakers[row.Address] = new SpeakViewModel(row, _tools);
        }
    }

    private void ShowRows()
    {
        // The table clears the selection when its rows go away, and the open tab must stay.
        _isChangingRows = true;
        ManagedServer? selected = Selected?.Server;
        ServerViewModel[] rows = [.. _sort.Apply((Servers ?? []).Select(RowOf))];
        Rows.Clear();
        foreach (ServerViewModel row in rows)
        {
            Rows.Add(row);
        }

        Selected = rows.FirstOrDefault(r => r.Server == selected);
        _isChangingRows = false;
        ShowSpeaker();
        OnPropertyChanged(nameof(Summary));
    }
}
