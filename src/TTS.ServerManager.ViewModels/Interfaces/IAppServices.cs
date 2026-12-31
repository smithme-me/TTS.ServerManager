using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Core.Settings;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Interfaces;

/// <summary>What the view models use from Core, Data and the platform; tests give them fakes.</summary>
public interface IAppServices
{
    IPlatform Platform { get; }

    PlatformPaths Paths { get; }

    SettingsStore Settings { get; }

    DataClients Data { get; }

    ServerControl Control { get; }
}
