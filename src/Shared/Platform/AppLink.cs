using System.Diagnostics;

namespace TTS.ServerManager.Platform;

/// <summary>Ends a process with this app. Without it, a download would continue after the app ends.</summary>
internal sealed class AppLink : IDisposable
{
    private readonly EventHandler _onExit;

    public AppLink(Process process)
    {
        _onExit = (_, _) => process.Kill(entireProcessTree: true);
        AppDomain.CurrentDomain.ProcessExit += _onExit;
    }

    public void Dispose() => AppDomain.CurrentDomain.ProcessExit -= _onExit;
}
