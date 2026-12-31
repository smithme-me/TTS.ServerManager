namespace TTS.ServerManager.Platform;

/// <summary>The bash script that becomes the server, in a container and in a home folder.</summary>
public static class ServeScript
{
    /// <summary>
    /// The arguments: host, port, model, the 2 shares of the memory, and the file for the settings. 6 requests at a time leave
    /// room for the model on a card of 16 GB.
    /// </summary>
    public static string Text { get; } = ForBash("""
        set -euo pipefail
        python='import importlib.util as u; print(u.find_spec("vllm_omni").submodule_search_locations[0])'
        cat > "$6" <<YAML
        base_config: $(python3 -c "$python")/deploy/qwen3_tts.yaml
        stages:
          - stage_id: 0
            max_num_seqs: 6
            gpu_memory_utilization: $4
          - stage_id: 1
            max_num_seqs: 6
            gpu_memory_utilization: $5
            enforce_eager: true
        YAML
        # The app has its own limit. The one of vLLM-Omni is 5 minutes, which is too short when the card is almost full.
        exec vllm serve "$3" --omni --host "$1" --port "$2" --deploy-config "$6" --tts-max-instructions-length 1000 \
            --stage-init-timeout 1800 --init-timeout 1800

        """);

    /// <summary>The source files have CRLF line endings, which bash does not accept.</summary>
    public static string ForBash(string script) => script.Replace("\r", "", StringComparison.Ordinal);
}
