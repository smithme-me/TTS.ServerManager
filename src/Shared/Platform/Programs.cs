using System.ComponentModel;
using System.Diagnostics;
using System.Text;

namespace TTS.ServerManager.Platform;

/// <summary>Runs a program without a window. The text of <c>input</c> goes to its standard input.</summary>
internal static class Programs
{
    private const int NoAnswer = -1;

    private static readonly TimeSpan s_longestRun = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan s_longestStop = TimeSpan.FromSeconds(5);

    /// <summary>Null when the program is not on this computer. A program that takes too long is ended, and has failed.</summary>
    public static async Task<ProgramResult?> RunAsync(
        string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken)
    {
        using Process? process = Start(program, arguments);
        if (process is null)
        {
            return null;
        }

        await SendAsync(process, input);
        process.StandardInput.Close();
        return await WaitAsync(process, cancellationToken);
    }

    /// <summary>
    /// For a long run: gives each line at once. The standard input stays open, and its end asks the program to stop.
    /// </summary>
    /// <returns>True when the program ends without an error.</returns>
    public static async Task<bool> FollowAsync(
        string program, IReadOnlyList<string> arguments, string input, Action<string> onLine, CancellationToken cancellationToken)
    {
        using Process? process = Start(program, arguments);
        if (process is null)
        {
            onLine($"The program {program} is not on this computer.");
            return false;
        }

        using var link = new AppLink(process);
        await SendAsync(process, input);

        var end = Task.WhenAll(
            ReadLinesAsync(process.StandardOutput, onLine),
            ReadLinesAsync(process.StandardError, onLine),
            process.WaitForExitAsync(CancellationToken.None));

        try
        {
            await end.WaitAsync(cancellationToken);
            return process.ExitCode == 0;
        }
        catch (OperationCanceledException)
        {
            await StopAsync(process, end);
            throw;
        }
    }

    /// <summary>As <see cref="FollowAsync"/>, without a limit of the time.</summary>
    /// <returns>Null when the program ends without an error; otherwise what <see cref="ServerLog.Last"/> says.</returns>
    public static async Task<string?> DoAsync(string program, IReadOnlyList<string> arguments, string input, CancellationToken cancellationToken)
    {
        List<string> lines = [];
        return await FollowAsync(program, arguments, input, lines.Add, cancellationToken) ? null : ServerLog.Last(lines) ?? $"{program} failed.";
    }

    private static Process? Start(string program, IReadOnlyList<string> arguments)
    {
        var start = new ProcessStartInfo(program, arguments)
        {
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8,

            // Without it, wsl.exe writes UTF-16.
            Environment = { ["WSL_UTF8"] = "1" },
        };

        try
        {
            return Process.Start(start);
        }
        catch (Win32Exception)
        {
            return null;
        }
    }

    private static async Task SendAsync(Process process, string input)
    {
        try
        {
            await process.StandardInput.WriteAsync(input);
            await process.StandardInput.FlushAsync();
        }
        catch (IOException)
        {
            // The program ended before it read everything; its exit code tells the rest.
        }
    }

    private static async Task ReadLinesAsync(StreamReader reader, Action<string> onLine)
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            onLine(line);
        }
    }

    private static async Task StopAsync(Process process, Task end)
    {
        process.StandardInput.Close();
        try
        {
            await end.WaitAsync(s_longestStop);
        }
        catch (TimeoutException)
        {
            process.Kill(entireProcessTree: true);
        }
    }

    private static async Task<ProgramResult> WaitAsync(Process process, CancellationToken cancellationToken)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        wait.CancelAfter(s_longestRun);
        try
        {
            // Both are read to the end: a program stops when nobody takes what it writes.
            Task<string> output = process.StandardOutput.ReadToEndAsync(wait.Token);
            Task<string> error = process.StandardError.ReadToEndAsync(wait.Token);
            await Task.WhenAll(output, error, process.WaitForExitAsync(wait.Token));
            return new ProgramResult(process.ExitCode, await output) { Error = await error };
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            cancellationToken.ThrowIfCancellationRequested();
            return new ProgramResult(NoAnswer, "");
        }
    }
}
