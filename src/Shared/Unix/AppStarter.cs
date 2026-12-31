using System.Diagnostics;

namespace TTS.ServerManager.Platform;

internal static class AppStarter
{
    // The app would keep the output of this program open, and a caller that reads it would wait.
    private const string Script = "nohup \"$0\" \"$1\" > /dev/null 2>&1 < /dev/null &";

    public static bool Start()
    {
        string path = Path.Combine(AppContext.BaseDirectory, AppProcess.Name);
        if (!File.Exists(path))
        {
            return false;
        }

        using var process = Process.Start(new ProcessStartInfo("/bin/sh", ["-c", Script, path, AppProcess.TrayOption]));
        return true;
    }
}
