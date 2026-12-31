using TTS.ServerManager.Data;

namespace TTS.ServerManager.ViewModels;

/// <summary>The message for each failure that a command expects. A failure not listed here is a bug, and goes to the error log.</summary>
internal static class Errors
{
    public static bool IsExpected(Exception ex) =>
        ex is DataException or HttpRequestException or OperationCanceledException;

    public static bool IsFileError(Exception ex) => ex is IOException or UnauthorizedAccessException;

    /// <summary>Null for a cancel that the user asked for, which needs no message.</summary>
    public static string? Describe(Exception ex) => ex switch
    {
        DataException data => data.Message,
        HttpRequestException http => $"The service could not be reached: {http.Message}",
        TaskCanceledException { InnerException: TimeoutException } => "The service did not answer in time. Try again.",
        _ => null,
    };
}
