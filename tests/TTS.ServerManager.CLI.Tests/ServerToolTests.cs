using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;

namespace TTS.ServerManager.CLI.Tests;

public sealed class ServerToolTests : IDisposable
{
    private readonly FakeServerStore _store = new();
    private readonly FakeSpeechApi _speech = new();
    private readonly FakeAppProcess _app = new();
    private readonly FakeServerHosts _hosts;
    private readonly StringWriter _output = new() { NewLine = "\n" };
    private readonly StringWriter _errors = new() { NewLine = "\n" };

    public ServerToolTests()
    {
        _hosts = new FakeServerHosts(_speech);
        _store.Servers.AddRange(
        [
            new ManagedServer("Voices", "http://127.0.0.1:8880", InstallMethod.Wsl) { Model = "Qwen/Design" },
            new ManagedServer("Base", "http://127.0.0.1:8881", InstallMethod.Wsl) { Model = "Qwen/Base" },
            new ManagedServer("Remote", "http://10.0.0.5:8880", Install: null),
        ]);
    }

    public void Dispose()
    {
        _output.Dispose();
        _errors.Dispose();
    }

    private Task<int> RunAsync(params string[] args)
    {
        var tray = new TrayApp(_app, new InstantTime());
        var control = new ServerControl(_speech, _hosts, new InstantTime(), tray.RefreshAsync);
        return new ServerTool(_store, control, tray, _output, _errors).RunAsync(args, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task List_gives_each_server_with_its_state()
    {
        _speech.Models["http://127.0.0.1:8880"] = "Qwen/Design";
        _speech.Models["http://10.0.0.5:8880"] = "kokoro";
        _hosts.Ports.Add(8881);

        Assert.Equal(0, await RunAsync("list", "--json"));

        Assert.Equal(
            """{"servers":[{"name":"Voices","address":"http://127.0.0.1:8880","model":"Qwen/Design","state":"running","isManaged":true},"""
            + """{"name":"Base","address":"http://127.0.0.1:8881","model":"Qwen/Base","state":"starting","isManaged":true},"""
            + """{"name":"Remote","address":"http://10.0.0.5:8880","model":"kokoro","state":"running","isManaged":false}]}"""
            + "\n",
            _output.ToString());
    }

    [Fact]
    public async Task Start_says_if_it_started_the_server_and_what_it_stopped()
    {
        Assert.Equal(0, await RunAsync("start", "Voices"));
        Assert.Equal("http://127.0.0.1:8880\n", _output.ToString());
        _output.GetStringBuilder().Clear();

        Assert.Equal(0, await RunAsync("start", "base", "--only", "--json"));
        Assert.Equal(0, await RunAsync("start", "Base", "--json"));

        Assert.Equal(
            """{"name":"Base","address":"http://127.0.0.1:8881","model":"Qwen/Base","started":true,"stopped":["Voices"]}""" + "\n"
            + """{"name":"Base","address":"http://127.0.0.1:8881","model":"Qwen/Base","started":false,"stopped":[]}""" + "\n",
            _output.ToString());
    }

    [Fact]
    public async Task Start_without_room_fails_and_keeps_the_other_server()
    {
        await RunAsync("start", "Voices");
        _output.GetStringBuilder().Clear();

        Assert.Equal(1, await RunAsync("start", "Base", "--json"));

        Assert.Equal("", _output.ToString());
        Assert.Contains("no room", _errors.ToString(), StringComparison.Ordinal);
        Assert.Equal([8880], _hosts.Ports);
    }

    [Fact]
    public async Task Start_of_a_remote_server_gives_its_model_and_stops_nothing()
    {
        await RunAsync("start", "Voices");
        _output.GetStringBuilder().Clear();
        Assert.Equal(1, await RunAsync("start", "Remote", "--only", "--json"));
        _speech.Models["http://10.0.0.5:8880"] = "kokoro";

        Assert.Equal(0, await RunAsync("start", "Remote", "--only", "--json"));

        Assert.Equal(
            """{"name":"Remote","address":"http://10.0.0.5:8880","model":"kokoro","started":false,"stopped":[]}""" + "\n", _output.ToString());

        Assert.Equal([8880], _hosts.Ports);
    }

    [Fact]
    public async Task Stop_gives_the_names_of_the_servers_that_ran()
    {
        await RunAsync("start", "Voices");
        _output.GetStringBuilder().Clear();

        Assert.Equal(0, await RunAsync("stop", "--all", "--json"));
        Assert.Equal(0, await RunAsync("stop", "Voices", "--json"));

        Assert.Equal("{\"stopped\":[\"Voices\"]}\n{\"stopped\":[]}\n", _output.ToString());
        Assert.Empty(_hosts.Ports);
    }

    [Fact]
    public async Task A_server_of_the_user_and_a_damaged_list_are_failures()
    {
        Assert.Equal(1, await RunAsync("stop", "Remote"));
        _store.Error = new DataException("The list is damaged.", innerException: null);
        Assert.Equal(1, await RunAsync("list"));

        Assert.Contains("The list is damaged.", _errors.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData]
    [InlineData("status")]
    [InlineData("list", "Base")]
    [InlineData("list", "--only")]
    [InlineData("start")]
    [InlineData("start", "Base", "Voices")]
    [InlineData("start", "Base", "--all")]
    [InlineData("start", "Base", "--force")]
    [InlineData("start", "Base", "--json", "--json")]
    [InlineData("stop")]
    [InlineData("stop", "Base", "--all")]
    [InlineData("stop", "Base", "--only")]
    [InlineData("start", "Unknown")]
    [InlineData("tray")]
    [InlineData("tray", "show")]
    [InlineData("tray", "stop", "--all")]
    public async Task Wrong_arguments_do_nothing(params string[] args)
    {
        Assert.Equal(2, await RunAsync(args));

        Assert.Equal("", _output.ToString());
        Assert.NotEqual("", _errors.ToString());
        Assert.Empty(_hosts.Launches);
    }

    [Fact]
    public async Task The_tray_starts_and_stops_and_hears_about_the_servers()
    {
        // The list is not necessary for the tray.
        _store.Error = new DataException("The list is damaged.", innerException: null);
        Assert.Equal(0, await RunAsync("tray", "start", "--json"));
        Assert.Equal(0, await RunAsync("tray", "start", "--json"));
        _store.Error = null;
        _app.Messages.Clear();

        await RunAsync("start", "Voices");
        await RunAsync("stop", "Voices");
        Assert.Equal([AppMessage.Refresh, AppMessage.Refresh], _app.Messages);
        _output.GetStringBuilder().Clear();

        _app.HasOpenWindow = true;
        await RunAsync("tray", "stop", "--json");
        _app.HasOpenWindow = false;
        await RunAsync("tray", "stop", "--json");
        await RunAsync("tray", "stop", "--json");

        Assert.Equal(
            """{"running":true,"changed":false}""" + "\n" + """{"running":false,"changed":true}""" + "\n"
            + """{"running":false,"changed":false}""" + "\n",
            _output.ToString());
    }

    [Fact]
    public async Task Help_is_a_result()
    {
        Assert.Equal(0, await RunAsync("--help"));

        Assert.Contains("start <name>", _output.ToString(), StringComparison.Ordinal);
    }
}
