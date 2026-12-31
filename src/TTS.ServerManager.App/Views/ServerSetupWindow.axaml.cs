using Avalonia.Controls;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.App.Views;

internal sealed partial class ServerSetupWindow : Window
{
    public ServerSetupWindow()
    {
        InitializeComponent();
        WindowTheming.Apply(this);
        Opened += (_, _) => NameBox.Focus();
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is ServerSetupViewModel dialog)
        {
            dialog.RequestClose += (_, _) => Close();
            Opened += (_, _) => dialog.CheckCommand.Execute(null);
        }
    }
}
