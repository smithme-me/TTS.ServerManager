using System.Text;

namespace TTS.ServerManager.Platform.Windows.Tests;

public sealed class WindowsPlatformTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    private string SecretFile => Path.Combine(_directory, "token.secret");

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public void A_secret_reads_back_as_written()
    {
        byte[] data = "a-secret-value"u8.ToArray();

        new DpapiSecretStore(_directory).Write("token", data);

        Assert.Equal(data, new DpapiSecretStore(_directory).Read("token"));
    }

    [Fact]
    public void The_secret_file_is_encrypted()
    {
        new DpapiSecretStore(_directory).Write("token", "a-secret-value"u8.ToArray());

        Assert.DoesNotContain("a-secret-value", Encoding.UTF8.GetString(File.ReadAllBytes(SecretFile)), StringComparison.Ordinal);
    }

    [Fact]
    public void A_missing_or_damaged_secret_reads_as_none()
    {
        var store = new DpapiSecretStore(_directory);
        Assert.Null(store.Read("token"));

        Directory.CreateDirectory(_directory);
        File.WriteAllBytes(SecretFile, [1, 2, 3]);

        Assert.Null(store.Read("token"));
    }

    [Fact]
    public void Delete_removes_the_file()
    {
        var store = new DpapiSecretStore(_directory);
        store.Write("token", [1, 2, 3]);

        store.Delete("token");

        Assert.False(File.Exists(SecretFile));
        Assert.Null(store.Read("token"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..")]
    [InlineData("../other")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("C:token")]
    [InlineData("token.txt")]
    [InlineData("t\u00f6ken")]
    public void A_name_that_could_leave_the_folder_is_refused(string name)
    {
        var store = new DpapiSecretStore(_directory);

        Assert.Throws<ArgumentException>(() => store.Write(name, [1]));
        Assert.Throws<ArgumentException>(() => store.Read(name));
        Assert.Throws<ArgumentException>(() => store.Delete(name));
    }

    [Fact]
    public void The_platform_keeps_secrets_in_the_data_folder_and_errors_in_the_logs_folder()
    {
        IPlatform platform = PlatformProvider.Create(new PlatformPaths(_directory, Path.Combine(_directory, "Logs")));

        platform.Secrets.Write("token", [1, 2]);
        platform.ErrorLog.Write("Test", new InvalidOperationException("boom"));

        Assert.True(File.Exists(Path.Combine(_directory, "Secrets", "token.secret")));
        Assert.Equal([1, 2], platform.Secrets.Read("token"));
        platform.Secrets.Delete("token");
        Assert.Null(platform.Secrets.Read("token"));

        string log = Assert.Single(Directory.GetFiles(Path.Combine(_directory, "Logs")));
        Assert.Contains("boom", File.ReadAllText(log), StringComparison.Ordinal);
    }
}
