using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;

namespace TTS.ServerManager.Core.Tests;

public sealed class TrayAppTests
{
    private readonly FakeAppProcess _app = new();
    private readonly TrayApp _tray;

    public TrayAppTests() => _tray = new TrayApp(_app, new InstantTime());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task The_app_starts_only_once()
    {
        Assert.True(await _tray.StartAsync(Token));
        Assert.False(await _tray.StartAsync(Token));

        Assert.Equal(1, _app.Starts);
    }

    [Fact]
    public async Task An_app_that_is_not_there_or_does_not_answer_is_an_error()
    {
        _app.Hangs = true;
        DataException silent = await Assert.ThrowsAsync<DataException>(() => _tray.StartAsync(Token));
        _app.IsInstalled = false;
        DataException missing = await Assert.ThrowsAsync<DataException>(() => _tray.StartAsync(Token));

        Assert.Contains("does not answer", silent.Message, StringComparison.Ordinal);
        Assert.Contains("not in the folder", missing.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task A_stop_leaves_an_app_that_the_user_has_open()
    {
        Assert.Equal(AppReply.None, await _tray.StopAsync(Token));
        await _tray.StartAsync(Token);
        _app.HasOpenWindow = true;
        Assert.Equal(AppReply.Refused, await _tray.StopAsync(Token));
        Assert.True(_app.Runs);

        _app.HasOpenWindow = false;
        Assert.Equal(AppReply.Done, await _tray.StopAsync(Token));
        Assert.False(_app.Runs);
    }
}
