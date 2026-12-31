using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.Core.Servers;

/// <summary>For the command: the app with its tray icon, which shows the user what the servers do.</summary>
public sealed class TrayApp(IAppProcess app, TimeProvider time)
{
    private static readonly TimeSpan s_longestWait = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan s_step = TimeSpan.FromMilliseconds(200);

    /// <summary>Ends when the app answers.</summary>
    /// <returns>False when the app already ran.</returns>
    /// <exception cref="DataException">The app is not there, or does not answer.</exception>
    public async Task<bool> StartAsync(CancellationToken cancellationToken)
    {
        if (await RunsAsync(cancellationToken))
        {
            return false;
        }

        if (!app.Start())
        {
            throw Problem($"The app {AppProcess.Name} is not in the folder of this program.");
        }

        return await WaitAsync(runs: true, cancellationToken) ? true : throw Problem("The app started, but it does not answer.");
    }

    /// <summary>Ends when the app is gone.</summary>
    /// <returns><see cref="AppReply.None"/> when it did not run, and <see cref="AppReply.Refused"/> when the user has its window open.</returns>
    /// <exception cref="DataException">The app agreed to end, but it did not.</exception>
    public async Task<AppReply> StopAsync(CancellationToken cancellationToken)
    {
        AppReply reply = await app.SendAsync(AppMessage.Exit, cancellationToken);
        return reply != AppReply.Done || await WaitAsync(runs: false, cancellationToken) ? reply : throw Problem("The app did not end.");
    }

    /// <summary>Tells the app, if it runs, that the servers changed.</summary>
    public Task RefreshAsync() => app.SendAsync(AppMessage.Refresh, CancellationToken.None);

    private async Task<bool> RunsAsync(CancellationToken cancellationToken) =>
        await app.SendAsync(AppMessage.Ping, cancellationToken) != AppReply.None;

    private async Task<bool> WaitAsync(bool runs, CancellationToken cancellationToken)
    {
        long start = time.GetTimestamp();
        while (await RunsAsync(cancellationToken) != runs)
        {
            if (time.GetElapsedTime(start) > s_longestWait)
            {
                return false;
            }

            await Task.Delay(s_step, time, cancellationToken);
        }

        return true;
    }

    private static DataException Problem(string message) => new(message, innerException: null);
}
