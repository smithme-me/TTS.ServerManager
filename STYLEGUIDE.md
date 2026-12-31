# Style guide

Every rule here has a tag. `[enforced: <check>]` names the check that fails the build or a test: a rule ID, a test class or
test (`ClassName.Test_name`), a build target, or a script. `[advisory]` means no check exists yet; review catches it. When
a review finds the same advisory rule broken twice, make it a check, then change its tag.

Every check runs in `pwsh build/Check.ps1`. Most style errors fix themselves: `dotnet format TTS.ServerManager.slnx`.

| Where | What |
|---|---|
| `build/CodeRules.props` | The strict build: each compiler, .NET (CAxxxx), style (IDExxxx), Sonar (Sxxxx) and NuGet audit warning is an error |
| `build/rules/CodeRules.globalconfig` | The severity of each rule. The root `.editorconfig` lowers a rule, with a reason on its line |
| `build/banned/` | The banned APIs (RS0030), 1 file for each subject. `Directory.Build.props` selects the sets of each layer |
| `tests/CodeRules.Tests/Rules/RuleList.cs` | The rules that need only the syntax (MVxxxx, RAxxxx), each with its message |
| `build/rules/exceptions.txt` | The files where an MV or RA rule is off, each with a reason |
| `tests/TTS.ServerManager.Architecture.Tests` | The rules of this app: its layers, its build settings and its agent setup |

## Suppressions

- Never turn off a warning in code: no `#pragma warning disable`, `[SuppressMessage]` or `NOSONAR`. [enforced: MV1401, MV1402, MV1403]
- Never turn off an InspectCode finding in code or XAML: no `ReSharper disable`. [enforced: MV1403, SuppressionTests.Views_turn_off_no_inspection]
- A rule that is wrong for this code is turned off in `.editorconfig` or `build/rules/exceptions.txt`, for the smallest path, with a reason on the same line. [enforced: BuildSettingsTests.A_lowered_severity_has_a_reason_on_its_line, SuppressionTests.Every_lowered_inspection_in_editorconfig_says_why, RuleExceptionTests]
- Only the root `.editorconfig` and `build/rules/` set analyzer rules, and only `build/CodeRules.props` sets the build checks. [enforced: BuildSettingsTests, SuppressionTests.Build_settings_that_weaken_the_checks_are_only_in_the_rule_props, SuppressionTests.Props_keep_the_checks_on, SuppressionTests.No_reference_turns_off_a_warning]
- Banned APIs reach every project, and no severity file turns RS0030 or S4462 off. [enforced: SuppressionTests.Each_layer_gets_its_banned_APIs, BuildSettingsTests]
- InspectCode reports no findings. [enforced: Inspect-Code.ps1]

## Docs

- The code and the tests are the spec. A doc line that repeats code links to the code or a test, or is deleted. [advisory]
- Every relative link, every tag here and every test name in the docs is real. [enforced: DocsTests]
- AGENTS.md stays short and links every guide. [enforced: DocsTests.Agents_md_is_short, DocsTests.Agents_md_links_each_guide_in_docs]
- The reason for a change goes in its commit message or pull request description, not in a new doc. [advisory]

## Protected paths

- Only the maintainer changes a path in `build/protected-paths.txt`. [enforced: Check.ps1, AgentSetupTests.Protected_paths_exist, AgentSetupTests.Agents_md_lists_the_protected_paths]
- Agent tool folders and local settings are never committed, except the 2 files with the turn-end hooks. [enforced: Check.ps1, AgentSetupTests.Agent_tool_folders_are_ignored_by_git, AgentSetupTests.The_turn_end_hooks_run_the_check_script]

## Layout and naming

- Braces on every `if`, `else`, `for`, `foreach`, `while`, `do`, `using` and `lock` body, also for one line. [enforced: IDE0011]
- `var` only when the right-hand side shows the type (`new`, a cast, `as`); an explicit type otherwise. [enforced: IDE0007, IDE0008]
- Private fields are `_camelCase`, private static fields `s_camelCase`, constants `PascalCase`. [enforced: IDE1006]
- A method marked `async` ends with `Async`; tests do not. [enforced: IDE1006]
- A method that returns a task without the `async` keyword also ends with `Async`. [advisory]
- File-scoped namespaces, and a namespace matches its folder. [enforced: IDE0161, IDE0130]
- One top-level type in each file, named for it: `Check.cs`, `Check{T}.cs` for a generic type, and `Check.Part.cs` for a part. A type nested in another type stays in that type's file. [enforced: MV1108, RA0005]
- Accessibility modifiers on every member; fields that are not reassigned are `readonly`; no `this.`. [enforced: IDE0040, IDE0044, IDE0003]
- A type of the app project is `internal`. [enforced: CA1515]
- No extension methods: call a plain static or instance method, so the call shows where the method comes from. [enforced: RA0006]
- `string` and `int`, not `String` and `Int32`. [enforced: IDE0049]
- No unused usings, private members, parameters or assignments. [enforced: IDE0005, IDE0051, IDE0052, IDE0059, IDE0060]
- 4-space indent, Allman braces, CRLF line endings. [enforced: IDE0055]
- An expression body only when it fits on one line; a switch expression where a switch only maps values. [enforced: IDE0022, IDE0025, IDE0066]
- String comparisons and formatting state the culture or comparison. [enforced: CA1305, CA1307, CA1309, CA1310]
- Lines of 150 characters at most, methods of 80 lines, files of 1000 lines. [enforced: S103, S138, S104]
- Nesting 3 deep at most; cognitive complexity 15 at most. [enforced: S134, S3776]
- Code over a limit is split or pruned, never compressed to fit. [advisory]
- No `TODO` comments and no commented-out code: finish the work, or make it a work item. [enforced: S1135, S125]
- An exception is not logged and then thrown again: the handler that catches it logs it. [enforced: S2139]

## Readability

- A condition has at most 3 parts joined by `&&` or `||`. [enforced: MV1101]
- A condition does not mix `&&` with `||`, and does not negate a group. [enforced: MV1102, MV1103]
- No `else` after a block that returns, throws, continues or breaks. [enforced: MV1104]
- `true`, `false` and `null` arguments are named when a call has more than one argument. [enforced: MV1105]
- No parameter has a default value: the caller passes it, or an overload shows the short form. [enforced: MV1110]
- A condition in an expression body fits on one line; a longer one goes into a block body. [enforced: MV1106]
- An XML doc `<summary>` has at most 3 lines: the intent, and any surprising contract such as "fails soft". [enforced: MV1107]
- Comments say why, never what. No design essays above a class. [advisory]
- A blank line after a block, and around a declaration that spans lines. [enforced: MV1208]
- A blank line between type members when one of them spans lines. [enforced: MV1209]

## Async

- Never block on a task: no `.Result`, `.Wait()` or `GetAwaiter().GetResult()`. [enforced: S4462, MV1301, RS0030]
- No `async void`, also not for an event handler: the handler is a plain `void` method that calls `EventTask.FireAndForget`. [enforced: S3168, MV1303]
- No async lambda on an event: it is an `async void` that does not show. [enforced: MV1302]
- Pass a `CancellationToken` on to each method that takes one, and use the async overload in async code. [enforced: CA2016, CA1849, S6966]
- A result that arrives after the user moved on is dropped: use `LatestRequest`. [enforced: ServersTests.An_answer_that_arrives_after_a_newer_load_is_dropped]

## Services

- Time comes from the injected `TimeProvider`, and an HTTP client from `IHttpClientFactory`. [enforced: RS0030]
- Settings come from `SettingsStore`, never from environment variables. [enforced: RS0030]
- A view model gets its services in the constructor, through `IAppServices` and `IDialogs`. It never opens a window. [enforced: LayerTests.Only_the_app_uses_avalonia]
- Only `AppServices` reads `AppPaths`. [enforced: LayerTests.View_models_get_data_paths_only_through_app_services]

## Structure

- Project references follow `build/Layers.props`. A new project, reference or package is an architecture decision: the maintainer adds it to `build/rules/approved-references.txt`. [enforced: ValidateLayers, LayerTests.References_only_the_layers_below_it, LayerTests.Every_project_has_a_layer_rule, ProjectTests.Each_package_and_project_reference_is_approved]
- Each project in `src` has a test project with the same name and `.Tests`, which sees its internal types. [enforced: ProjectTests.Each_project_has_its_test_project_which_sees_its_internal_types]
- Only the executable and its tests pick a platform implementation. [enforced: ValidateLayers, LayerTests.Only_executables_and_their_tests_pick_a_platform_implementation]
- An OS difference is a member on `IPlatform`: only the platform projects check the OS, start a process or call a Windows API. [enforced: RS0030, SuppressionTests.Only_the_platform_implementations_use_the_OS_APIs, LayerTests.Only_the_platform_projects_use_the_OS]
- Only the Data layer uses the network. [enforced: RS0030, SuppressionTests.Only_the_data_layer_uses_the_network_APIs]
- The app uses no Core or Data type. [enforced: LayerTests.App_uses_the_lower_layers_only_through_the_view_models]
- A source file is linked only from `tests/Shared`. [enforced: LayerTests.Links_source_files_only_from_the_shared_test_folder]
- No `global using`: each file shows what it depends on. [enforced: MV1404]
- Views use compiled bindings (`x:DataType`). Code-behind does only view work that a binding cannot do: the window look, focus and keys, a click whose effect depends on where it lands, and scrolling. It holds no state. [advisory]
- No package that needs reflection: the app is published with native AOT. [advisory]

## Anti-slop

C# versions of the [anti-slop](https://github.com/dmmulroy/anti-slop) lint rules. They reject code that claims more than
it checks. The sender of an event handler and the two methods of a converter keep the `object?` that Avalonia gives them.

- No `object` or `dynamic` in a signature, field or local: parse untyped data at the boundary into a named type. [enforced: MV1201]
- JSON goes into a record through a source-generated `JsonSerializerContext`, never a read by property name. [enforced: RA0004]
- No anonymous objects in `src`: a request or response body is a named record. [enforced: MV1202]
- No cast of a cast, and no `Unsafe`. [enforced: MV1203, RS0030]
- No null-forgiving `!` in `src`: fix the nullable type, or throw with a message that names the value. [enforced: MV1204]
- No reflection calls and no type lookup by name. [enforced: RS0030, MV1206]
- A collection does not copy itself to grow, and a string does not grow with `+=` in a loop. [enforced: MV1205, S1643]
- No `Aggregate`: a loop, or `Sum`, `Max` or `ToDictionary`, shows the work. [enforced: MV1207]
- Tests use fakes behind real seams, never a mocking library. [enforced: BuildSettingsTests.Tests_use_fakes_and_no_mocking_library]

## Errors

- The Data layer throws only `DataException`, `HttpRequestException` and `OperationCanceledException` for a failure that a user can meet. `Errors.IsExpected` catches these; any other exception is a bug and reaches the crash log. [enforced: ServersTests.Each_expected_failure_has_its_message, ServersTests.A_bug_is_not_hidden_as_an_error_message]
- A part that the page does not need fails soft, and its doc comment says so. [advisory]
- A message that goes to the user or the log holds no secret. [advisory]
- If the app gets an `ILogger`: log only through `[LoggerMessage]`, with the names in `build/rules/approved-log-names.txt`. [enforced: RA0007, RA0008]

## Security

- A secret goes to `IPlatform.Secrets` only, never to the settings or the log. [advisory]
- A secret is encrypted at rest, or in memory only. [enforced: WindowsPlatformTests.The_secret_file_is_encrypted]
- A secret name cannot leave the folder of the secrets. [enforced: WindowsPlatformTests.A_name_that_could_leave_the_folder_is_refused]
- A value from outside is escaped or checked before it goes into an address, a path or a query. [advisory]
- Start a process with `ProcessStartInfo` and `ArgumentList`, never with one command string. [enforced: RS0030]
- No package with a known vulnerability. [enforced: NuGetAudit]

## Tests

- Test classes are `sealed`. [enforced: MV1109]
- A test name is a sentence about the behaviour, with underscores: `A_failed_load_says_why_and_keeps_the_rows`. [enforced: RA0009]
- Arrange, act, assert, with a blank line between them. [advisory]
- No network, no real service and no real user folder: use the fakes in `tests/Shared`, and a temporary folder that the test deletes. [advisory]
- A code change gets tests for the behaviour that it adds or changes. A bug fix gets a test that fails without the fix. [advisory]
- Input from a service, a file or the user gets tests for unusual and hostile values. [advisory]
