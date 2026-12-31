using Avalonia.Controls;
using Avalonia.Platform;
using CommunityToolkit.Mvvm.Input;
using TTS.ServerManager.ViewModels;

namespace TTS.ServerManager.App;

/// <summary>The icon beside the clock, which is there while the app runs.</summary>
internal static class Tray
{
    public static TrayIcon Create(Window window, MainViewModel main, Action exit)
    {
        var state = new NativeMenuItem(main.Servers.Summary) { IsEnabled = false };
        var open = new NativeMenuItem("Open TTS Server Manager") { Command = new RelayCommand(() => Open(window)) };
        var end = new NativeMenuItem("Exit") { Command = new RelayCommand(exit) };

        var icon = new TrayIcon
        {
            Icon = new WindowIcon(AssetLoader.Open(new Uri("avares://TTS.ServerManager/Assets/app-icon.ico"))),
            ToolTipText = TextOf(main),
            Menu = [state, new NativeMenuItemSeparator(), open, new NativeMenuItemSeparator(), end],
        };

        main.Servers.PropertyChanged += (_, e) =>
        {
            if (e.PropertyName == nameof(main.Servers.Summary))
            {
                state.Header = main.Servers.Summary;
                icon.ToolTipText = TextOf(main);
            }
        };

        icon.Clicked += (_, _) => Open(window);
        return icon;
    }

    private static string TextOf(MainViewModel main) => "TTS Server Manager\n" + main.Servers.Summary;

    public static void Open(Window window)
    {
        window.Show();
        if (window.WindowState == WindowState.Minimized)
        {
            window.WindowState = WindowState.Normal;
        }

        window.Activate();
    }
}
