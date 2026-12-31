using TTS.ServerManager.Platform;

namespace TTS.ServerManager.Tests;

/// <summary>The app, which starts and ends at once.</summary>
internal sealed class FakeAppProcess : IAppProcess
{
    public bool IsInstalled { get; set; } = true;

    public bool Runs { get; set; }

    /// <summary>An app that starts, but never answers.</summary>
    public bool Hangs { get; set; }

    public bool HasOpenWindow { get; set; }

    public int Starts { get; private set; }

    public List<AppMessage> Messages { get; } = [];

    public bool Start()
    {
        Starts++;
        Runs = IsInstalled && !Hangs;
        return IsInstalled;
    }

    public Task<AppReply> SendAsync(AppMessage message, CancellationToken cancellationToken)
    {
        if (!Runs)
        {
            return Task.FromResult(AppReply.None);
        }

        Messages.Add(message);
        if (message != AppMessage.Exit)
        {
            return Task.FromResult(AppReply.Done);
        }

        Runs = HasOpenWindow;
        return Task.FromResult(HasOpenWindow ? AppReply.Refused : AppReply.Done);
    }

    public Task ListenAsync(Func<AppMessage, AppReply> answer, CancellationToken cancellationToken) => Task.CompletedTask;
}
