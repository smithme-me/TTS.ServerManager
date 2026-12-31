namespace TTS.ServerManager.Platform;

/// <summary>What the command, or a second start of the app, asks the app that runs.</summary>
public enum AppMessage
{
    /// <summary>Only asks if the app is there.</summary>
    Ping = 1,

    /// <summary>Show the main window.</summary>
    Show,

    /// <summary>Another program started or stopped a server.</summary>
    Refresh,

    /// <summary>End, if the user does not have the window open.</summary>
    Exit,
}
