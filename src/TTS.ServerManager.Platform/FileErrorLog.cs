using System.Globalization;

namespace TTS.ServerManager.Platform;

/// <summary>One <c>yyMMdd.log</c> file for each day. A failure to write is dropped: the log must not crash the app.</summary>
public sealed class FileErrorLog(string directory, TimeProvider time) : IErrorLog
{
    private readonly Lock _lock = new();

    public void Write(string context, Exception exception)
    {
        DateTimeOffset now = time.GetLocalNow();
        string file = Path.Combine(directory, now.ToString("yyMMdd", CultureInfo.InvariantCulture) + ".log");
        string entry = $"{now.ToString("HH:mm:ss", CultureInfo.InvariantCulture)} {context}{Environment.NewLine}{exception}{Environment.NewLine}";
        try
        {
            lock (_lock)
            {
                Directory.CreateDirectory(directory);
                File.AppendAllText(file, entry);
            }
        }
        catch (IOException)
        {
            // The log is best effort.
        }
        catch (UnauthorizedAccessException)
        {
            // As above.
        }
    }
}
