using TTS.ServerManager.Data.Servers;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.Data.Tests;

public sealed class FileServerStoreTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "TTS.ServerManager.Tests", Guid.NewGuid().ToString("N"));

    private string ServersFile => Path.Combine(_directory, "servers.json");

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    [Fact]
    public async Task Without_a_file_there_are_no_servers() => Assert.Empty(await new FileServerStore(ServersFile).GetServersAsync(Token));

    [Fact]
    public async Task Saved_servers_load_again_in_their_order()
    {
        ManagedServer[] servers =
        [
            new("Bücher \"1\"", "http://127.0.0.1:8880", InstallMethod.Wsl) { Model = "Qwen/Base", MemoryPercent = 45 },
            new("Old", "https://tts.example", Install: null),
        ];

        await new FileServerStore(ServersFile).SaveServersAsync(servers, Token);

        Assert.Equal(servers, await new FileServerStore(ServersFile).GetServersAsync(Token));
        Assert.Contains("\"install\": \"Wsl\"", await File.ReadAllTextAsync(ServersFile, Token), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("{}")]
    [InlineData("[]")]
    [InlineData("{ \"servers\": null }")]
    [InlineData("{ \"servers\": [null] }")]
    [InlineData("{ \"servers\": [{ \"name\": null, \"address\": \"http://a\" }] }")]
    [InlineData("{ \"servers\": [{ \"name\": \"a\" }] }")]
    [InlineData("{ \"servers\": [{ \"name\": \"a\", \"address\": \"\", \"install\": null }] }")]
    [InlineData("{ \"servers\": [{ \"name\": \"a\", \"address\": \"file:///c:/a\", \"install\": null }] }")]
    [InlineData("{ \"servers\": [{ \"name\": \"a\", \"address\": \"http://a\", \"install\": \"Wsl\", \"memoryPercent\": \"half\" }] }")]
    [InlineData("{ \"servers\": [{ \"name\": \"a\", \"address\": \"http://a\", \"install\": \"NoSuchMethod\" }] }")]
    public async Task A_damaged_file_is_an_error_that_names_the_file(string json)
    {
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(ServersFile, json, Token);

        DataException error = await Assert.ThrowsAsync<DataException>(() => new FileServerStore(ServersFile).GetServersAsync(Token));

        Assert.Contains(ServersFile, error.Message, StringComparison.Ordinal);
        Assert.Equal(json, await File.ReadAllTextAsync(ServersFile, Token));
    }

    [Fact]
    public async Task A_list_from_before_the_models_still_loads()
    {
        Directory.CreateDirectory(_directory);
        const string Old = """{ "servers": [{ "name": "a", "address": "http://127.0.0.1:8880", "install": "Wsl" }] }""";
        await File.WriteAllTextAsync(ServersFile, Old, Token);

        ManagedServer server = Assert.Single(await new FileServerStore(ServersFile).GetServersAsync(Token));

        Assert.Null(server.Model);
        Assert.Null(server.MemoryPercent);
    }

    [Fact]
    public async Task A_list_that_cannot_be_saved_says_why()
    {
        Directory.CreateDirectory(ServersFile);

        await Assert.ThrowsAsync<DataException>(() => new FileServerStore(ServersFile).SaveServersAsync([], Token));
    }
}
