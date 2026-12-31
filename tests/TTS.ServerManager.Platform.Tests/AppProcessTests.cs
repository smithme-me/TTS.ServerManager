namespace TTS.ServerManager.Platform.Tests;

public sealed class AppProcessTests
{
    // The name of the pipe comes from the folder, so each test has its own.
    private readonly AppProcess _app = new(Guid.NewGuid().ToString("N"), () => false);

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Without_an_app_there_is_no_answer() => Assert.Equal(AppReply.None, await _app.SendAsync(AppMessage.Ping, Token));

    [Fact]
    public async Task The_app_answers_until_it_agrees_to_end()
    {
        List<AppMessage> messages = [];
        Queue<AppReply> replies = new([AppReply.Done, AppReply.Refused, AppReply.Done]);

        Task listen = _app.ListenAsync(
            m =>
            {
                messages.Add(m);
                return replies.Dequeue();
            },
            Token);

        Assert.Equal(AppReply.Done, await _app.SendAsync(AppMessage.Refresh, Token));
        Assert.Equal(AppReply.Refused, await _app.SendAsync(AppMessage.Exit, Token));
        Assert.False(listen.IsCompleted);
        Assert.Equal(AppReply.Done, await _app.SendAsync(AppMessage.Exit, Token));
        await listen;

        Assert.Equal([AppMessage.Refresh, AppMessage.Exit, AppMessage.Exit], messages);
        Assert.Equal(AppReply.None, await _app.SendAsync(AppMessage.Ping, Token));
    }

    [Fact]
    public async Task A_message_right_after_another_one_gets_its_answer()
    {
        using var end = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Task listen = _app.ListenAsync(_ => AppReply.Done, end.Token);

        for (int i = 0; i < 100; i++)
        {
            Assert.Equal(AppReply.Done, await _app.SendAsync(AppMessage.Ping, Token));
        }

        await end.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listen);
    }

    [Fact]
    public async Task Apps_with_other_data_do_not_hear_the_message()
    {
        using var end = CancellationTokenSource.CreateLinkedTokenSource(Token);
        Task listen = _app.ListenAsync(_ => AppReply.Done, end.Token);

        Assert.Equal(AppReply.None, await new AppProcess("other", () => false).SendAsync(AppMessage.Ping, Token));
        await end.CancelAsync();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => listen);
    }
}
