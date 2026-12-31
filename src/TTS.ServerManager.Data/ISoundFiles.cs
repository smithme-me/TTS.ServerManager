namespace TTS.ServerManager.Data;

/// <summary>The sound files: the voice samples of the user, and the speech that the servers make.</summary>
public interface ISoundFiles
{
    /// <summary>A voice sample as a data URL, for <see cref="SpeechOrder.Sample"/>.</summary>
    /// <exception cref="DataException">The file cannot be read, is too large, or has a format that the servers do not know.</exception>
    Task<string> ReadSampleAsync(string path, CancellationToken cancellationToken);

    /// <summary>Keeps speech until the app makes the first one of its next run.</summary>
    /// <returns>The path, for the sound player.</returns>
    /// <exception cref="DataException">The file cannot be saved.</exception>
    Task<string> KeepAsync(byte[] wav, CancellationToken cancellationToken);

    /// <summary>Replaces a file with the same name: the file dialog already asked.</summary>
    /// <exception cref="DataException">The file cannot be saved.</exception>
    Task CopyAsync(string path, string target, CancellationToken cancellationToken);

    /// <summary>Deletes speech that <see cref="KeepAsync"/> kept.</summary>
    /// <exception cref="DataException">The file cannot be deleted.</exception>
    void Delete(string path);
}
