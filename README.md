# TTS Server Manager

Manages text-to-speech servers, such as [Qwen3-TTS](https://huggingface.co/Qwen) on
[vLLM-Omni](https://github.com/vllm-project/vllm-omni), so that other apps need only an address and a model.

The app keeps a list of servers, one for each model. You can add a server that you already have, or make a new one in Docker,
in WSL (Windows) or directly on the computer (Linux). It installs vLLM-Omni once for each of these, and all servers there share it.
The app starts and stops the servers that it made, and so does [a command](#the-command) for other programs.

## Get it

Each [release](https://github.com/smithme-me/TTS.ServerManager/releases) has the app and its command for `win-x64`, `linux-x64`
and `osx-arm64`. Another .NET program can bring them along with the NuGet package:

```xml
<PackageReference Include="Smithme.TTS.ServerManager" Version="0.1.0" />
```

The build and the publish then put both in the folder `TTS.ServerManager` beside that program, for its `RuntimeIdentifier` or for
the OS of the build machine. Start `TTS.ServerManager/TTS.ServerManager.CLI` from there.

## The servers

- The first start of a model downloads it, up to 5 GB. A later start takes 1 to 2 minutes.
  In Docker, the first start also compiles programs for the graphics card, and takes 6 minutes or more.
- "Memory (%)" is the part of the graphics memory that a server reserves. 2 servers can run at the same time if their sum is
  at most 95. If there is no room, the app asks before it stops the other server.
  On a card of 16 GB, a 1.7B model needs 55 and a 0.6B model needs 35, so one of each can run together, but not 2 of 1.7B.
  Both together use about 11 GB, so other programs, such as a browser, must leave that much free.
- A server continues when the app ends. Stop it in the app or with the command. It also ends with WSL, Docker or the computer.
- The log of a server is `~/qwen3-tts/server-<port>.log`, or the log of the container `tts-servermanager-<port>`.

## Use a server

Select a server, and open the tab "Use" with its name. The fields depend on the model: a description for VoiceDesign, a voice sample
for Base, and the name of a voice for CustomVoice and for each other model with the OpenAI API, such as Kokoro. "Create" makes the
speech and plays it. The buttons of each one in the list play it, stop it, save it as a WAV file and remove it. The app deletes the
speech that you did not save when it makes the first one of its next run.

"Use a standard text" fills in a text to compare voices with, such as the Rainbow Passage. For VoiceDesign, the guide writes the description
from the parts that the model knows best: gender, age, mood, use, accent and 9 qualities of the voice, on a chart that you can drag.
The same description gives another voice each time, so make some and save the best one.

## The command

```
TTS.ServerManager.CLI list                    shows the servers, and what they do
TTS.ServerManager.CLI start <name> [--only]   starts a server, and ends when it answers
TTS.ServerManager.CLI stop <name>             stops a server, and ends when the graphics card is free
TTS.ServerManager.CLI stop --all              stops all servers that the app runs
TTS.ServerManager.CLI tray start              starts the app with only its tray icon
TTS.ServerManager.CLI tray stop               ends the app, unless its window is open
```

The names are those in the list of the app, which does not need to run. `start` with `--only` first stops the other servers, so
this is the command that changes the model. For a server that the app does not run, `start` only checks that it answers, and stops nothing. `--json` writes the result as JSON:

| Command | Result |
|---|---|
| `list` | `{"servers":[{"name","address","model","state","isManaged"}]}`; the state is `stopped`, `starting`, `running` or `blocked` |
| `start` | `{"name","address","model","started","stopped"}`; `started` is false when the server already ran |
| `stop` | `{"stopped":[]}`, with the names of the servers that ran |
| `tray` | `{"running","changed"}`; `changed` is false when the command changed nothing |

The tray icon shows the user which servers run: the text of the icon and the first line of its menu change with each `start` and
`stop`. `tray start` needs the app in the same folder as the command. `tray stop` does not stop a server.

Only the result goes to the standard output; messages go to the standard error. The exit code is 0 for success, 1 for a failure
and 2 for wrong arguments.

## The shared install

| Kind | Place | Size |
|---|---|---|
| WSL, or directly on Linux | `~/qwen3-tts`: `venv`, `python` and `bin/uv` | About 10 GB; the install needs 15 GB of free space |
| Docker | The image `vllm/vllm-omni`, and the volume `tts-servermanager-cache` with the models | About 30 GB; the download is about 12 GB |

A `~/qwen3-tts/venv` that already has vLLM-Omni is used as it is, in the version that it has. For more than one install, make them yourself
and add their servers with "Add an existing server". To uninstall, delete `~/qwen3-tts`, or remove the image and the volume.

.NET 10, Avalonia, native AOT. Windows, macOS and Linux.

## Requirements

| Tool | Needed for |
|---|---|
| [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), 10.0.405 or a later 10.0.4xx (`global.json`) | The build, the tests and the publish |
| [PowerShell 7](https://learn.microsoft.com/powershell/scripting/install/installing-powershell) (`pwsh`) | `build/Check.ps1`. The Windows PowerShell 5.1 of Windows cannot run it |
| [Git](https://git-scm.com) | `build/Check.ps1`, which reads the list of files from Git |
| The linker of the OS, as below | The [publish](docs/publish.md) only, for native AOT |

- **Windows:** Visual Studio 2022 or later, or its Build Tools, with the workload "Desktop development with C++"
- **Linux:** `clang` and the zlib headers, such as `sudo apt-get install clang zlib1g-dev` on Ubuntu
- **macOS:** the Xcode Command Line Tools: `xcode-select --install`

NuGet gets all other dependencies during the build.

## Build and run

```
dotnet build TTS.ServerManager.slnx
dotnet run --project src/TTS.ServerManager.App
dotnet run --project src/TTS.ServerManager.CLI -- list
dotnet test --solution TTS.ServerManager.slnx
dotnet format TTS.ServerManager.slnx --verify-no-changes
```

`pwsh build/Check.ps1` runs all of the checks; `-Full` also runs InspectCode, which takes some minutes
(`dotnet tool restore` installs it). [docs/publish.md](docs/publish.md) has the native AOT publish.

The build uses the platform project of the OS that it runs on. To build for another OS, set
`-p:AppPlatform=Windows|Mac|Linux` (`build/Platform.targets`).

### Coverage

```
dotnet test --solution TTS.ServerManager.slnx -- --coverage --coverage-output-format cobertura
```

## Settings

The app has an icon in the tray while it runs. The close button hides the window, and Exit in the menu of the icon ends the app.
Some Linux desktops show no tray icons: turn off "Keep running when the window closes" there.

The gear at the top right opens the settings: the tray, the error log, and the look of the app. F5 reads the list of servers again.
The accent color is the OS color until you turn off "Use the system accent color". The transparency needs transparency
effects in the OS. The app keeps the choices in `settings.json`, and the servers in `servers.json`:

- Windows: `%LOCALAPPDATA%\TTS.ServerManager\`
- macOS: `~/Library/Application Support/TTS.ServerManager/`
- Linux: `~/.local/share/TTS.ServerManager/`

Errors that the app did not expect go to `Logs` in the same folder, one file for each day.

## Change the code

[AGENTS.md](AGENTS.md) has the rules and links the guides.
