namespace TTS.ServerManager.Platform;

public enum InstallState
{
    Ready,

    /// <summary>It is installed, but it does not answer.</summary>
    Stopped,
    Missing,
}
