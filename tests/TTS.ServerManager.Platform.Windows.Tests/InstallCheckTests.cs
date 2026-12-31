namespace TTS.ServerManager.Platform.Windows.Tests;

public sealed class InstallCheckTests
{
    private static ProgramResult? Result(int? exitCode, string output) => exitCode is { } code ? new ProgramResult(code, output) : null;

    [Theory]
    [InlineData(null, "", null)]
    [InlineData(0, "Ubuntu\r\ndocker-desktop\r\n", "Ubuntu")]
    [InlineData(0, "docker-desktop\r\nUbuntu 24.04\r\nDebian\r\n", "Ubuntu 24.04")]
    [InlineData(0, "docker-desktop\r\ndocker-desktop-data\r\n", null)]
    [InlineData(0, "\r\n", null)]
    [InlineData(1, "Windows Subsystem for Linux has no installed distributions.", null)]
    public void The_install_goes_to_the_first_distribution_of_the_user(int? exitCode, string output, string? expected) =>
        Assert.Equal(expected, WslHost.DistributionOf(Result(exitCode, output)));

    [Fact]
    public void The_scripts_have_the_line_endings_of_Linux_and_the_same_version_for_both_packages()
    {
        string servers = HomeServerScript.Ports + HomeServerScript.Start + HomeServerScript.Stop + HomeServerScript.Log;
        Assert.DoesNotContain('\r', HomeInstallScript.Find + HomeInstallScript.Install + servers);

        Assert.Contains($"\"vllm=={EngineVersion.New}\" \"vllm-omni=={EngineVersion.New}\"", HomeInstallScript.Install, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_program_that_is_not_there_has_no_result() =>
        Assert.Null(await Programs.RunAsync("no-such-program-tts", [], input: "", TestContext.Current.CancellationToken));

    [Fact]
    public async Task A_program_gives_its_output_and_exit_code()
    {
        ProgramResult? result = await Programs.RunAsync("cmd", ["/c", "echo hello& exit 3"], input: "", TestContext.Current.CancellationToken);

        Assert.Equal(new ProgramResult(3, "hello"), result is null ? null : result with { Output = result.Output.Trim() });
    }

    [Fact]
    public async Task A_cancel_ends_the_program()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Programs.RunAsync("ping", ["-n", "30", "127.0.0.1"], input: "", cancel.Token));
    }

    [Fact]
    public async Task A_long_run_gives_its_lines_and_says_if_it_worked()
    {
        List<string> lines = [];

        bool isDone = await Programs.FollowAsync(
            "cmd", ["/c", "echo one& echo two& exit 3"], input: "", l => lines.Add(l.Trim()), TestContext.Current.CancellationToken);

        Assert.False(isDone);
        Assert.Equal(["one", "two"], lines);
        Assert.False(await Programs.FollowAsync("no-such-program-tts", [], input: "", lines.Add, TestContext.Current.CancellationToken));
        Assert.Contains("no-such-program-tts", lines[^1], StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_cancel_of_a_long_run_ends_its_input_so_that_the_program_can_stop_itself()
    {
        using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(500));
        List<string> lines = [];

        // sort writes only after the end of its input.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Programs.FollowAsync("sort", [], "b\r\na\r\n", lines.Add, cancel.Token));

        Assert.Equal(["a", "b"], lines);
    }

    [Fact]
    public void The_methods_of_Windows_are_Docker_and_then_WSL()
    {
        IPlatform platform = PlatformProvider.Create(new PlatformPaths("unused", "unused"));

        Assert.Equal([InstallMethod.Docker, InstallMethod.Wsl], Assert.IsType<ServerHosts>(platform.Hosts).Methods);
    }
}
