namespace TTS.ServerManager.Platform.Tests;

public sealed class FileErrorLogTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    private readonly FixedTime _time = new() { Now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero) };

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void Each_day_has_a_file_with_all_its_errors()
    {
        var log = new FileErrorLog(_directory, _time);

        log.Write("First", new InvalidOperationException("one"));
        log.Write("Second", new InvalidOperationException("two"));
        _time.Now = _time.Now.AddDays(1);
        log.Write("Third", new InvalidOperationException("three"));

        string firstDay = File.ReadAllText(Path.Combine(_directory, "260102.log"));
        Assert.Contains("03:04:05 First", firstDay, StringComparison.Ordinal);
        Assert.Contains("two", firstDay, StringComparison.Ordinal);
        Assert.DoesNotContain("three", firstDay, StringComparison.Ordinal);
        Assert.True(File.Exists(Path.Combine(_directory, "260103.log")));
    }

    [Fact]
    public void A_log_that_cannot_be_written_is_dropped()
    {
        Directory.CreateDirectory(_directory);
        string file = Path.Combine(_directory, "file");
        File.WriteAllText(file, "not a folder");

        new FileErrorLog(file, _time).Write("Test", new InvalidOperationException("boom"));

        Assert.Equal("not a folder", File.ReadAllText(file));
    }

    private sealed class FixedTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; }

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
