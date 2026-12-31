using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;

namespace TTS.ServerManager.Core.Tests;

public sealed class ServerControlTests
{
    private const string Model = "Qwen/Qwen3-TTS-12Hz-1.7B-Base";

    private static readonly ManagedServer s_server = new("Clone", "http://127.0.0.1:8880", InstallMethod.Wsl) { Model = Model };

    private readonly FakeSpeechApi _speech = new();
    private readonly FakeServerHosts _hosts;
    private readonly InstantTime _time = new();
    private readonly ServerControl _control;
    private int _changes;

    public ServerControlTests()
    {
        _hosts = new FakeServerHosts(_speech);
        _control = new ServerControl(_speech, _hosts, _time, CountAsync);
    }

    private Task CountAsync()
    {
        _changes++;
        return Task.CompletedTask;
    }

    private Task<bool> StartAsync(ManagedServer server) => _control.StartAsync(server, [server], TestContext.Current.CancellationToken);

    [Fact]
    public async Task A_start_waits_until_the_model_answers()
    {
        _hosts.OnStart = _ => { };
        _time.OnDelay = delay =>
        {
            if (delay == 5)
            {
                _speech.Models[s_server.Address] = Model;
            }
        };

        Assert.True(await StartAsync(s_server));
        Assert.Equal(new ServerLaunch(8880, Model, ServerRules.DefaultMemory), Assert.Single(_hosts.Launches));
    }

    [Fact]
    public async Task A_server_that_already_runs_does_not_start_again()
    {
        await StartAsync(s_server);

        Assert.False(await StartAsync(s_server));
        Assert.Single(_hosts.Launches);
        Assert.Equal(1, _changes);
    }

    [Fact]
    public async Task A_remote_server_that_answers_already_runs()
    {
        ManagedServer remote = new("Remote", "http://10.0.0.5:8880", Install: null);
        _speech.Models[remote.Address] = "kokoro";

        Assert.False(await StartAsync(remote));
        Assert.Empty(_hosts.Launches);
    }

    [Fact]
    public async Task A_server_that_never_answers_ends_the_wait()
    {
        _hosts.OnStart = _ => { };

        DataException error = await Assert.ThrowsAsync<DataException>(() => StartAsync(s_server));

        Assert.Contains("30 minutes", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_start_says_why_it_is_not_possible()
    {
        _speech.Models["http://127.0.0.1:9000"] = "kokoro";

        (ManagedServer Server, string Part)[] cases =
        [
            (s_server with { Install = null }, "does not answer"),
            (s_server with { Model = null }, "has no model"),
            (s_server with { Address = "http://127.0.0.1:9000" }, "Another model already answers"),
        ];

        foreach ((ManagedServer server, string part) in cases)
        {
            Assert.Contains(part, (await Assert.ThrowsAsync<DataException>(() => StartAsync(server))).Message, StringComparison.Ordinal);
        }

        _hosts.Problem = "vLLM-Omni is not installed.";
        Assert.Contains("not installed", (await Assert.ThrowsAsync<DataException>(() => StartAsync(s_server))).Message, StringComparison.Ordinal);
        Assert.Empty(_hosts.Launches);
    }

    [Fact]
    public async Task A_start_refuses_when_the_card_has_no_room()
    {
        ManagedServer other = s_server with { Name = "Voices", Address = "http://127.0.0.1:8881" };
        await StartAsync(other);

        DataException error = await Assert.ThrowsAsync<DataException>(
            () => _control.StartAsync(s_server, [s_server, other], TestContext.Current.CancellationToken));

        Assert.Contains("no room for Clone next to Voices", error.Message, StringComparison.Ordinal);
        Assert.Single(_hosts.Launches);
    }

    [Fact]
    public async Task A_stop_says_if_a_server_ran_and_why_it_failed()
    {
        Assert.False(await _control.StopAsync(s_server, TestContext.Current.CancellationToken));
        await StartAsync(s_server);
        _hosts.Problem = "It did not end.";
        await Assert.ThrowsAsync<DataException>(() => _control.StopAsync(s_server, TestContext.Current.CancellationToken));
        _hosts.Problem = null;

        Assert.True(await _control.StopAsync(s_server, TestContext.Current.CancellationToken));
        Assert.Empty(_hosts.Ports);
        Assert.Equal(2, _changes);
    }

    [Theory]
    [InlineData(50, 45, false)]
    [InlineData(50, 46, true)]
    public void The_desktop_keeps_a_part_of_the_memory(int first, int second, bool isTooMuch) =>
        Assert.Equal(isTooMuch, ServerControl.IsTooMuch(s_server with { MemoryPercent = first }, [s_server with { MemoryPercent = second }]));

    [Theory]
    [InlineData(null, 80)]
    [InlineData(45, 45)]
    [InlineData(0, 10)]
    [InlineData(-5, 10)]
    [InlineData(5000, 95)]
    public void A_wrong_memory_in_the_file_becomes_a_possible_one(int? percent, int expected) =>
        Assert.Equal(expected, ServerRules.MemoryOf(s_server with { MemoryPercent = percent }));
}
