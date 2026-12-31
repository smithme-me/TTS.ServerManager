using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("linux")]

namespace TTS.ServerManager.Platform.Linux;

/// <summary>The secrets are kept for this run only.</summary>
public sealed class LinuxPlatform(PlatformPaths paths) : IPlatform
{
    public ISecretStore Secrets { get; } = new MemorySecretStore();

    public IErrorLog ErrorLog { get; } = new FileErrorLog(paths.LogsDirectory, TimeProvider.System);

    // The install script stops its process group. Without setsid, that would be the group of this app.
    public IServerHosts Hosts { get; } = new ServerHosts(new DockerHost(), new HomeHost(InstallMethod.Direct, "setsid", "--wait", "bash", "-s"));

    public IAppProcess App { get; } = new AppProcess(paths.DataDirectory, AppStarter.Start);

    public ISoundPlayer Player { get; } = new CommandPlayer("aplay");

    /// <summary>Few Linux desktops blur a see-through window, so the window stays solid.</summary>
    public bool TransparencyEffects => false;
}
