using System.Runtime.Versioning;

[assembly: SupportedOSPlatform("macos")]

namespace TTS.ServerManager.Platform.Mac;

/// <summary>The secrets are kept for this run only.</summary>
public sealed class MacPlatform(PlatformPaths paths) : IPlatform
{
    public ISecretStore Secrets { get; } = new MemorySecretStore();

    public IErrorLog ErrorLog { get; } = new FileErrorLog(paths.LogsDirectory, TimeProvider.System);

    /// <summary>None: the server needs an NVIDIA graphics card.</summary>
    public IServerHosts Hosts { get; } = new ServerHosts();

    public IAppProcess App { get; } = new AppProcess(paths.DataDirectory, AppStarter.Start);

    public ISoundPlayer Player { get; } = new CommandPlayer("afplay");

    /// <summary>macOS blurs a see-through window, and turns the blur off itself when the user asks for less transparency.</summary>
    public bool TransparencyEffects => true;
}
