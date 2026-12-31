namespace TTS.ServerManager.Core.Settings;

/// <summary>The per-user folders of the app.</summary>
public static class AppPaths
{
    public static string DataDirectory { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TTS.ServerManager");

    public static string SettingsFile { get; } = Path.Combine(DataDirectory, "settings.json");

    public static string ServersFile { get; } = Path.Combine(DataDirectory, "servers.json");

    /// <summary>The speech of the last run.</summary>
    public static string SoundsDirectory { get; } = Path.Combine(DataDirectory, "Sounds");

    public static string LogsDirectory { get; } = Path.Combine(DataDirectory, "Logs");
}
