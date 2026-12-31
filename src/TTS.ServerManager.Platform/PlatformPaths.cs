namespace TTS.ServerManager.Platform;

/// <summary>The app's folders, which the platform keeps its files in.</summary>
public sealed record PlatformPaths(string DataDirectory, string LogsDirectory);
