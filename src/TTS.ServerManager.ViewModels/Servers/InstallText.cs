using TTS.ServerManager.Platform;

namespace TTS.ServerManager.ViewModels.Servers;

internal static class InstallText
{
    public static string NameOf(InstallMethod method) => method switch
    {
        InstallMethod.Docker => "Docker",
        InstallMethod.Wsl => "WSL",
        _ => "This computer",
    };

    public static string Describe(InstallOption option) => option switch
    {
        { State: InstallState.Ready, Version: { } version } => $"Uses vLLM-Omni {version}, which is already installed.",
        { State: InstallState.Ready } => $"Installs vLLM-Omni {EngineVersion.New} first: {SizeOf(option.Method)}.",
        { State: InstallState.Stopped } => "Docker is installed, but no engine for Linux containers answers. Start Docker, and check again.",
        { Method: InstallMethod.Wsl } => "WSL has no Linux distribution. Run wsl --install in a terminal, and check again.",
        _ => "Docker is not installed.",
    };

    /// <summary>What the install does, before the user starts it.</summary>
    public static string Plan(InstallMethod method) =>
        $"This installs vLLM-Omni {EngineVersion.New} {PlaceOf(method)}, {SizeOf(method)}. All servers that run there share this install.";

    /// <summary>Why a server of the method cannot run; null when it can.</summary>
    public static string? ProblemOf(InstallOption option) => option switch
    {
        { State: InstallState.Ready, Version: null } => "Not installed",
        { State: InstallState.Ready } => null,
        { State: InstallState.Stopped } => NameOf(option.Method) + " is stopped",
        _ => NameOf(option.Method) + " is missing",
    };

    private static string PlaceOf(InstallMethod method) => method switch
    {
        InstallMethod.Docker => "as a Docker image",
        InstallMethod.Wsl => "in ~/qwen3-tts of your WSL distribution",
        _ => "in ~/qwen3-tts",
    };

    private static string SizeOf(InstallMethod method) => method == InstallMethod.Docker ? "about 30 GB on the disk" : "about 10 GB on the disk";
}
