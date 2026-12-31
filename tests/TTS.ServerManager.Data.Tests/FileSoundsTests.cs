using TTS.ServerManager.Data.Sounds;

namespace TTS.ServerManager.Data.Tests;

public sealed class FileSoundsTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    public FileSoundsTests() => Directory.CreateDirectory(_directory);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose() => Directory.Delete(_directory, recursive: true);

    [Fact]
    public async Task The_first_speech_of_a_run_replaces_that_of_the_last_run()
    {
        string old = Path.Combine(_directory, "0007.wav");
        string other = Path.Combine(_directory, "notes.txt");
        await File.WriteAllTextAsync(old, "old", Token);
        await File.WriteAllTextAsync(other, "mine", Token);
        var sounds = new FileSounds(_directory);
        Assert.True(File.Exists(old));

        string first = await sounds.KeepAsync([1], Token);
        string second = await sounds.KeepAsync([2], Token);
        await sounds.CopyAsync(second, old, Token);

        Assert.True(File.Exists(other));
        Assert.Equal([1], await File.ReadAllBytesAsync(first, Token));
        Assert.Equal([2], await File.ReadAllBytesAsync(old, Token));
        sounds.Delete(first);
        Assert.False(File.Exists(first));
        Assert.True(File.Exists(second));
    }

    [Fact]
    public async Task A_sample_goes_out_with_its_type()
    {
        string sample = Path.Combine(_directory, "Me.MP3");
        await File.WriteAllBytesAsync(sample, [1, 2, 3], Token);

        Assert.Equal("data:audio/mpeg;base64,AQID", await new FileSounds(_directory).ReadSampleAsync(sample, Token));
    }

    [Fact]
    public async Task A_sample_that_is_not_possible_says_why()
    {
        var sounds = new FileSounds(_directory);
        string large = Path.Combine(_directory, "large.wav");
        await using (FileStream file = File.Create(large))
        {
            file.SetLength((20 * 1024 * 1024) + 1);
        }

        DataException type = await Assert.ThrowsAsync<DataException>(() => sounds.ReadSampleAsync("a.txt", Token));
        DataException missing = await Assert.ThrowsAsync<DataException>(() => sounds.ReadSampleAsync(Path.Combine(_directory, "no.wav"), Token));
        DataException size = await Assert.ThrowsAsync<DataException>(() => sounds.ReadSampleAsync(large, Token));

        Assert.Contains("WAV, MP3", type.Message, StringComparison.Ordinal);
        Assert.Contains("no.wav", missing.Message, StringComparison.Ordinal);
        Assert.Contains("20 MB", size.Message, StringComparison.Ordinal);
    }
}
