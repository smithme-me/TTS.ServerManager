using TTS.ServerManager.Platform.Windows;

namespace TTS.ServerManager.Platform;

/// <summary>Startup entry point. Every platform project defines this type; a build references exactly one of them.</summary>
public static class PlatformProvider
{
    public static IPlatform Create(PlatformPaths paths) => new WindowsPlatform(paths);
}
