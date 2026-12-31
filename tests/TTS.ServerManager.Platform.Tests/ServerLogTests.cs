namespace TTS.ServerManager.Platform.Tests;

public sealed class ServerLogTests
{
    [Fact]
    public void The_first_error_wins_over_the_ones_that_follow_from_it()
    {
        const string Log = """
            INFO 12-31 11:16:29 [api_server.py:1] vLLM starts
            (StageEngineCoreProc_stage0_replica0 pid=480) ERROR 12-31 11:16:30 [core.py:7] ValueError: No memory for the cache blocks.
            (StageEngineCoreProc_stage0_replica0 pid=480) ValueError: No memory for the cache blocks.
                raise RuntimeError(
            RuntimeError: Engine core initialization failed.
            """;

        Assert.Equal("ValueError: No memory for the cache blocks.\nRuntimeError: Engine core initialization failed.", ServerLog.Reason(Log));
    }

    [Fact]
    public void The_colors_of_the_log_do_not_hide_an_error() =>
        Assert.Equal("OSError: no disk", ServerLog.Reason("\x1b[0;36m(APIServer pid=326)\x1b[0;0m OSError: no disk\r\nbye\n"));

    [Fact]
    public void Without_an_error_something_else_stopped_the_server()
    {
        string reason = ServerLog.Reason("a\nb\n\nc\nd\n");

        Assert.StartsWith("It ended without an error.", reason, StringComparison.Ordinal);
        Assert.EndsWith(":\nb\nc\nd", reason, StringComparison.Ordinal);
        Assert.DoesNotContain("\n", ServerLog.Reason(""), StringComparison.Ordinal);
    }

    [Fact]
    public void The_help_of_Docker_is_not_the_reason()
    {
        string[] lines = ["docker: Error response from daemon: No such image: a:1", "", "Run 'docker run --help' for more information"];

        Assert.Equal("docker: Error response from daemon: No such image: a:1", ServerLog.Last(lines));
        Assert.Null(ServerLog.Last(["", " "]));
    }
}
