using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Headless.XUnit;
using Avalonia.Input;
using Avalonia.VisualTree;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;

namespace TTS.ServerManager.App.Tests;

/// <summary>The title bar, the keys and the tray.</summary>
public sealed class MainWindowTests
{
    [AvaloniaFact]
    public async Task The_settings_button_sits_in_line_with_the_caption_buttons_and_opens_the_settings()
    {
        using TestWindow test = await TestWindow.OpenAsync();

        Button settings = test.Find<Button>(b => b.Name == "SettingsButton");
        Point topLeft = settings.TranslatePoint(default, test.Window)!.Value;
        test.Click(settings, new Point(10, 10));

        Assert.Equal(new Size(45, 30), settings.Bounds.Size);
        Assert.Equal(new Point(test.Window.Bounds.Width - 141 - 45, 0), topLeft);
        Assert.Same(test.Main.Settings, test.Dialogs.Settings);
    }

    [AvaloniaFact]
    public async Task F5_loads_the_page_again()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Store.Servers.Add(new ManagedServer("Books", "http://127.0.0.1:8880", Install: null));

        test.Window.KeyPressQwerty(PhysicalKey.F5, RawInputModifiers.None);
        TestWindow.Settle();

        Assert.Single(test.Main.Servers.Rows);
    }

    [AvaloniaFact]
    public async Task The_loading_bar_shows_while_the_page_loads()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        ProgressBar bar = test.Window.GetVisualDescendants().OfType<ProgressBar>().Single(b => b.Name == "LoadingBar");
        Assert.False(bar.IsEffectivelyVisible);
        var gate = new TaskCompletionSource();
        test.Services.Store.Gate = gate.Task;

        Task load = test.Main.RefreshCommand.ExecuteAsync(null);
        Assert.True(bar.IsEffectivelyVisible);
        gate.SetResult();
        await load;

        Assert.False(bar.IsEffectivelyVisible);
    }

    [AvaloniaFact]
    public async Task The_close_button_leaves_the_app_in_the_tray_and_the_icon_opens_the_window_again()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        bool isClosed = false;
        test.Window.Closed += (_, _) => isClosed = true;
        using TrayIcon icon = Tray.Create(test.Window, test.Main, () => { });

        test.Window.Close();
        Assert.False(test.Window.IsVisible);
        Assert.False(isClosed);

        ClickMenu(icon, "Open TTS Server Manager");
        Assert.True(test.Window.IsVisible);
    }

    [AvaloniaFact]
    public async Task Without_the_tray_setting_the_close_button_closes_the_window()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        bool isClosed = false;
        test.Window.Closed += (_, _) => isClosed = true;
        test.Main.Settings.RunsInTray = false;

        test.Window.Close();

        Assert.True(isClosed);
    }

    [AvaloniaFact]
    public async Task Exit_in_the_tray_menu_ends_the_app()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        int exits = 0;
        using TrayIcon icon = Tray.Create(test.Window, test.Main, () => exits++);

        ClickMenu(icon, "Exit");

        Assert.Equal(1, exits);
    }

    [AvaloniaFact]
    public async Task Another_program_can_end_the_app_only_while_the_window_is_closed()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Assert.Equal(AppReply.Refused, AppMessages.Answer(AppMessage.Exit, test.Window, test.Main));

        test.Window.Hide();
        Assert.Equal(AppReply.Done, AppMessages.Answer(AppMessage.Exit, test.Window, test.Main));

        Assert.Equal(AppReply.Done, AppMessages.Answer(AppMessage.Show, test.Window, test.Main));
        Assert.True(test.Window.IsVisible);
        Assert.Equal(AppReply.Refused, AppMessages.Answer((AppMessage)99, test.Window, test.Main));
    }

    [AvaloniaFact]
    public async Task The_tray_shows_a_server_that_another_program_started()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        using TrayIcon icon = Tray.Create(test.Window, test.Main, () => { });
        Assert.Equal("TTS Server Manager\nNo server runs", icon.ToolTipText);
        test.Services.Store.Servers.Add(new ManagedServer("Voices", "http://127.0.0.1:8880", InstallMethod.Wsl) { Model = "Qwen/Base" });
        test.Services.Platform.Speech.Models["http://127.0.0.1:8880"] = "Qwen/Base";

        AppMessages.Answer(AppMessage.Refresh, test.Window, test.Main);
        TestWindow.Settle();

        Assert.Equal("TTS Server Manager\nVoices: Running", icon.ToolTipText);
        Assert.Equal("Voices: Running", Assert.IsType<NativeMenuItem>(icon.Menu?.Items[0]).Header);
    }

    private static void ClickMenu(TrayIcon icon, string header) =>
        icon.Menu!.Items.OfType<NativeMenuItem>().Single(i => i.Header == header).Command!.Execute(null);
}
