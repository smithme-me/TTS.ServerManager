# Tests

| Project | Style |
|---|---|
| `Data.Tests` | A source over fakes. For HTTP, a handler that answers from memory |
| `Core.Tests` | Pure functions, and the settings in a temporary folder |
| `ViewModels.Tests` | View models over `FakeServices` and `FakeDialogs` |
| `App.Tests` | The real windows on Avalonia's headless platform, with `TestWindow` |
| `Platform.Tests` | The code that is the same on each OS, in a temporary folder |
| `Platform.Windows.Tests`, `.Mac.Tests`, `.Linux.Tests` | The real APIs of that OS, in a temporary folder |
| `Architecture.Tests` | The layers and the build settings, over the files of the repository |
| `CodeRules.Tests` | The MV and RA rules of STYLEGUIDE.md, over the source files. It is not in the solution: `build/Check.ps1` runs it |

- `tests/Shared` has the fakes. The test projects link them, so each fake exists once.
- A fake has a property for each failure, such as `FakeServerStore.Error`, and `Gate` to decide when an answer arrives.
- Each test makes its own objects. A test that writes files deletes its folder in `Dispose`.
- `App.Tests` uses xUnit 3.2, because the Avalonia test package does not support 4. The other projects use xUnit 4.

## A test of a view

```csharp
using TestWindow test = await TestWindow.OpenAsync();

test.Click(test.Find<Button>(b => b.Name == "SettingsButton"), new Point(10, 10));

Assert.Same(test.Main.Settings, test.Dialogs.Settings);
```

Give a control a `Name` when a test must find it. After a change that the test makes itself, call `TestWindow.Settle()`.

## Run one test

```
dotnet test --project tests/TTS.ServerManager.ViewModels.Tests -- --filter-method "*A_failed_load*"
```
