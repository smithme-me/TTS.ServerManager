# Architecture

References go down, never across (`build/Layers.props`, `LayerTests`).

```
App ──> ViewModels ──> Core ──> Data ──> Platform <── Platform.Windows / .Mac / .Linux
 └─────────────────────────────────────────┘ (contracts only)
CLI ─────────────────> Core
```

| Project | Holds | Must not hold |
|---|---|---|
| `Platform` | `IPlatform` and its parts: the OS contracts, and code that is the same on each OS | An OS check, an OS API |
| `Platform.Windows`, `.Mac`, `.Linux` | The implementation of `IPlatform` for one OS | A rule of the product |
| `Data` | Everything that comes from outside the app: services, databases, files of the user | A rule of the product, a message box |
| `Core` | The rules of the product, with no input or output, and the settings | The network, Avalonia |
| `ViewModels` | The state and the commands of each page and dialog (CommunityToolkit.Mvvm) | A window, a control, a brush |
| `App` | XAML, styles, the window look, `Dialogs` | A Core or Data type, a decision |
| `CLI` | The command for other programs | A rule of its own: it uses `ServerControl`, as the app does |

## Why a Data project

The rest of the app does not know where the data comes from. `DataClients` is the only public way in: production code calls
`DataClients.Create`, and a test constructs it with fakes. The implementation types are `internal`, in a folder for each
source, such as `Servers`. An exception of a library, such as an HTTP or database exception, becomes a `DataException` here,
so that no other project references the library.

## How the app starts

1. `Program.Main` starts Avalonia.
2. `App` creates the platform through `PlatformProvider.Create`. Each OS project defines that type, and
   `build/Platform.targets` references one OS project, so there is no OS check at run time.
3. `App` creates `AppServices`, the one place that creates the services, and gives it to `MainViewModel`.
4. The window opens, and then `MainViewModel.StartCommand` loads the page.

## The tray

`Tray` makes the icon, which is there while the app runs. The close button of the window hides it
(`MainWindow.OnClosing`), and Exit in the menu of the icon ends the app. The setting `RunsInTray` turns this off.

Only one app runs for each user. It listens on a named pipe (`IAppProcess`), which a second start of the app and the command use:

| Message | What the app does |
|---|---|
| `Ping` | Answers, so that `tray start` knows that the app is ready |
| `Show` | Opens the window. A second start sends this, and then ends |
| `Refresh` | Reads the servers again: the command started or stopped one (`ServerControl.onChange`) |
| `Exit` | Ends, but refuses while the window is open |

`--tray` starts the app without its window.

## The list of servers

`servers.json` in the data folder has the servers. A `ManagedServer` without an `InstallMethod` is one that the user already
had. A damaged file is an error and not an empty list, because the next save would lose the servers.

`IPlatform.Hosts` finds the ways to run a new server, makes the install that all servers of a method share, and starts and stops the
servers there. The code that starts the programs is in `src/Shared/Platform`, and the projects for Windows and Linux link it, because only the OS projects can
start a process.

`HomeInstallScript` has the bash scripts for WSL and Linux. The app sends a script through the standard input and holds that input open.
When it ends, because the user stops the install or the app ends, the script stops its process group. The file
`~/qwen3-tts/installing` marks an install that is not complete, so the next one continues it.

| OS | Methods |
|---|---|
| Windows | Docker, WSL |
| Linux | Docker, a direct install |
| macOS | None: the server needs an NVIDIA graphics card |

## A server that runs

`ServerControl` has the rules: the room on the graphics card, the wait for the answer, and the reason when a server ends early. Nothing
saves which servers run, because the app and the command can both start one, and a computer can restart. Each check asks instead:

1. The API of the server gives its model (`ISpeechApi`).
2. If there is no answer, the host gives the ports that have a server process or a container (`IServerHosts.GetPortsAsync`).
   A port in that list is a server that still loads its model.

In WSL and on Linux, `HomeServerScript` starts the server in a process group of its own, so that it continues after the app ends, and
a stop ends all of its processes. `ServerRuns` has the state for the window, with the starts and stops that the user began there.

## The use of a server

`SpeakViewModel` is the tab of the selected server. `SpeechRules` knows what each kind of model needs, and `ISpeechApi.SpeakAsync` sends
the order. `ISoundFiles` keeps the result in the folder `Sounds`, because `ISoundPlayer` plays a file: with `PlaySound` on Windows,
`afplay` on macOS and `aplay` on Linux. Each server keeps its own `SpeakViewModel` while the app runs.

`VoiceTraits.Describe` writes the description of the guide. `VoiceFacet` has the words for each level of a quality: change them there.
`RadarChart` and the sliders change the same `VoiceFacetViewModel`.

## A result that is late

A user can refresh while a load still runs. Each load starts a request in `LatestRequest`, and shows its result only if it
is still the latest (`ServersViewModel.RunAsync`).

## Errors

| Failure | What happens |
|---|---|
| Expected: a service refuses or is away (`Errors.IsExpected`) | The page shows `Errors.Describe` and keeps its rows |
| A file that cannot be saved (`Errors.IsFileError`) | The page says so; a settings file only goes to the log |
| Anything else: a bug | The crash log gets it, and the app ends |

## A new project or reference

Ask the maintainer first. Then add the project, with its test project, to the `.slnx`, to `build/Layers.props` and to
`build/rules/approved-references.txt`; the checks fail until all of them agree.
