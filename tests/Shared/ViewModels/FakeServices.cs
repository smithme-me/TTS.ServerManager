using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Core.Settings;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;
using TTS.ServerManager.ViewModels.Interfaces;

namespace TTS.ServerManager.ViewModels.Tests;

/// <summary>The services over fakes, with the settings in a folder of their own that <see cref="Dispose"/> deletes.</summary>
internal sealed class FakeServices : IAppServices, IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    public FakeServices()
    {
        Settings = new SettingsStore(Path.Combine(_directory, "settings.json"));
        Paths = new PlatformPaths(_directory, Path.Combine(_directory, "Logs"));
        Data = new DataClients(Store, Platform.Speech, new FakeSounds());
        Control = new ServerControl(Platform.Speech, Platform.Hosts, Time, () => Task.CompletedTask);
    }

    public FakeServerStore Store { get; } = new();

    public FakePlatform Platform { get; } = new();

    IPlatform IAppServices.Platform => Platform;

    public PlatformPaths Paths { get; }

    public SettingsStore Settings { get; }

    public DataClients Data { get; }

    public InstantTime Time { get; } = new();

    public ServerControl Control { get; }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
