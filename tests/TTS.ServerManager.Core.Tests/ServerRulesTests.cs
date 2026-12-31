using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Tests;

namespace TTS.ServerManager.Core.Tests;

public sealed class ServerRulesTests
{
    private readonly FakeServerStore _store = new() { Servers = { new ManagedServer("Books", "http://127.0.0.1:8880", Install: null) } };

    [Theory]
    [InlineData("http://127.0.0.1:8880", "http://127.0.0.1:8880")]
    [InlineData(" 127.0.0.1:8880/ ", "http://127.0.0.1:8880")]
    [InlineData("localhost:8880", "http://localhost:8880")]
    [InlineData("HTTPS://TTS.Example/speech/", "https://tts.example/speech")]
    [InlineData("http://[::1]:8880", "http://[::1]:8880")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData("two words", null)]
    [InlineData("http://", null)]
    [InlineData("http://a:99999", null)]
    [InlineData("ftp://a", null)]
    [InlineData("file:///etc/passwd", null)]
    [InlineData("javascript://a", null)]
    [InlineData("http://user:secret@a", null)]
    [InlineData("http://a?key=secret", null)]
    [InlineData("http://a#part", null)]
    public void An_address_is_the_plain_address_of_a_web_server(string typed, string? expected) =>
        Assert.Equal(expected, ServerRules.NormalizeAddress(typed));

    [Theory]
    [InlineData("Voices", true)]
    [InlineData(" books ", false)]
    [InlineData("  ", false)]
    public void A_name_is_not_empty_and_not_in_the_list(string name, bool isGood) =>
        Assert.Equal(isGood, ServerRules.NameProblem(name, _store.Servers) is null);

    [Theory]
    [InlineData("127.0.0.1:8880/", false)]
    [InlineData("127.0.0.1:8881", true)]
    public void An_address_is_in_the_list_once(string address, bool isGood) =>
        Assert.Equal(isGood, ServerRules.AddressProblem(address, _store.Servers) is null);

    [Theory]
    [InlineData("1024", true)]
    [InlineData(" 65535 ", true)]
    [InlineData("8880", false)]
    [InlineData("1023", false)]
    [InlineData("65536", false)]
    [InlineData("-8881", false)]
    [InlineData("8,881", false)]
    [InlineData("99999999999", false)]
    [InlineData("", false)]
    public void A_port_is_in_the_range_and_not_in_the_list(string port, bool isGood) =>
        Assert.Equal(isGood, ServerRules.PortProblem(port, _store.Servers) is null);

    [Fact]
    public void The_free_port_is_the_first_one_that_no_server_has()
    {
        Assert.Equal(8880, ServerRules.FreePort([]));
        Assert.Equal(8881, ServerRules.FreePort(_store.Servers));
    }
}
