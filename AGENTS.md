# Agent instructions

For people and coding agents that change this repository. [README.md](README.md) has the build, run and test
commands. Read the guide that fits the task:

| Guide | Read it when |
|---|---|
| [STYLEGUIDE.md](STYLEGUIDE.md) | Always: the full rules, each with the check that enforces it |
| [docs/architecture.md](docs/architecture.md) | You add a type and must pick its project, or think that you need a new project |
| [docs/add-a-feature.md](docs/add-a-feature.md) | You add a page, a dialog, a setting, a data source or an OS feature |
| [docs/theming.md](docs/theming.md) | You change a color, a style, an icon, a window or a table |
| [docs/testing.md](docs/testing.md) | You write a test |
| [docs/publish.md](docs/publish.md) | You add a package, or publish the app |

## Layers

References go down, never across. `build/Layers.props` lists them, and the build fails on any other reference.

```
App ──> ViewModels ──> Core ──> Data ──> Platform <── Platform.Windows / .Mac / .Linux
```

- Only the Data project uses the network (RS0030). Its public surface is the types at the root of the project: the
  interfaces, the records, the exception and `DataClients`. Keep the rest internal, in a folder for each source.
- Only the platform projects check the OS, start a process or read the environment (RS0030). An OS difference is a
  member on `IPlatform`.
- Core has rules with no input or output, and the settings. Time comes from `TimeProvider` (RS0030 bans `DateTime.Now`).
- View models get services through `IAppServices` and `IDialogs`, never from `AppPaths` or a window.
- App code uses no Core or Data type. Only App uses Avalonia.
- The app is published with native AOT: add no package that needs reflection, and use source-generated JSON.
- A new project, or a new reference between projects, is an architecture decision. Ask first.

## Rules that the checks enforce

The build fails on any warning, on a reference across the layers (`build/Layers.props`) and on a banned API (RS0030,
`build/banned/`). `CodeRules.Tests` fails on the rules that need only the syntax (MVxxxx, RAxxxx), such as a default
parameter value, an extension method, `async void` or a `!`. `TTS.ServerManager.Architecture.Tests` checks the layers of this app.

**If a rule blocks the task, stop and ask the maintainer.** Never change a rule, a banned symbol, a layer, a
severity, a rule test or a suppression to complete a task. These files are for the maintainer only
(`build/protected-paths.txt`):

- `build/`, `Directory.Build.props`, `Directory.Build.targets`, `tests/Directory.Build.props`, `.editorconfig`,
  `.gitattributes`, `.gitignore`
- `tests/TTS.ServerManager.Architecture.Tests/`, `tests/CodeRules.Tests/`
- `.claude/settings.json`, `.codex/hooks.json`: the turn-end hooks, which run `build/Check.ps1`
- `AGENTS.md`, `CLAUDE.md`, `STYLEGUIDE.md`

## Tests

| Change in | Test project |
|---|---|
| Data sources: requests, parsing, files | `TTS.ServerManager.Data.Tests` |
| Rules, settings | `TTS.ServerManager.Core.Tests` |
| View models | `TTS.ServerManager.ViewModels.Tests` |
| The command | `TTS.ServerManager.CLI.Tests` |
| XAML views, styles, converters | `TTS.ServerManager.App.Tests` |
| Error log, secrets in memory, secret names | `TTS.ServerManager.Platform.Tests` |
| One OS | `TTS.ServerManager.Platform.Windows.Tests`, `.Mac.Tests`, `.Linux.Tests` |
| None: the rules of STYLEGUIDE.md, for the maintainer | `TTS.ServerManager.Architecture.Tests`, `CodeRules.Tests` |

- No network and no real service: the tests use the fakes in `tests/Shared`.
- A code change gets tests for the behaviour that it adds or changes. A bug fix gets a test that fails
  without the fix.
- Input from a service, a file or the user gets tests for unusual and hostile values.

## Before a change is complete

1. `pwsh build/Check.ps1 -Full` reports no failure. It runs the rules, the build, the tests, the format check and InspectCode.
   Never pass `-AllowProtected`: it is for the maintainer. Warnings are errors; never suppress one to pass.
2. After a change to the Data layer or a package, publish with native AOT and no warnings
   ([docs/publish.md](docs/publish.md)).

## Files

- UTF-8 without a BOM, CRLF line endings (`.editorconfig`). Shell edits can change the line endings, so check
  the result.
- Comments: few, and only the why. STYLEGUIDE.md has the rules.

## Git

- Never commit, push or merge without the maintainer's approval of that commit. Leave the change in the working
  tree, and say what changed.
