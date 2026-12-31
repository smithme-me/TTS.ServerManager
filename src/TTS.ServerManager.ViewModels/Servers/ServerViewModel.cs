using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Servers;

/// <summary>A row of the table.</summary>
public sealed class ServerViewModel
{
    private readonly InstallOption? _install;
    private readonly ServerStatus? _status;

    /// <summary>The install is null for a server that the user installed. It and the status are also null until the check is done.</summary>
    internal ServerViewModel(ManagedServer server, InstallOption? install, ServerStatus? status)
    {
        Server = server;
        _install = install;
        _status = status;
    }

    internal ManagedServer Server { get; }

    public string Name => Server.Name;

    public string Address => Server.Address;

    public string Kind => Server.Install is { } method ? InstallText.NameOf(method) : "Existing server";

    /// <summary>For a server of the user, the model that answers.</summary>
    public string Model => ModelId is { } id ? SpeechModel.NameOf(id) : "";

    internal string? ModelId => Server.Install is null ? _status?.Model : Server.Model;

    public string? Version => _install?.Version is { } version ? "vLLM-Omni " + version : null;

    public string? Problem => _install is null ? null : InstallText.ProblemOf(_install);

    public string State => _status switch
    {
        null => "",
        { State: ServerState.Running } => "Running",
        { State: ServerState.Starting } => "Starting",
        { State: ServerState.Stopping } => "Stopping",
        { State: ServerState.Blocked, Model: { } model } => "Another model: " + SpeechModel.NameOf(model),
        _ when Server.Install is null => "No answer",
        _ when Server.Model is null => "Choose a model",
        _ => "Stopped",
    };

    public bool IsRunning => _status is { State: ServerState.Running };

    public bool IsWorking => _status is { State: ServerState.Starting or ServerState.Stopping };

    public bool NeedsInstall => _install is { State: InstallState.Ready, Version: null };

    /// <summary>Not while it runs: a new port would lose the server.</summary>
    public bool CanEdit => Server.Install is not null && (_status is null or { State: ServerState.Stopped });

    /// <summary>Also before the check of the installs ends, which can be slow: the start itself says if there is no install.</summary>
    public bool CanStart => Server.Model is not null && _install is not { Version: null } && _status is { State: ServerState.Stopped };

    public bool CanStop =>
        Server.Install is not null && _status is { State: ServerState.Running or ServerState.Starting or ServerState.Blocked };
}
