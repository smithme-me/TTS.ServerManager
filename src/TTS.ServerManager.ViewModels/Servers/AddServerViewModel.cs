using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>The dialog that adds a server that the user already has.</summary>
public sealed partial class AddServerViewModel : ObservableObject
{
    private readonly IReadOnlyList<ManagedServer> _servers;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(NameError))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _name = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddressError))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmCommand))]
    private string _address = "";

    internal AddServerViewModel(IReadOnlyList<ManagedServer> servers) => _servers = servers;

    public event EventHandler? RequestClose;

    /// <summary>Null while the box is empty: the user did nothing wrong yet.</summary>
    public string? NameError => Name.Length == 0 ? null : ServerRules.NameProblem(Name, _servers);

    /// <summary>As <see cref="NameError"/>.</summary>
    public string? AddressError => Address.Length == 0 ? null : ServerRules.AddressProblem(Address, _servers);

    /// <summary>Null until the user confirms.</summary>
    internal ManagedServer? Result { get; private set; }

    private bool CanConfirm() => ServerRules.NameProblem(Name, _servers) is null && ServerRules.AddressProblem(Address, _servers) is null;

    [RelayCommand(CanExecute = nameof(CanConfirm))]
    private void Confirm()
    {
        if (ServerRules.NormalizeAddress(Address) is { } address)
        {
            Result = new ManagedServer(Name.Trim(), address, Install: null);
            RequestClose?.Invoke(this, EventArgs.Empty);
        }
    }

    [RelayCommand]
    private void Cancel() => RequestClose?.Invoke(this, EventArgs.Empty);
}
