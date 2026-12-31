# Add a feature

The Servers page goes through every layer: `IServerStore`, `ServerRules`, `ServersViewModel`, `ServersView`. Use it as the
pattern.

## A page

1. **Data:** add the records and an interface at the root of `TTS.ServerManager.Data`, and the implementation in a folder. Add it to
   `DataClients`. Tests: `TTS.ServerManager.Data.Tests`.
2. **Core:** add the rules as pure functions. Tests: `TTS.ServerManager.Core.Tests`.
3. **ViewModels:** add a folder with the view model. Its constructor is `internal` and takes the source and `IDialogs`.
   Catch only `Errors.IsExpected`, and use `LatestRequest` for each load. Add a property to `MainViewModel`. Add a fake to
   `tests/Shared/Data`. Tests: `TTS.ServerManager.ViewModels.Tests`.
4. **App:** add a `UserControl` with `x:DataType`, and a `TabItem` in `MainWindow.axaml`. Tests: `TTS.ServerManager.App.Tests`,
   with `TestWindow`.

## A table

Copy the `ServersHeader` grid and the `ListBox` in `ServersView.axaml`:

- The header grid has the `ColumnDefinition`s, a `SortHeader` in each column, and a `GridSplitter` with the class `column`
  in each column that can resize.
- Each row is a `Grid` with `views:TableColumns.Header="{Binding #ServersHeader}"`, so that the rows follow the header.
- The view model has a `TableSort<T>` with a key for each column.

## A dialog

1. Add a view model with `public event EventHandler? RequestClose`. It raises the event when it is done.
2. Add a window with the classes `chrome childWindow`, a `Border` with the class `childTitleBar`, and
   `WindowTheming.Apply(this)` in its constructor (`AddServerWindow`). Close it on
   `RequestClose`.
3. Add a method to `IDialogs`, `Dialogs` and `FakeDialogs`.

## A setting

1. Add a property with an initial value to `AppSettings`. A file from an older version gets the default.
2. Add a property to `SettingsViewModel` that limits the value and calls `Save`.
3. Add the control to a tab of `SettingsWindow.axaml`.
4. Add a test to `SettingsTests` with a value that is out of range in the file.

A secret is not a setting: use `IPlatform.Secrets`.

## An OS feature

1. Add a member to `IPlatform`, or to an interface of its own that `IPlatform` gives.
2. Implement it in the 3 OS projects. Where an OS does not have it, give the safe answer, not an exception.
3. Add it to `FakePlatform`.

## A web service

`HttpClient` is permitted in `TTS.ServerManager.Data` only, and it comes from `IHttpClientFactory`: `new HttpClient` fails the
build. The package `Microsoft.Extensions.Http` has the factory; ask the maintainer to approve it. Read JSON into records with
a source-generated `JsonSerializerContext`.
Test it with a `HttpMessageHandler` that answers from memory, never with the network.
