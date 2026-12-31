using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.VisualTree;
using TTS.ServerManager.App.Views;

namespace TTS.ServerManager.App.Tests;

/// <summary>The settings as the user sees them.</summary>
public sealed class SettingsWindowTests
{
    [AvaloniaFact]
    public async Task The_settings_have_tabs_and_a_change_applies_at_once()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        var dialog = new SettingsWindow { DataContext = test.Main.Settings };
        dialog.Show();
        TestWindow.Settle();
        TabControl tabs = dialog.GetVisualDescendants().OfType<TabControl>().Single();
        Assert.Equal(["General", "Appearance"], tabs.Items.OfType<TabItem>().Select(t => t.Header));

        dialog.GetVisualDescendants().OfType<CheckBox>().Single(b => b.Name == "TrayBox").IsChecked = false;
        Assert.False(test.Main.Settings.RunsInTray);

        tabs.SelectedIndex = 1;
        TestWindow.Settle();
        Assert.True(dialog.GetVisualDescendants().OfType<Slider>().Single().IsEffectivelyVisible);
        dialog.Close();
    }
}
