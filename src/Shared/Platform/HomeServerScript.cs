namespace TTS.ServerManager.Platform;

/// <summary>The bash scripts that run the servers in <c>~/qwen3-tts</c>. Each one ends with exit, because its input stays open.</summary>
internal static class HomeServerScript
{
    // The command line of the process has the port, so no file must remember which server runs.
    private const string Common = """
        folder="$HOME/qwen3-tts"
        port="${1:-}"
        server_pid() { pgrep -o -f "vllm serve .*--port $port( |\$)"; }

        """;

    private const string StartServer = """
        server_pid > /dev/null && exit 0
        if [ ! -x "$folder/venv/bin/vllm" ]; then
            echo "vLLM-Omni is not installed in $folder."
            exit 1
        fi
        export PATH="$folder/venv/bin:$PATH"
        log="$folder/server-$port.log"
        setsid bash -c "$serve" serve 127.0.0.1 "$port" "$2" "$3" "$4" "$folder/server-$port.yaml" > "$log" 2>&1 < /dev/null &
        for _ in $(seq 50); do
            server_pid > /dev/null && exit 0
            sleep 0.2
        done
        tail -n 1 "$log"
        exit 1

        """;

    // The parts of a server are in its process group, and the card is free when all of them are gone.
    private const string StopServer = """
        pid="$(server_pid)" || exit 0
        group="$(ps -o pgid= -p "$pid" | tr -d ' ')"
        kill -TERM "$pid"
        for _ in $(seq 40); do
            pgrep -g "$group" > /dev/null || exit 0
            sleep 1
        done
        pkill -KILL -g "$group"
        sleep 1
        pgrep -g "$group" > /dev/null || exit 0
        echo "The server on port $port did not stop."
        exit 1

        """;

    public static string Ports { get; } = ServeScript.ForBash("""
        pgrep -a -f "vllm serve .*--port" | sed -nE 's/.*--port ([0-9]+).*/\1/p' | sort -u
        exit 0

        """);

    public static string Start { get; } =
        ServeScript.ForBash(Common + "read -r -d '' serve <<'SERVE'\n" + ServeScript.Text + "SERVE\n" + StartServer);

    public static string Stop { get; } = ServeScript.ForBash(Common + StopServer);

    public static string Log { get; } = ServeScript.ForBash(Common + "tail -n 400 \"$folder/server-$port.log\"\nexit 0\n");
}
