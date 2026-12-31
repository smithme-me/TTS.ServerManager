using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Core.Settings;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels.Interfaces;

namespace TTS.ServerManager.ViewModels;

/// <summary>The composition root: the one place that creates the services of the app.</summary>
public sealed class AppServices : IAppServices
{
    public AppServices(IPlatform platform)
    {
        Platform = platform;
        Control = new ServerControl(Data.Speech, platform.Hosts, TimeProvider.System, () => Task.CompletedTask);
    }

    /// <summary>The folders for <c>PlatformProvider.Create</c>, so the App project needs no Core type.</summary>
    public static PlatformPaths DefaultPaths { get; } = new(AppPaths.DataDirectory, AppPaths.LogsDirectory);

    public IPlatform Platform { get; }

    public PlatformPaths Paths => DefaultPaths;

    public SettingsStore Settings { get; } = new(AppPaths.SettingsFile);

    public DataClients Data { get; } = DataClients.Create(AppPaths.ServersFile, AppPaths.SoundsDirectory);

    public ServerControl Control { get; }
}
