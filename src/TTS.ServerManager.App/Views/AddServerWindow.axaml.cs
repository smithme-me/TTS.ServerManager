using Avalonia.Controls;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.App.Views;

internal sealed partial class AddServerWindow : Window
{
    public AddServerWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
        Opened += (_, _) => NameBox.Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is AddServerViewModel dialog)
        {
            dialog.RequestClose += (_, _) => Close();
        }
    }
}
