namespace TTS.ServerManager.Platform;

/// <summary>The app as a program of its own: the command starts it, and talks to it.</summary>
public interface IAppProcess
{
    /// <summary>Starts it with only its tray icon. It continues after this program ends.</summary>
    /// <returns>False when the app is not in the folder of this program.</returns>
    bool Start();

    Task<AppReply> SendAsync(AppMessage message, CancellationToken cancellationToken);

    /// <summary>For the app itself: answers the messages, and ends when it agreed to an <see cref="AppMessage.Exit"/>.</summary>
    Task ListenAsync(Func<AppMessage, AppReply> answer, CancellationToken cancellationToken);
}
