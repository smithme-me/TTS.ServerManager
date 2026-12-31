namespace TTS.ServerManager.ViewModels;

/// <summary>Tells a slow result that a newer request has started, so that the result is dropped. For the UI thread only.</summary>
internal sealed class LatestRequest
{
    private int _version;

    /// <summary>Starts a request; the function is true while no newer request has started.</summary>
    public Func<bool> Start()
    {
        int version = ++_version;
        return () => version == _version;
    }
}
