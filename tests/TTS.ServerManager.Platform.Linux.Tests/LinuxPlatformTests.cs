namespace TTS.ServerManager.Platform.Linux.Tests;

public sealed class LinuxPlatformTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    private PlatformPaths Paths => new(_directory, Path.Combine(_directory, "Logs"));

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void A_secret_stays_in_memory_for_this_run_only()
    {
        IPlatform platform = PlatformProvider.Create(Paths);

        platform.Secrets.Write("token", [1, 2]);

        Assert.Equal([1, 2], platform.Secrets.Read("token"));
        Assert.Null(PlatformProvider.Create(Paths).Secrets.Read("token"));
        Assert.False(Directory.Exists(_directory));
    }

    [Fact]
    public void An_error_goes_to_the_logs_folder()
    {
        PlatformProvider.Create(Paths).ErrorLog.Write("Test", new InvalidOperationException("boom"));

        string log = Assert.Single(Directory.GetFiles(Paths.LogsDirectory));
        Assert.Contains("boom", File.ReadAllText(log), StringComparison.Ordinal);
    }

    [Fact]
    public void The_window_stays_solid() => Assert.False(PlatformProvider.Create(Paths).TransparencyEffects);

    [Fact]
    public void The_methods_of_Linux_are_Docker_and_then_this_computer() =>
        Assert.Equal([InstallMethod.Docker, InstallMethod.Direct], Assert.IsType<ServerHosts>(PlatformProvider.Create(Paths).Hosts).Methods);
}
