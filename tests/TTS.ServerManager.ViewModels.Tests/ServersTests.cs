using TTS.ServerManager.Core.Servers;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.Tests;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.ViewModels.Tests;

/// <summary>The servers page and its two dialogs.</summary>
public sealed class ServersTests
{
    private static readonly ManagedServer s_books = new("Books", "http://127.0.0.1:8880", Install: null);
    private static readonly ManagedServer s_archive = new("Archive", "http://127.0.0.1:9000", InstallMethod.Docker);

    private static readonly ManagedServer s_voices = new("Voices", "http://127.0.0.1:8880", InstallMethod.Wsl)
    {
        Model = "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign",
        MemoryPercent = 80,
    };

    private static readonly ManagedServer s_clone = new("Clone", "http://127.0.0.1:8881", InstallMethod.Wsl)
    {
        Model = "Qwen/Qwen3-TTS-12Hz-1.7B-Base",
        MemoryPercent = 80,
    };

    private readonly FakeServerStore _store = new();
    private readonly FakeSpeechApi _speech = new();
    private readonly InstantTime _time = new();
    private readonly FakeServerHosts _hosts;
    private readonly FakeDialogs _dialogs = new();

    public ServersTests() => _hosts = new FakeServerHosts(_speech);

    private ServersViewModel Create() => new(
        _store, _hosts, new ServerControl(_speech, _hosts, _time, () => Task.CompletedTask),
        new SpeechTools(_speech, new FakeSounds(), new FakePlayer(), _dialogs));

    private async Task<ServersViewModel> LoadedAsync(params ManagedServer[] servers)
    {
        _store.Servers.AddRange(servers);
        ServersViewModel page = Create();
        await page.LoadCommand.ExecuteAsync(null);
        return page;
    }

    private static string[] Names(ServersViewModel page) => [.. page.Rows.Select(r => r.Name)];

    [Fact]
    public async Task Without_servers_the_page_offers_the_first_one()
    {
        ServersViewModel page = Create();
        Assert.False(page.IsEmpty);
        Assert.False(page.AddCommand.CanExecute(null));

        await page.LoadCommand.ExecuteAsync(null);

        Assert.True(page.IsEmpty);
        Assert.True(page.AddCommand.CanExecute(null));
        Assert.True(page.CreateCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_existing_server_is_saved_and_selected()
    {
        ServersViewModel page = await LoadedAsync();
        _dialogs.OnAdd = dialog =>
        {
            (dialog.Name, dialog.Address) = (" Books ", "127.0.0.1:8880/");
            dialog.ConfirmCommand.Execute(null);
        };

        await page.AddCommand.ExecuteAsync(null);

        Assert.Equal([s_books], _store.Servers);
        Assert.Equal("Books", page.Selected?.Name);
        Assert.Equal("Existing server", page.Selected?.Kind);
        Assert.Null(page.Selected?.Problem);
        Assert.Equal(0, _hosts.Checks);
        Assert.False(page.IsEmpty);
    }

    [Fact]
    public async Task A_new_server_gets_a_free_port_and_the_first_method_that_is_ready()
    {
        ServersViewModel page = await LoadedAsync(s_books);
        _dialogs.OnSetUp = dialog =>
        {
            dialog.Name = "Voices";
            dialog.ConfirmCommand.Execute(null);
        };

        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal([s_books, s_voices with { Address = "http://127.0.0.1:8881" }], _store.Servers);
        Assert.Equal("WSL", page.Selected?.Kind);
        Assert.Equal("vLLM-Omni 0.34.0", page.Selected?.Version);
        Assert.Null(page.Selected?.Problem);
        Assert.False(page.InstallCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_dialog_that_the_user_cancels_changes_nothing()
    {
        ServersViewModel page = await LoadedAsync(s_books);
        _dialogs.OnAdd = dialog =>
        {
            (dialog.Name, dialog.Address) = ("Voices", "127.0.0.1:8881");
            dialog.CancelCommand.Execute(null);
        };

        await page.AddCommand.ExecuteAsync(null);
        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal([s_books], _store.Servers);
    }

    [Fact]
    public void The_dialog_for_an_existing_server_says_what_is_wrong_after_the_user_types()
    {
        var dialog = new AddServerViewModel([s_books]);
        Assert.Null(dialog.NameError);
        Assert.Null(dialog.AddressError);
        Assert.False(dialog.ConfirmCommand.CanExecute(null));

        (dialog.Name, dialog.Address) = ("BOOKS", "http://127.0.0.1:8880");
        Assert.NotNull(dialog.NameError);
        Assert.NotNull(dialog.AddressError);
        Assert.False(dialog.ConfirmCommand.CanExecute(null));

        (dialog.Name, dialog.Address) = ("Voices", "http://127.0.0.1:8881");
        Assert.Null(dialog.NameError);
        Assert.Null(dialog.AddressError);
        Assert.True(dialog.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_method_that_becomes_ready_shows_after_a_new_check_and_keeps_the_choice()
    {
        var dialog = new ServerSetupViewModel([], old: null, _hosts) { Name = "Voices" };
        await dialog.CheckCommand.ExecuteAsync(null);
        Assert.Equal([false, true], dialog.Options?.Select(o => o.IsReady));
        _hosts.Options[0] = new InstallOption(InstallMethod.Docker, InstallState.Ready, Version: null);

        await dialog.CheckCommand.ExecuteAsync(null);

        Assert.Equal([true, true], dialog.Options?.Select(o => o.IsReady));
        Assert.Equal("WSL", dialog.Selected?.Name);
    }

    [Theory]
    [InlineData("0.34.0", "WSL")]
    [InlineData(null, "Docker")]
    public async Task The_first_choice_is_a_method_that_already_has_the_install(string? versionInWsl, string expected)
    {
        _hosts.Options[0] = new InstallOption(InstallMethod.Docker, InstallState.Ready, Version: null);
        _hosts.Options[1] = new InstallOption(InstallMethod.Wsl, InstallState.Ready, versionInWsl);
        var dialog = new ServerSetupViewModel([], old: null, _hosts);

        await dialog.CheckCommand.ExecuteAsync(null);

        Assert.Equal(expected, dialog.Selected?.Name);
    }

    [Fact]
    public async Task Without_a_method_that_is_ready_there_is_no_new_server()
    {
        _hosts.Options[1] = new InstallOption(InstallMethod.Wsl, InstallState.Missing, Version: null);
        var dialog = new ServerSetupViewModel([], old: null, _hosts) { Name = "Voices" };

        await dialog.CheckCommand.ExecuteAsync(null);

        Assert.Null(dialog.Selected);
        Assert.False(dialog.HasNoOptions);
        Assert.False(dialog.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_OS_that_cannot_run_a_server_says_so()
    {
        _hosts.Options.Clear();
        var dialog = new ServerSetupViewModel([], old: null, _hosts);
        Assert.False(dialog.HasNoOptions);

        await dialog.CheckCommand.ExecuteAsync(null);

        Assert.True(dialog.HasNoOptions);
    }

    [Theory]
    [InlineData(InstallMethod.Docker, InstallState.Stopped, null, "Start Docker", "Docker is stopped")]
    [InlineData(InstallMethod.Docker, InstallState.Missing, null, "not installed", "Docker is missing")]
    [InlineData(InstallMethod.Wsl, InstallState.Missing, null, "wsl --install", "WSL is missing")]
    [InlineData(InstallMethod.Wsl, InstallState.Ready, null, "Installs vLLM-Omni", "Not installed")]
    [InlineData(InstallMethod.Wsl, InstallState.Ready, "0.33.0", "Uses vLLM-Omni 0.33.0", null)]
    public void Each_state_of_a_method_has_its_text(InstallMethod method, InstallState state, string? version, string part, string? problem)
    {
        var option = new InstallOption(method, state, version);

        Assert.Contains(part, new InstallOptionViewModel(option).Description, StringComparison.Ordinal);
        Assert.Equal(problem, new ServerViewModel(s_archive, option, status: null).Problem);
    }

    [Fact]
    public async Task A_new_server_without_an_install_opens_the_install_dialog()
    {
        _hosts.Options[1] = new InstallOption(InstallMethod.Wsl, InstallState.Ready, Version: null);
        ServersViewModel page = await LoadedAsync();
        _dialogs.OnSetUp = dialog =>
        {
            dialog.Name = "Voices";
            dialog.ConfirmCommand.Execute(null);
        };
        string? before = null;
        _dialogs.OnInstallAsync = dialog =>
        {
            before = page.Selected?.Problem;
            return dialog.InstallCommand.ExecuteAsync(null);
        };

        await page.CreateCommand.ExecuteAsync(null);

        Assert.Equal("Not installed", before);
        Assert.Null(page.Selected?.Problem);
        Assert.Equal("Voices", page.Selected?.Name);
    }

    [Fact]
    public async Task One_install_is_for_all_servers_of_the_method()
    {
        _hosts.Options[0] = new InstallOption(InstallMethod.Docker, InstallState.Ready, Version: null);
        ServersViewModel page = await LoadedAsync(s_books, s_archive, s_archive with { Name = "Second", Address = "http://127.0.0.1:9001" });
        Assert.Equal([null, "Not installed", "Not installed"], page.Rows.Select(r => r.Problem));
        page.Selected = page.Rows[0];
        Assert.False(page.InstallCommand.CanExecute(null));
        page.Selected = page.Rows[1];
        _dialogs.OnInstallAsync = dialog => dialog.InstallCommand.ExecuteAsync(null);

        await page.InstallCommand.ExecuteAsync(null);

        Assert.All(page.Rows, r => Assert.Null(r.Problem));
        Assert.Equal([null, "vLLM-Omni 0.34.0", "vLLM-Omni 0.34.0"], page.Rows.Select(r => r.Version));
        Assert.False(page.InstallCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_install_that_fails_shows_its_lines_and_can_start_again()
    {
        var dialog = new InstallViewModel(InstallMethod.Wsl, _hosts);
        _hosts.OnInstallAsync = (onLine, _) =>
        {
            onLine("Resolved 263 packages");
            onLine("The disk is full.");
            return Task.FromResult(false);
        };

        await dialog.InstallCommand.ExecuteAsync(null);

        Assert.Equal("Resolved 263 packages\nThe disk is full.\n", dialog.Log);
        Assert.Contains("failed", dialog.Outcome, StringComparison.Ordinal);
        Assert.True(dialog.InstallCommand.CanExecute(null));

        _hosts.OnInstallAsync = (_, _) => Task.FromResult(true);
        await dialog.InstallCommand.ExecuteAsync(null);

        Assert.Equal("", dialog.Log);
        Assert.False(dialog.InstallCommand.CanExecute(null));
    }

    [Fact]
    public async Task An_install_that_the_user_stops_is_not_an_error()
    {
        var dialog = new InstallViewModel(InstallMethod.Wsl, _hosts);
        _hosts.OnInstallAsync = async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return true;
        };
        Task install = dialog.InstallCommand.ExecuteAsync(null);

        dialog.InstallCancelCommand.Execute(null);
        await install;

        Assert.Contains("stopped", dialog.Outcome, StringComparison.Ordinal);
        Assert.False(dialog.IsDone);
    }

    [Fact]
    public async Task Remove_asks_first_and_then_removes_the_server()
    {
        ServersViewModel page = await LoadedAsync(s_books, s_archive);
        Assert.False(page.RemoveCommand.CanExecute(null));
        page.Selected = page.Rows[0];
        _dialogs.Confirm = false;
        await page.RemoveCommand.ExecuteAsync(null);
        Assert.Equal(2, _store.Servers.Count);
        _dialogs.Confirm = true;

        await page.RemoveCommand.ExecuteAsync(null);

        Assert.Equal([s_archive], _store.Servers);
        Assert.Equal(["Archive"], Names(page));
        Assert.Equal(2, _dialogs.Confirmations.Count);
    }

    [Fact]
    public async Task Copy_takes_the_address_of_the_selection()
    {
        ServersViewModel page = await LoadedAsync(s_books);
        Assert.False(page.CopyAddressCommand.CanExecute(null));
        page.Selected = page.Rows[0];

        page.CopyAddressCommand.Execute(null);

        Assert.Equal(["http://127.0.0.1:8880"], _dialogs.Copied);
    }

    [Fact]
    public async Task A_column_sorts_up_then_down_then_not_at_all_and_keeps_the_selection()
    {
        ServersViewModel page = await LoadedAsync(s_books, s_archive);
        page.Selected = page.Rows[0];

        page.NameColumn.SortCommand.Execute(null);
        Assert.Equal(["Archive", "Books"], Names(page));
        page.AddressColumn.SortCommand.Execute(null);
        page.AddressColumn.SortCommand.Execute(null);
        Assert.Equal(["Archive", "Books"], Names(page));
        page.AddressColumn.SortCommand.Execute(null);

        Assert.Equal(["Books", "Archive"], Names(page));
        Assert.Equal("Books", page.Selected?.Name);
    }

    [Fact]
    public async Task A_list_that_cannot_be_read_blocks_a_save_that_would_lose_it()
    {
        _store.Error = new DataException("The list is damaged.", innerException: null);

        ServersViewModel page = await LoadedAsync();

        Assert.Equal("The list is damaged.", page.Error);
        Assert.False(page.IsEmpty);
        Assert.False(page.AddCommand.CanExecute(null));
        Assert.False(page.CreateCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_failed_save_says_why_and_keeps_the_rows()
    {
        ServersViewModel page = await LoadedAsync(s_books);
        page.Selected = page.Rows[0];
        _store.Error = new DataException("The disk is full.", innerException: null);

        await page.RemoveCommand.ExecuteAsync(null);

        Assert.Equal("The disk is full.", page.Error);
        Assert.Equal(["Books"], Names(page));
        Assert.False(page.IsBusy);
    }

    [Fact]
    public async Task An_answer_that_arrives_after_a_newer_load_is_dropped()
    {
        var gate = new TaskCompletionSource();
        _store.Gate = gate.Task;
        ServersViewModel page = Create();
        Task slow = page.LoadCommand.ExecuteAsync(null);
        Assert.True(page.IsBusy);
        _store.Gate = Task.CompletedTask;
        _store.Servers.Add(s_books);
        await page.LoadCommand.ExecuteAsync(null);

        gate.SetResult();
        await slow;

        Assert.Equal(["Books"], Names(page));
        Assert.False(page.IsBusy);
    }

    [Theory]
    [InlineData(typeof(HttpRequestException), "could not be reached")]
    [InlineData(typeof(TimeoutException), "in time")]
    [InlineData(typeof(TaskCanceledException), null)]
    public async Task Each_expected_failure_has_its_message(Type type, string? part)
    {
        _store.Error = type.Name switch
        {
            nameof(HttpRequestException) => new HttpRequestException("no route"),
            nameof(TimeoutException) => new TaskCanceledException("stopped", new TimeoutException()),
            _ => new TaskCanceledException(),
        };

        ServersViewModel page = await LoadedAsync();

        Assert.Contains(part ?? "", page.Error ?? "", StringComparison.Ordinal);
        Assert.Equal(part is null, page.Error is null);
    }

    [Fact]
    public async Task A_bug_is_not_hidden_as_an_error_message()
    {
        _store.Error = new InvalidOperationException("bug");

        await Assert.ThrowsAsync<InvalidOperationException>(() => Create().LoadCommand.ExecuteAsync(null));
    }

    [Fact]
    public async Task Start_and_stop_change_the_state_of_the_row()
    {
        ServersViewModel page = await LoadedAsync(s_voices);
        page.Selected = page.Rows[0];
        Assert.Equal("Stopped", page.Selected.State);
        Assert.Equal("VoiceDesign 1.7B", page.Selected.Model);
        Assert.False(page.StopCommand.CanExecute(null));

        await page.StartCommand.ExecuteAsync(null);

        Assert.Equal("Running", page.Selected?.State);
        Assert.False(page.StartCommand.CanExecute(null));
        Assert.False(page.EditCommand.CanExecute(null));
        Assert.Equal(new ServerLaunch(8880, "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign", 80), Assert.Single(_hosts.Launches));

        await page.StopCommand.ExecuteAsync(null);

        Assert.Equal("Stopped", page.Selected?.State);
        Assert.Empty(_hosts.Ports);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_start_without_room_on_the_card_asks_before_it_stops_the_other_server(bool confirms)
    {
        ServersViewModel page = await LoadedAsync(s_voices, s_clone);
        page.Selected = page.Rows[0];
        await page.StartCommand.ExecuteAsync(null);
        _dialogs.Confirm = confirms;
        page.Selected = page.Rows[1];

        await page.StartCommand.ExecuteAsync(null);

        Assert.Contains("Stop Voices first", Assert.Single(_dialogs.Confirmations), StringComparison.Ordinal);
        Assert.Equal(confirms ? ["Stopped", "Running"] : ["Running", "Stopped"], page.Rows.Select(r => r.State));
    }

    [Fact]
    public async Task Two_servers_that_share_the_card_run_at_the_same_time()
    {
        ServersViewModel page = await LoadedAsync(s_voices with { MemoryPercent = 45 }, s_clone with { MemoryPercent = 45 });
        page.Selected = page.Rows[0];
        await page.StartCommand.ExecuteAsync(null);
        page.Selected = page.Rows[1];

        await page.StartCommand.ExecuteAsync(null);

        Assert.Empty(_dialogs.Confirmations);
        Assert.Equal(["Running", "Running"], page.Rows.Select(r => r.State));
    }

    [Fact]
    public async Task A_server_that_ends_while_it_starts_shows_the_reason()
    {
        ServersViewModel page = await LoadedAsync(s_voices);
        page.Selected = page.Rows[0];
        _hosts.Log = "loading\nValueError: No available memory for the cache blocks.\n";
        _hosts.OnStart = launch => _hosts.Ports.Remove(launch.Port);

        await page.StartCommand.ExecuteAsync(null);

        Assert.Contains("No available memory", page.Error, StringComparison.Ordinal);
        Assert.Equal("Stopped", page.Selected?.State);
    }

    [Fact]
    public async Task A_stop_while_the_server_starts_is_not_an_error()
    {
        ServersViewModel page = await LoadedAsync(s_voices);
        page.Selected = page.Rows[0];
        _hosts.OnStart = _ => { };
        Task? stop = null;
        _time.OnDelay = _ => stop ??= page.StopCommand.ExecuteAsync(null);

        await page.StartCommand.ExecuteAsync(null);
        await (stop ?? Task.CompletedTask);

        Assert.NotNull(stop);
        Assert.Null(page.Error);
        Assert.Equal("Stopped", page.Selected?.State);
    }

    [Fact]
    public async Task A_server_that_starts_before_the_app_opens_becomes_ready_in_the_list()
    {
        _hosts.Ports.Add(8880);
        List<string> states = [];
        ServersViewModel page = Create();
        _time.OnDelay = _ =>
        {
            states.Add(page.Summary);
            _speech.Models[s_voices.Address] = "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign";
        };
        _store.Servers.Add(s_voices);

        await page.LoadCommand.ExecuteAsync(null);

        Assert.Equal(["Voices: Starting"], states);
        Assert.Equal("Voices: Running", page.Summary);
        Assert.Empty(_hosts.Launches);
    }

    [Fact]
    public async Task The_list_stays_in_use_while_a_server_starts()
    {
        _hosts.Ports.Add(8880);
        List<bool> possible = [];
        ServersViewModel page = Create();
        _time.OnDelay = _ =>
        {
            possible.AddRange([page.LoadCommand.CanExecute(null), page.AddCommand.CanExecute(null), page.CreateCommand.CanExecute(null)]);
            _speech.Models[s_voices.Address] = "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign";
        };
        _store.Servers.Add(s_voices);

        await page.LoadCommand.ExecuteAsync(null);

        Assert.Equal([true, true, true], possible);
    }

    [Fact]
    public async Task Each_kind_of_server_shows_what_the_app_knows()
    {
        ManagedServer old = new("Old", "http://127.0.0.1:8890", InstallMethod.Wsl);
        ManagedServer silent = s_books with { Name = "Silent", Address = "http://10.0.0.5:8880" };
        _speech.Models["http://127.0.0.1:8880"] = "kokoro";
        _speech.Models["http://127.0.0.1:8881"] = "Qwen/Qwen3-TTS-12Hz-1.7B-VoiceDesign";

        ServersViewModel page = await LoadedAsync(s_books, silent, s_clone, old);

        Assert.Equal(["Running", "No answer", "Another model: VoiceDesign 1.7B", "Choose a model"], page.Rows.Select(r => r.State));
        Assert.Equal(["kokoro", "", "Base 1.7B", ""], page.Rows.Select(r => r.Model));
        Assert.Equal([false, false, false, false], page.Rows.Select(r => r.CanStart));
        Assert.Equal([false, false, true, false], page.Rows.Select(r => r.CanStop));
        Assert.Equal([false, false, false, true], page.Rows.Select(r => r.CanEdit));
    }

    [Fact]
    public async Task A_change_keeps_the_values_that_the_user_does_not_touch()
    {
        ManagedServer special = s_voices with { Model = "Someone/A-Model", MemoryPercent = 60 };
        ServersViewModel page = await LoadedAsync(special, s_clone);
        page.Selected = page.Rows[0];
        _dialogs.OnSetUp = dialog =>
        {
            Assert.Equal("Change the server", dialog.Title);
            dialog.Port = "8890";
            dialog.ConfirmCommand.Execute(null);
        };

        await page.EditCommand.ExecuteAsync(null);

        Assert.Equal([special with { Address = "http://127.0.0.1:8890" }, s_clone], _store.Servers);
        Assert.Equal("Voices", page.Selected?.Name);
    }

    [Theory]
    [InlineData("9", false)]
    [InlineData("10", true)]
    [InlineData("95", true)]
    [InlineData("96", false)]
    [InlineData("-50", false)]
    [InlineData("half", false)]
    [InlineData("", false)]
    public async Task The_memory_of_a_server_has_limits(string memory, bool isValid)
    {
        var dialog = new ServerSetupViewModel([], old: null, _hosts) { Name = "Voices", Memory = memory };
        await dialog.CheckCommand.ExecuteAsync(null);

        Assert.Equal(isValid, dialog.MemoryError is null);
        Assert.Equal(isValid, dialog.ConfirmCommand.CanExecute(null));
    }

    [Fact]
    public async Task A_server_can_start_before_the_slow_check_of_the_installs_ends()
    {
        var row = new ServerViewModel(s_voices, install: null, new ServerStatus(ServerState.Stopped, Model: null));
        Assert.True(row.CanStart);

        _hosts.Options[1] = new InstallOption(InstallMethod.Wsl, InstallState.Ready, Version: null);
        ServersViewModel page = await LoadedAsync(s_voices);

        Assert.False(page.Rows[0].CanStart);
        Assert.True(page.Rows[0].NeedsInstall);
    }

    [Fact]
    public async Task A_server_that_another_program_started_can_end_without_an_error_here()
    {
        _hosts.Ports.Add(8880);
        _time.OnDelay = _ => _hosts.Ports.Remove(8880);

        ServersViewModel page = await LoadedAsync(s_voices, s_books with { Address = "http://10.0.0.5:8880" });

        Assert.Null(page.Error);
        Assert.Equal("Stopped", page.Rows[0].State);
        Assert.Equal("No server runs", page.Summary);
    }

    [Fact]
    public async Task The_tab_of_the_selected_server_keeps_its_text_when_the_list_loads_again()
    {
        ServersViewModel page = await LoadedAsync(s_voices, s_clone);
        Assert.Null(page.Speak);
        page.Selected = page.Rows[0];
        page.Page = 1;
        SpeakViewModel? first = page.Speak;
        Assert.NotNull(first);
        first.Text = "Chapter 1";
        await page.StartCommand.ExecuteAsync(null);

        await page.LoadCommand.ExecuteAsync(null);

        Assert.Same(first, page.Speak);
        Assert.False(first.IsStopped);
        Assert.Equal(1, page.Page);
        page.Selected = page.Rows[1];
        Assert.Equal("Use Clone", page.Speak?.Title);
        page.Selected = page.Rows[0];
        Assert.Equal("Chapter 1", page.Speak?.Text);
    }

    [Fact]
    public async Task The_tab_closes_when_its_server_leaves_the_list()
    {
        ServersViewModel page = await LoadedAsync(s_voices);
        page.Selected = page.Rows[0];
        page.Page = 1;
        _store.Servers.Clear();

        await page.LoadCommand.ExecuteAsync(null);

        Assert.Null(page.Speak);
        Assert.Equal(0, page.Page);
    }
}
