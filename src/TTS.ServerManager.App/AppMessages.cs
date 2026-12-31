using Avalonia.Controls;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels;

namespace TTS.ServerManager.App;

/// <summary>What the app does for the command, and for a second start of the app.</summary>
internal static class AppMessages
{
    public static AppReply Answer(AppMessage message, Window window, MainViewModel main)
    {
        switch (message)
        {
            case AppMessage.Ping:
                return AppReply.Done;
            case AppMessage.Show:
                Tray.Open(window);
                return AppReply.Done;
            case AppMessage.Refresh:
                main.RefreshCommand.Execute(null);
                return AppReply.Done;
            case AppMessage.Exit when !window.IsVisible:
                return AppReply.Done;
            default:
                return AppReply.Refused;
        }
    }
}
