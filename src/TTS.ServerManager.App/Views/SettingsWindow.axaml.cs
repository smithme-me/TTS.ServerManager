using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TTS.ServerManager.App.Views;

/// <summary>The settings, with a tab for each group. A change applies at once, so the only button closes the window.</summary>
internal sealed partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
    }

    private void OnClose(object? sender, RoutedEventArgs e) => Close();
}
