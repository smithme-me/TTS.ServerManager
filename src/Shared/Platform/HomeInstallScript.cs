namespace TTS.ServerManager.Platform;

/// <summary>The bash scripts for the install in <c>~/qwen3-tts</c>, the folder that CharacterBooks also uses.</summary>
internal static class HomeInstallScript
{
    // The file "installing" marks an install that is not complete.
    private const string Common = """
        folder="$HOME/qwen3-tts"
        installed_version() {
            [ ! -e "$folder/installing" ] && [ -x "$folder/venv/bin/vllm-omni" ] || return 1
            local info
            for info in "$folder"/venv/lib/python3*/site-packages/vllm_omni-*.dist-info; do
                [ -d "$info" ] || return 1
                info="${info##*/vllm_omni-}"
                echo "${info%.dist-info}"
                return 0
            done
        }

        """;

    // Bash reads the complete function before it runs it, so the rest of the input is free for the watch.
    private const string Main = $$$"""
        fail() { echo "$1"; exit 1; }
        main() {
            set -euo pipefail
            exec 3<&0 0</dev/null 2>&1

            # The app holds the input open. Its end means that the user stopped the install, or that the app ended.
            { cat <&3; kill -TERM -- -$$; } >/dev/null 2>&1 &
            trap "kill $! 2>/dev/null || true" EXIT

            local version
            if version="$(installed_version)"; then
                echo "vLLM-Omni $version is already installed in $folder."
                return
            fi

            [ ! -e "$folder/venv" ] || [ -e "$folder/installing" ] ||
                fail "$folder/venv is a Python environment without vLLM-Omni. Rename or delete it, and install again."
            PATH="$PATH:/usr/lib/wsl/lib"
            nvidia-smi -L || fail "There is no NVIDIA graphics card, or its driver is missing."
            [ "$(df --output=avail -k "$HOME" | tail -n 1)" -ge 15000000 ] || fail "The install needs 15 GB of free space in $HOME."

            mkdir -p "$folder"
            touch "$folder/installing"
            cd "$folder"
            if [ ! -x bin/uv ]; then
                command -v curl >/dev/null || fail "The program curl is missing. Install it, and install again."
                curl -LsSf https://astral.sh/uv/0.14.0/install.sh | env UV_UNMANAGED_INSTALL="$folder/bin" sh
            fi

            export UV_PYTHON_INSTALL_DIR="$folder/python"
            [ -x venv/bin/python ] || bin/uv venv --clear --managed-python --python 3.12 venv
            bin/uv pip install --python venv/bin/python "vllm=={{{EngineVersion.New}}}" "vllm-omni=={{{EngineVersion.New}}}"
            rm installing
            echo "vLLM-Omni $(installed_version) is installed in $folder."
        }
        main

        """;

    public static string Find { get; } = ServeScript.ForBash(Common + "installed_version\n");

    public static string Install { get; } = ServeScript.ForBash(Common + Main);
}
