using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using TTS.ServerManager.App.Views;
using TTS.ServerManager.Data;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.App.Tests;

/// <summary>The servers page and the windows of its dialogs.</summary>
public sealed class ServersViewTests
{
    private static readonly ManagedServer s_books = new("Books", "http://127.0.0.1:8880", Install: null);

    private static T Find<T>(Window window, string name) where T : Control => window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);

    [AvaloniaFact]
    public async Task The_empty_page_makes_place_for_the_table_after_the_first_server()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Dialogs.OnAdd = dialog =>
        {
            (dialog.Name, dialog.Address) = ("Books", "http://127.0.0.1:8880");
            dialog.ConfirmCommand.Execute(null);
        };

        test.Click(test.Find<Button>(b => b.Name == "FirstAddButton"), new Point(10, 10));

        Assert.False(Find<StackPanel>(test.Window, "EmptySection").IsEffectivelyVisible);
        Assert.Single(test.RowsOf(test.Header("ServersHeader")));
        Assert.True(test.Find<Button>(b => b.Name == "RemoveButton").IsEffectivelyEnabled);
    }

    [AvaloniaFact]
    public async Task The_rows_follow_the_columns_of_the_header_and_a_column_cannot_be_dragged_away()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Store.Servers.Add(s_books);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        Grid header = test.Header("ServersHeader");
        double before = test.ColumnStarts(header)[1];

        test.DragSplitter(header, 0, -60);
        Assert.Equal(before - 60, test.ColumnStarts(header)[1], 1.0);
        Assert.All(test.RowsOf(header), r => Assert.Equal(test.ColumnStarts(header), test.ColumnStarts(r)));

        test.DragSplitter(header, 0, -2000);
        Assert.True(header.ColumnDefinitions[0].ActualWidth >= 80);
    }

    [AvaloniaFact]
    public async Task A_click_on_a_header_sorts_and_shows_the_arrow()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Store.Servers.AddRange([s_books, new ManagedServer("Archive", "http://127.0.0.1:9000", Install: null)]);
        await test.Main.RefreshCommand.ExecuteAsync(null);
        TestWindow.Settle();
        SortHeader name = test.Find<SortHeader>(h => h.DataContext == test.Main.Servers.NameColumn);

        test.Click(name, new Point(20, name.Bounds.Height / 2));

        Assert.Equal("Archive", test.Main.Servers.Rows[0].Name);
        Assert.Equal("Ascending", name.GetVisualDescendants().OfType<PathIcon>().Single(i => i.IsEffectivelyVisible).Name);
    }

    [AvaloniaFact]
    public async Task The_window_for_an_existing_server_closes_when_the_user_confirms()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        AddServerViewModel? dialog = null;
        test.Dialogs.OnAdd = d => dialog = d;
        await test.Main.Servers.AddCommand.ExecuteAsync(null);
        var window = new AddServerWindow { DataContext = dialog };
        window.Show();
        TestWindow.Settle();
        Button confirm = Find<Button>(window, "ConfirmButton");
        Assert.True(Find<TextBox>(window, "NameBox").IsFocused);
        Assert.False(confirm.IsEffectivelyEnabled);

        Find<TextBox>(window, "NameBox").Text = "Books";
        Find<TextBox>(window, "AddressBox").Text = "127.0.0.1:8880";
        TestWindow.Settle();
        Assert.True(confirm.IsEffectivelyEnabled);
        confirm.Command?.Execute(null);

        Assert.False(window.IsVisible);
    }

    [AvaloniaFact]
    public async Task The_window_for_a_new_server_turns_off_the_methods_that_are_not_ready()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        ServerSetupViewModel? dialog = null;
        test.Dialogs.OnSetUp = d => dialog = d;
        await test.Main.Servers.CreateCommand.ExecuteAsync(null);
        var window = new ServerSetupWindow { DataContext = dialog };

        window.Show();
        TestWindow.Settle();

        ListBoxItem[] items = [.. window.GetVisualDescendants().OfType<ListBoxItem>()];
        Assert.Equal([false, true], items.Select(i => i.IsEffectivelyEnabled));
        Assert.Equal([false, true], items.Select(i => i.IsSelected));
        window.Close();
    }

    [AvaloniaFact]
    public async Task The_install_window_offers_stop_while_it_runs_and_its_close_button_stops_the_install()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        test.Services.Platform.Hosts.Options[1] = new InstallOption(InstallMethod.Wsl, InstallState.Ready, Version: null);
        test.Services.Platform.Hosts.OnInstallAsync = async (onLine, cancellationToken) =>
        {
            onLine("Downloading torch");
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return true;
        };
        test.Services.Store.Servers.Add(new ManagedServer("Voices", "http://127.0.0.1:8881", InstallMethod.Wsl));
        await test.Main.RefreshCommand.ExecuteAsync(null);
        InstallViewModel? dialog = null;
        test.Dialogs.OnInstallAsync = d =>
        {
            dialog = d;
            return Task.CompletedTask;
        };
        test.Main.Servers.Selected = test.Main.Servers.Rows[0];
        await test.Main.Servers.InstallCommand.ExecuteAsync(null);
        var window = new InstallWindow { DataContext = dialog };
        window.Show();
        TestWindow.Settle();
        Assert.False(Find<Button>(window, "StopButton").IsEffectivelyVisible);

        Find<Button>(window, "InstallButton").Command?.Execute(null);
        TestWindow.Settle();
        Assert.True(Find<Button>(window, "StopButton").IsEffectivelyVisible);
        Assert.False(Find<Button>(window, "CloseButton").IsEffectivelyVisible);
        Assert.Contains("Downloading torch", Find<SelectableTextBlock>(window, "LogText").Text, StringComparison.Ordinal);

        window.Close();
        TestWindow.Settle();

        Assert.False(dialog?.InstallCommand.IsRunning);
        Assert.Contains("stopped", dialog?.Outcome, StringComparison.Ordinal);
    }
}
