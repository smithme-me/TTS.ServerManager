using System.Globalization;
using TTS.ServerManager.Data;

namespace TTS.ServerManager.Tests;

internal sealed class FakeSounds : ISoundFiles
{
    public List<byte[]> Kept { get; } = [];

    /// <summary>The copies, as the old path and the new one.</summary>
    public List<(string Path, string Target)> Copies { get; } = [];

    public Task<string> ReadSampleAsync(string path, CancellationToken cancellationToken) => Task.FromResult("data:" + path);

    public Task<string> KeepAsync(byte[] wav, CancellationToken cancellationToken)
    {
        Kept.Add(wav);
        return Task.FromResult(Kept.Count.ToString(CultureInfo.InvariantCulture) + ".wav");
    }

    public List<string> Deleted { get; } = [];

    public void Delete(string path) => Deleted.Add(path);

    public Task CopyAsync(string path, string target, CancellationToken cancellationToken)
    {
        Copies.Add((path, target));
        return Task.CompletedTask;
    }
}
