namespace TTS.ServerManager.Platform;

/// <summary>How the app can run a new server. The server list keeps the names, so a rename loses the choice.</summary>
public enum InstallMethod
{
    Docker,
    Wsl,
    Direct,
}
