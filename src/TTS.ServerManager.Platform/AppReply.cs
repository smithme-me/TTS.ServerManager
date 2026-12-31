namespace TTS.ServerManager.Platform;

public enum AppReply
{
    /// <summary>The app does not run.</summary>
    None,
    Done,

    /// <summary>The app runs, and does not do it now.</summary>
    Refused,
}
