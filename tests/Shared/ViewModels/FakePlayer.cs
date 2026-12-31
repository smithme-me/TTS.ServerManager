using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Tests;

internal sealed class FakePlayer : ISoundPlayer
{
    /// <summary>The sound that plays; null for silence.</summary>
    public string? Playing { get; private set; }

    public void Play(string wavFile) => Playing = wavFile;

    public void StopSound() => Playing = null;
}
