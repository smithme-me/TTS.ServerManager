# Publish

On Windows, use a Visual Studio developer prompt, which has the linker:

```
dotnet publish src/TTS.ServerManager.App -r win-x64 -c Release
dotnet publish src/TTS.ServerManager.CLI -r win-x64 -c Release
```

The result of the app is one native `.exe` with its native libraries, in `src/TTS.ServerManager.App/bin/Release/net10.0/win-x64/publish`.
The command is one `.exe`, in the same folder of its project. Put both in one folder: `tray start` looks for the app there. Use
`linux-x64` or `osx-arm64` on those systems: native AOT does not build for another OS.

## Release

1. Change `Version` in `src/Directory.Build.props`. It is the only place: the programs, the package and the tag get it from there.
2. Push the change to `main`.
3. On GitHub, open **Actions**, **Release**, and press **Run workflow** with **publish** selected.
4. Approve the run in the environment `release`, after its tests pass.

The workflow runs the checks, publishes for each OS, and uses the package in a new project. After the approval it publishes to
nuget.org, and makes the tag, such as `v1.2.3`, and the GitHub release. A version on nuget.org is permanent. If only the last job
fails, use **Re-run failed jobs**. Without **publish**, the run only makes and tests the package.

`packaging/` has the package, and `global.json` has the SDK for every machine: a new SDK can have
new warnings, which fail the build.

## Rules

- The publish has no AOT or trim warning. The build already reports most of them (`IsAotCompatible`).
- JSON uses a source-generated `JsonSerializerContext`, such as `SettingsJsonContext`.
- Bindings are compiled: each view and each template has an `x:DataType`.
- Before you add a package, publish with it and start the app. A package that needs reflection can build well and fail at
  run time.
- `NuGetAudit` fails the build for a package with a known vulnerability. `nuget.config` uses nuget.org only.
