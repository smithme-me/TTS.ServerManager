using TTS.ServerManager.Data;

namespace TTS.ServerManager.ViewModels.Tests;

public sealed class MainViewModelTests : IDisposable
{
    private readonly FakeServices _services = new();

    public void Dispose() => _services.Dispose();

    [Fact]
    public async Task Start_and_refresh_load_the_page()
    {
        var main = new MainViewModel(_services, new FakeDialogs());

        await main.StartCommand.ExecuteAsync(null);
        Assert.True(main.Servers.IsEmpty);

        _services.Store.Servers.Add(new ManagedServer("Books", "http://127.0.0.1:8880", Install: null));
        await main.RefreshCommand.ExecuteAsync(null);
        Assert.Single(main.Servers.Rows);
    }

    [Fact]
    public async Task The_settings_open_in_a_dialog()
    {
        var dialogs = new FakeDialogs();
        var main = new MainViewModel(_services, dialogs);

        await main.OpenSettingsCommand.ExecuteAsync(null);

        Assert.Same(main.Settings, dialogs.Settings);
    }
}
