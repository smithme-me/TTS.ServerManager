using Avalonia.Controls;
using TTS.ServerManager.ViewModels;

namespace TTS.ServerManager.App.Views;

/// <summary>Window work that has no view model: the close button leaves the app in the tray.</summary>
internal sealed partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        // Exit in the tray menu and the end of the OS session have other reasons, and must close the window.
        if (e.CloseReason == WindowCloseReason.WindowClosing && DataContext is MainViewModel { Settings.RunsInTray: true })
        {
            e.Cancel = true;
            Hide();
        }

        base.OnClosing(e);
    }
}
