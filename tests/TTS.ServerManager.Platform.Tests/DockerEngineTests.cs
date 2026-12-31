namespace TTS.ServerManager.Platform.Tests;

public sealed class DockerEngineTests
{
    private static ProgramResult? Result(int? exitCode, string output) => exitCode is { } code ? new ProgramResult(code, output) : null;

    [Theory]
    [InlineData(null, "", InstallState.Missing)]
    [InlineData(0, "linux\n", InstallState.Ready)]
    [InlineData(0, "windows\r\n", InstallState.Stopped)]
    [InlineData(0, "", InstallState.Stopped)]
    [InlineData(1, "\n", InstallState.Stopped)]
    public void Docker_is_ready_when_its_engine_runs_Linux_containers(int? exitCode, string output, InstallState expected) =>
        Assert.Equal(expected, DockerEngine.StateOf(Result(exitCode, output)));

    [Fact]
    public void The_image_has_a_fixed_version_so_that_an_update_is_a_choice() =>
        Assert.Equal(["pull", "vllm/vllm-omni:v" + EngineVersion.New], DockerEngine.Pull);
}
