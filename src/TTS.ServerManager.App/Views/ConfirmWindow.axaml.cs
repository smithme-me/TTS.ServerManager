using Avalonia.Controls;
using Avalonia.Interactivity;

namespace TTS.ServerManager.App.Views;

/// <summary>A yes or no question; the result of <c>ShowDialog&lt;bool&gt;</c> is the answer.</summary>
internal sealed partial class ConfirmWindow : Window
{
    public ConfirmWindow()
        : this("", "", "OK")
    {
    }

    public ConfirmWindow(string title, string message, string confirmText)
    {
        InitializeComponent();
        Title = title;
        MessageText.Text = message;
        ConfirmButton.Content = confirmText;
        WindowTheming.Apply(this);
    }

    private void OnConfirm(object? sender, RoutedEventArgs e) => Close(true);

    private void OnCancel(object? sender, RoutedEventArgs e) => Close(false);
}
