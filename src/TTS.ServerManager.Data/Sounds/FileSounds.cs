using System.Globalization;

namespace TTS.ServerManager.Data.Sounds;

internal sealed class FileSounds(string directory) : ISoundFiles
{
    /// <summary>A sample of 30 seconds is enough, also without compression.</summary>
    private const long LargestSample = 20 * 1024 * 1024;

    private int _count;

    public Task<string> ReadSampleAsync(string path, CancellationToken cancellationToken) => TryAsync("read", path, async () =>
    {
        string type = Path.GetExtension(path).ToUpperInvariant() switch
        {
            ".WAV" => "audio/wav",
            ".MP3" => "audio/mpeg",
            ".FLAC" => "audio/flac",
            ".OGG" => "audio/ogg",
            _ => throw new DataException("Use a sample in the format WAV, MP3, FLAC or OGG.", innerException: null),
        };

        if (new FileInfo(path).Length > LargestSample)
        {
            throw new DataException("The sample is larger than 20 MB. A sample of 5 to 30 seconds is enough.", innerException: null);
        }

        return $"data:{type};base64,{Convert.ToBase64String(await File.ReadAllBytesAsync(path, cancellationToken))}";
    });

    public Task<string> KeepAsync(byte[] wav, CancellationToken cancellationToken)
    {
        string path = Path.Combine(directory, _count.ToString("0000", CultureInfo.InvariantCulture) + ".wav");
        return TryAsync("save", path, async () =>
        {
            // Not when the app starts: the command also creates this class, and must not delete the files of the app.
            if (_count == 0)
            {
                Clear();
            }

            await File.WriteAllBytesAsync(path, wav, cancellationToken);
            _count++;
            return path;
        });
    }

    public Task CopyAsync(string path, string target, CancellationToken cancellationToken) => TryAsync("save", target, async () =>
    {
        await File.WriteAllBytesAsync(target, await File.ReadAllBytesAsync(path, cancellationToken), cancellationToken);
        return target;
    });

    public void Delete(string path)
    {
        try
        {
            File.Delete(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Problem("delete", path, ex);
        }
    }

    private void Clear()
    {
        Directory.CreateDirectory(directory);
        foreach (string old in Directory.EnumerateFiles(directory, "*.wav"))
        {
            File.Delete(old);
        }
    }

    private static async Task<string> TryAsync(string what, string path, Func<Task<string>> work)
    {
        try
        {
            return await work();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            throw Problem(what, path, ex);
        }
    }

    private static DataException Problem(string what, string path, Exception ex) => new($"The app cannot {what} {path}: {ex.Message}", ex);
}
