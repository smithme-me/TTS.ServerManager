using TTS.ServerManager.ViewModels.Interfaces;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.ViewModels.Tests;

internal sealed class FakeDialogs : IDialogs
{
    public bool Confirm { get; set; } = true;

    public List<string> Confirmations { get; } = [];

    public List<string> Copied { get; } = [];

    public List<string> Folders { get; } = [];

    /// <summary>What the settings dialog showed; null while nobody opened it.</summary>
    public SettingsViewModel? Settings { get; private set; }

    /// <summary>What the user does in the dialog for an existing server; by default, nothing.</summary>
    public Action<AddServerViewModel> OnAdd { get; set; } = _ => { };

    /// <summary>What the user does in the dialog for a server that the app runs, after the check of the install methods.</summary>
    public Action<ServerSetupViewModel> OnSetUp { get; set; } = _ => { };

    /// <summary>What the user does in the install dialog; by default, nothing.</summary>
    public Func<InstallViewModel, Task> OnInstallAsync { get; set; } = _ => Task.CompletedTask;

    public Task<bool> ConfirmAsync(string title, string message, string confirmText)
    {
        Confirmations.Add(message);
        return Task.FromResult(Confirm);
    }

    public Task ShowAsync(AddServerViewModel dialog)
    {
        OnAdd(dialog);
        return Task.CompletedTask;
    }

    public async Task ShowAsync(ServerSetupViewModel dialog)
    {
        await dialog.CheckCommand.ExecuteAsync(null);
        OnSetUp(dialog);
    }

    public Task ShowAsync(InstallViewModel dialog) => OnInstallAsync(dialog);

    public Task ShowSettingsAsync(SettingsViewModel settings)
    {
        Settings = settings;
        return Task.CompletedTask;
    }

    /// <summary>The file that the user chooses in each file dialog.</summary>
    public string? File { get; set; }

    public Task<string?> PickFileAsync(string title, IReadOnlyList<string> extensions) => Task.FromResult(File);

    public Task<string?> PickSaveFileAsync(string title, string name) => Task.FromResult(File);

    public void Copy(string text) => Copied.Add(text);

    public void OpenFolder(string path) => Folders.Add(path);
}
