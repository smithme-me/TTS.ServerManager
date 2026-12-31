namespace TTS.ServerManager.Platform.Tests;

public sealed class EngineVersionTests
{
    [Theory]
    [InlineData(null, "", null)]
    [InlineData(0, "0.34.0\n", "0.34.0")]
    [InlineData(0, "", null)]
    [InlineData(1, "", null)]
    public void The_version_comes_from_the_answer_of_the_script(int? exitCode, string output, string? expected) =>
        Assert.Equal(expected, EngineVersion.Of(exitCode is { } code ? new ProgramResult(code, output) : null));
}
