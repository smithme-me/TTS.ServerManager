namespace TTS.ServerManager.Platform.Tests;

public sealed class ServerLaunchTests
{
    private static readonly ServerLaunch s_launch = new(8881, "Qwen/Qwen3-TTS-12Hz-1.7B-Base", 80);

    [Fact]
    public void The_two_stages_share_the_memory_of_the_server()
    {
        Assert.Equal("0.500", s_launch.TalkerShare);
        Assert.Equal("0.300", s_launch.DecoderShare);
    }

    [Fact]
    public void A_container_has_its_port_in_its_name_and_only_this_computer_reaches_it()
    {
        IReadOnlyList<string> run = DockerEngine.Run(s_launch);

        Assert.Contains("tts-servermanager-8881", run);
        Assert.Contains("127.0.0.1:8881:8881", run);
        Assert.Contains("never", run);
        Assert.Contains("tts-servermanager-cache:/root/.cache", run);
        Assert.Equal(["0.0.0.0", "8881", "Qwen/Qwen3-TTS-12Hz-1.7B-Base", "0.500", "0.300", "/root/server.yaml"], run.TakeLast(6));
        Assert.Contains("tts-servermanager-8881", DockerEngine.Stop(8881));
    }

    [Theory]
    [InlineData(0, "tts-servermanager-8880\r\ntts-servermanager-8881\r\n", new[] { 8880, 8881 })]
    [InlineData(0, "", new int[0])]
    [InlineData(0, "tts-servermanager-cache\nother\n-5\n99999999999\n", new int[0])]
    [InlineData(1, "tts-servermanager-8880\n", new int[0])]
    public void The_ports_come_from_the_names_of_the_containers(int exitCode, string output, int[] expected) =>
        Assert.Equal(expected, DockerEngine.PortsOf(new ProgramResult(exitCode, output)));

    [Fact]
    public void Without_Docker_there_are_no_ports() => Assert.Empty(DockerEngine.PortsOf(answer: null));

    [Fact]
    public async Task A_method_that_the_OS_does_not_have_gives_a_reason()
    {
        var hosts = new ServerHosts();
        CancellationToken token = TestContext.Current.CancellationToken;
        List<string> lines = [];

        Assert.Empty(await hosts.CheckAsync(token));
        Assert.Empty(await hosts.GetPortsAsync(InstallMethod.Wsl, token));
        Assert.NotNull(await hosts.StartAsync(InstallMethod.Wsl, s_launch, token));
        Assert.NotNull(await hosts.StopAsync(InstallMethod.Wsl, 8881, token));
        Assert.False(await hosts.InstallAsync(InstallMethod.Wsl, lines.Add, token));
        Assert.Single(lines);
    }
}
