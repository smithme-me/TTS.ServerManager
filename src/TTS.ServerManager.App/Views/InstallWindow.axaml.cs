using Avalonia.Controls;
using Avalonia.Interactivity;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.App.Views;

/// <summary>The log stays at its last line, and the close button also stops the install.</summary>
internal sealed partial class InstallWindow : Window
{
    public InstallWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
        LogText.SizeChanged += (_, _) => LogScroll.ScrollToEnd();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        base.OnClosing(e);
        (DataContext as InstallViewModel)?.InstallCancelCommand.Execute(null);
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
