using System.ComponentModel;
using System.Diagnostics;

namespace TTS.ServerManager.Platform.Windows;

internal static class AppStarter
{
    public static bool Start()
    {
        string path = Path.Combine(AppContext.BaseDirectory, AppProcess.Name + ".exe");
        if (!File.Exists(path))
        {
            return false;
        }

        // Through the shell, or the app would keep the output of this program open, and a caller that reads it would wait.
        var start = new ProcessStartInfo(path, [AppProcess.TrayOption]) { UseShellExecute = true, WorkingDirectory = AppContext.BaseDirectory };
        try
        {
            using var process = Process.Start(start);
            return true;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
