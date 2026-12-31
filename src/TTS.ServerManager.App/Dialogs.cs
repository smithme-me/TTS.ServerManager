using Avalonia.Controls;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using TTS.ServerManager.App.Views;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels;
using TTS.ServerManager.ViewModels.Interfaces;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.App;

internal sealed class Dialogs(Window owner, IErrorLog log) : IDialogs
{
    public Task<bool> ConfirmAsync(string title, string message, string confirmText) =>
        new ConfirmWindow(title, message, confirmText).ShowDialog<bool>(owner);

    public Task ShowAsync(AddServerViewModel dialog) => new AddServerWindow { DataContext = dialog }.ShowDialog(owner);

    public Task ShowAsync(ServerSetupViewModel dialog) => new ServerSetupWindow { DataContext = dialog }.ShowDialog(owner);

    public Task ShowAsync(InstallViewModel dialog) => new InstallWindow { DataContext = dialog }.ShowDialog(owner);

    public Task ShowSettingsAsync(SettingsViewModel settings) => new SettingsWindow { DataContext = settings }.ShowDialog(owner);

    public async Task<string?> PickFileAsync(string title, IReadOnlyList<string> extensions)
    {
        IReadOnlyList<IStorageFile> files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            FileTypeFilter = [new FilePickerFileType("Sound") { Patterns = [.. extensions.Select(e => "*." + e)] }],
        });

        return files.Count == 0 ? null : files[0].TryGetLocalPath();
    }

    public async Task<string?> PickSaveFileAsync(string title, string name)
    {
        IStorageFile? file = await owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            SuggestedFileName = name,
            DefaultExtension = Path.GetExtension(name).TrimStart('.'),
            ShowOverwritePrompt = true,
        });

        return file?.TryGetLocalPath();
    }

    public void Copy(string text)
    {
        if (owner.Clipboard is { } clipboard)
        {
            EventTask.FireAndForget(clipboard.SetTextAsync(text), ex => log.Write("Copy", ex));
        }
    }

    public void OpenFolder(string path)
    {
        Directory.CreateDirectory(path);
        EventTask.FireAndForget(owner.Launcher.LaunchDirectoryInfoAsync(new DirectoryInfo(path)), ex => log.Write("Open " + path, ex));
    }
}
