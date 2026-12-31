using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.ViewModels.Interfaces;

/// <summary>Windows and OS services that the view models ask for; the App project implements it.</summary>
public interface IDialogs
{
    Task<bool> ConfirmAsync(string title, string message, string confirmText);

    /// <summary>Ends when the dialog closes; the view model then has the result.</summary>
    Task ShowAsync(AddServerViewModel dialog);

    /// <summary>As the other dialog. It also starts the check of the install methods.</summary>
    Task ShowAsync(ServerSetupViewModel dialog);

    /// <summary>Ends when the dialog closes, which also stops an install that runs.</summary>
    Task ShowAsync(InstallViewModel dialog);

    /// <summary>Each change in the dialog is saved at once, so there is no answer.</summary>
    Task ShowSettingsAsync(SettingsViewModel settings);

    /// <summary>Null when the user chooses none.</summary>
    /// <param name="title">Of the dialog.</param>
    /// <param name="extensions">The types of the files, without a dot.</param>
    Task<string?> PickFileAsync(string title, IReadOnlyList<string> extensions);

    /// <summary>Asks before the user replaces a file. Null when the user chooses none.</summary>
    Task<string?> PickSaveFileAsync(string title, string name);

    void Copy(string text);

    void OpenFolder(string path);
}
