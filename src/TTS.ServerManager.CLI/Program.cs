using System.Text;
using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Core.Settings;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.CLI;

internal static class Program
{
    public static Task<int> Main(string[] args)
    {
        Console.OutputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        IPlatform platform = PlatformProvider.Create(new PlatformPaths(AppPaths.DataDirectory, AppPaths.LogsDirectory));
        var data = DataClients.Create(AppPaths.ServersFile, AppPaths.SoundsDirectory);
        var tray = new TrayApp(platform.App, TimeProvider.System);
        var control = new ServerControl(data.Speech, platform.Hosts, TimeProvider.System, tray.RefreshAsync);
        return new ServerTool(data.Servers, control, tray, Console.Out, Console.Error).RunAsync(args, CancellationToken.None);
    }
}
