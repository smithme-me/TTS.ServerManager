namespace TTS.ServerManager.Platform;

/// <summary>Plays one WAV file at a time, without a wait for its end.</summary>
public interface ISoundPlayer
{
    /// <summary>Stops the last sound first.</summary>
    void Play(string wavFile);

    void StopSound();
}
