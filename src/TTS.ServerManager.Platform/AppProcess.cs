using System.IO.Pipes;
using System.Security.Cryptography;
using System.Text;

namespace TTS.ServerManager.Platform;

/// <summary>The messages go through a named pipe that only the same user can open. Each one is 1 byte, and so is its answer.</summary>
public sealed class AppProcess(string dataDirectory, Func<bool> start) : IAppProcess
{
    /// <summary>The file name of the app, without an extension.</summary>
    public const string Name = "TTS.ServerManager";

    /// <summary>Starts the app without its window.</summary>
    public const string TrayOption = "--tray";

    private const PipeOptions Options = PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly;

    private static readonly TimeSpan s_longestConnect = TimeSpan.FromMilliseconds(250);
    private static readonly TimeSpan s_longestAnswer = TimeSpan.FromSeconds(10);

    // Short, because macOS permits 104 characters for the complete path. Pipe names are shared by all users of a computer.
    private readonly string _pipe = "tts-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(dataDirectory)))[..16];

    public bool Start() => start();

    public async Task<AppReply> SendAsync(AppMessage message, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(s_longestAnswer);
        await using var pipe = new NamedPipeClientStream(".", _pipe, PipeDirection.InOut, Options);
        try
        {
            await pipe.ConnectAsync(s_longestConnect, limit.Token);
            byte[] buffer = [(byte)message];
            await pipe.WriteAsync(buffer, limit.Token);
            return await pipe.ReadAsync(buffer, limit.Token) == 1 ? (AppReply)buffer[0] : AppReply.None;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            return AppReply.None;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // It is there, but it hangs.
            return AppReply.Refused;
        }
    }

    public async Task ListenAsync(Func<AppMessage, AppReply> answer, CancellationToken cancellationToken)
    {
        // One pipe for all messages: on Linux and macOS, a new one for each would drop a message that comes before the old one closes.
        await using var pipe = new NamedPipeServerStream(
            _pipe, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte, Options);

        bool isEnd = false;
        while (!isEnd)
        {
            await pipe.WaitForConnectionAsync(cancellationToken);
            isEnd = await AnswerAsync(pipe, answer, cancellationToken);
            pipe.Disconnect();
        }
    }

    /// <returns>True when the app agreed to end.</returns>
    private static async Task<bool> AnswerAsync(Stream pipe, Func<AppMessage, AppReply> answer, CancellationToken cancellationToken)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limit.CancelAfter(s_longestAnswer);
        try
        {
            byte[] buffer = new byte[1];
            if (await pipe.ReadAsync(buffer, limit.Token) == 0)
            {
                return false;
            }

            var message = (AppMessage)buffer[0];
            AppReply reply = answer(message);
            buffer[0] = (byte)reply;
            await pipe.WriteAsync(buffer, limit.Token);

            // The other side closes the pipe after it has the answer.
            bool isClosed = await pipe.ReadAsync(buffer, limit.Token) == 0;
            return isClosed && message == AppMessage.Exit && reply == AppReply.Done;
        }
        catch (IOException)
        {
            return false;
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return false;
        }
    }
}
