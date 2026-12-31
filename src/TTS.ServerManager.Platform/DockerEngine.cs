using System.Globalization;

namespace TTS.ServerManager.Platform;

/// <summary>The questions and orders for the Docker program, and what its answers mean.</summary>
public static class DockerEngine
{
    private const string NamePrefix = "tts-servermanager-";
    private const string Image = "vllm/vllm-omni:v" + EngineVersion.New;

    /// <summary>Asks the engine and not the client, because the client is there also when Docker Desktop is closed.</summary>
    public static IReadOnlyList<string> Question { get; } = ["version", "--format", "{{.Server.Os}}"];

    /// <summary>It fails when the image is not on this computer.</summary>
    public static IReadOnlyList<string> ImageQuestion { get; } = ["image", "inspect", "--format", "{{.Id}}", Image];

    public static IReadOnlyList<string> Pull { get; } = ["pull", Image];

    /// <summary>The names of the containers that run.</summary>
    public static IReadOnlyList<string> Names { get; } = ["ps", "--filter", "name=" + NamePrefix, "--format", "{{.Names}}"];

    /// <summary>
    /// The containers share a volume with the models, and with the programs that vLLM compiles for the card: without them, each
    /// start takes minutes longer. Only this computer reaches the port.
    /// </summary>
    public static IReadOnlyList<string> Run(ServerLaunch launch) =>
    [
        "run", "--detach", "--pull", "never", "--name", NameOf(launch.Port), "--gpus", "all", "--ipc", "host",
        "--publish", $"127.0.0.1:{launch.PortText}:{launch.PortText}", "--volume", NamePrefix + "cache:/root/.cache",
        "--env", "CUDA_CACHE_PATH=/root/.cache/nv",
        Image, "bash", "-c", ServeScript.Text, "serve",
        "0.0.0.0", launch.PortText, launch.Model, launch.TalkerShare, launch.DecoderShare, "/root/server.yaml",
    ];

    public static IReadOnlyList<string> Stop(int port) => ["stop", "--time", "40", NameOf(port)];

    /// <summary>Docker refuses it for a container that runs.</summary>
    public static IReadOnlyList<string> Remove(int port) => ["rm", NameOf(port)];

    public static IReadOnlyList<string> Log(int port) => ["logs", "--tail", "400", NameOf(port)];

    /// <summary>From the answer; null when there is no Docker. An engine for Windows containers cannot run the server.</summary>
    public static InstallState StateOf(ProgramResult? answer) => answer switch
    {
        null => InstallState.Missing,
        { ExitCode: 0 } when answer.Output.Trim() == "linux" => InstallState.Ready,
        _ => InstallState.Stopped,
    };

    /// <summary>From the answer to <see cref="Names"/>.</summary>
    public static IReadOnlyList<int> PortsOf(ProgramResult? answer) =>
        PortList.Of(answer is null ? null : answer with { Output = answer.Output.Replace(NamePrefix, "", StringComparison.Ordinal) });

    private static string NameOf(int port) => NamePrefix + port.ToString(CultureInfo.InvariantCulture);
}
