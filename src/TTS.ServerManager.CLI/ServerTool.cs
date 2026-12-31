using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.CLI;

/// <summary>The command, without the console, so that a test can run it. Only the result goes to the output; messages go to the errors.</summary>
internal sealed class ServerTool(IServerStore store, ServerControl control, TrayApp tray, TextWriter output, TextWriter errors)
{
    private const string Usage = """
        Starts and stops the speech servers in the list of TTS Server Manager.

          TTS.ServerManager.CLI list                    shows the servers, and what they do
          TTS.ServerManager.CLI start <name> [--only]   starts a server, and ends when it answers
          TTS.ServerManager.CLI stop <name>             stops a server, and ends when the graphics card is free
          TTS.ServerManager.CLI stop --all              stops all servers that the app runs
          TTS.ServerManager.CLI tray start              starts the app with only its tray icon
          TTS.ServerManager.CLI tray stop               ends the app, unless its window is open

          --only   first stops the other servers that the app runs
          --json   writes the result as JSON

        Exit codes: 0 for success, 1 for a failure, 2 for wrong arguments.
        """;

    public async Task<int> RunAsync(IReadOnlyList<string> args, CancellationToken cancellationToken)
    {
        if (args is ["--help" or "-h"])
        {
            await output.WriteLineAsync(Usage);
            return 0;
        }

        var options = ToolOptions.Parse(args);
        if (options is null)
        {
            await errors.WriteLineAsync(Usage);
            return 2;
        }

        try
        {
            if (options.Command == ToolOptions.Tray)
            {
                await RunTrayAsync(options, cancellationToken);
                return 0;
            }

            return await RunAsync(options, await store.GetServersAsync(cancellationToken), cancellationToken);
        }
        catch (DataException ex)
        {
            await errors.WriteLineAsync(ex.Message);
            return 1;
        }
    }

    private async Task<int> RunAsync(ToolOptions options, IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        if (options.Command == ToolOptions.List)
        {
            await ListAsync(options, servers, cancellationToken);
            return 0;
        }

        ManagedServer? server = servers.FirstOrDefault(s => s.Name.Equals(options.Name, StringComparison.OrdinalIgnoreCase));
        if (server is null && !options.IsAll)
        {
            await errors.WriteLineAsync($"The list has no server with the name {options.Name}.");
            return 2;
        }

        if (server is not null && options.Command == ToolOptions.Start)
        {
            await StartAsync(options, server, servers, cancellationToken);
        }
        else
        {
            await StopAsync(options, server is null ? [.. servers.Where(s => s.Install is not null)] : [server], cancellationToken);
        }

        return 0;
    }

    private async Task RunTrayAsync(ToolOptions options, CancellationToken cancellationToken)
    {
        TrayResult result;
        if (options.Name == ToolOptions.Start)
        {
            result = new TrayResult(Running: true, Changed: await tray.StartAsync(cancellationToken));
            await errors.WriteLineAsync(result.Changed ? "The app runs in the tray." : "The app already ran.");
        }
        else
        {
            AppReply reply = await tray.StopAsync(cancellationToken);
            result = new TrayResult(Running: reply == AppReply.Refused, Changed: reply == AppReply.Done);
            await errors.WriteLineAsync(reply switch
            {
                AppReply.Done => "The app ended.",
                AppReply.Refused => "The app continues, because its window is open.",
                _ => "The app did not run.",
            });
        }

        if (options.IsJson)
        {
            await WriteAsync(result, ToolJsonContext.Default.TrayResult);
        }
    }

    private async Task ListAsync(ToolOptions options, IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        IReadOnlyList<ServerStatus> statuses = await control.GetStatusesAsync(servers, cancellationToken);
        ServerEntry[] entries = [.. servers.Select((s, i) => ServerEntry.From(s, statuses[i]))];
        if (options.IsJson)
        {
            await WriteAsync(new ListResult(entries), ToolJsonContext.Default.ListResult);
            return;
        }

        foreach (ServerEntry entry in entries)
        {
            await output.WriteLineAsync($"{entry.Name,-24} {entry.State,-9} {entry.Address,-28} {entry.Model}");
        }
    }

    private async Task StartAsync(
        ToolOptions options, ManagedServer server, IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        // A server on another computer needs no room on this graphics card.
        bool needsRoom = options.IsOnly && server.Install is not null;
        IReadOnlyList<ManagedServer> others = needsRoom ? await control.GetRunningOthersAsync(server, servers, cancellationToken) : [];
        IReadOnlyList<string> stopped = await StopAllAsync(others, cancellationToken);
        await errors.WriteLineAsync($"Starting {server.Name}. This can take some minutes.");
        bool isNew = await control.StartAsync(server, servers, cancellationToken);
        if (options.IsJson)
        {
            IReadOnlyList<ServerStatus> statuses = await control.GetStatusesAsync([server], cancellationToken);
            string? model = server.Model ?? statuses[0].Model;
            await WriteAsync(new StartResult(server.Name, server.Address, model, isNew, stopped), ToolJsonContext.Default.StartResult);
            return;
        }

        await errors.WriteLineAsync(isNew ? $"{server.Name} runs." : $"{server.Name} already ran.");
        await output.WriteLineAsync(server.Address);
    }

    private async Task StopAsync(ToolOptions options, IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        IReadOnlyList<string> stopped = await StopAllAsync(servers, cancellationToken);
        if (options.IsJson)
        {
            await WriteAsync(new StopResult(stopped), ToolJsonContext.Default.StopResult);
            return;
        }

        foreach (string name in stopped)
        {
            await output.WriteLineAsync(name);
        }
    }

    /// <returns>The names of the servers that ran.</returns>
    private async Task<IReadOnlyList<string>> StopAllAsync(IReadOnlyList<ManagedServer> servers, CancellationToken cancellationToken)
    {
        List<string> stopped = [];
        foreach (ManagedServer server in servers)
        {
            if (await control.StopAsync(server, cancellationToken))
            {
                await errors.WriteLineAsync($"{server.Name} is stopped.");
                stopped.Add(server.Name);
            }
        }

        return stopped;
    }

    private Task WriteAsync<T>(T result, JsonTypeInfo<T> type) => output.WriteLineAsync(JsonSerializer.Serialize(result, type));
}
