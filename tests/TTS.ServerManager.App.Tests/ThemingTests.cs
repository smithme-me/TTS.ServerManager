using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.XUnit;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;
using TTS.ServerManager.App.Views;

namespace TTS.ServerManager.App.Tests;

/// <summary>The theme, the accent color and the window tint.</summary>
public sealed class ThemingTests
{
    private static Application App => Application.Current!;

    private static Color AccentButton()
    {
        Assert.True(App.TryGetResource("AccentButtonBackground", ThemeVariant.Light, out object? value));
        return Assert.IsAssignableFrom<ISolidColorBrush>(value).Color;
    }

    [AvaloniaFact]
    public void A_custom_accent_color_replaces_the_OS_color_until_it_is_removed()
    {
        Color before = AccentButton();

        AppTheming.SetAccent(App, Color.Parse("#E74856"));
        Color custom = AccentButton();
        AppTheming.SetAccent(App, accent: null);

        Assert.NotEqual(before, custom);
        Assert.Equal(before, AccentButton());
    }

    [AvaloniaFact]
    public async Task The_settings_apply_at_once()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Color before = AccentButton();
        AppTheming.Follow(App, test.Main.Settings);

        test.Main.Settings.ThemeIndex = 2;
        test.Main.Settings.PickAccentCommand.Execute("#E74856");

        Assert.Equal(ThemeVariant.Dark, test.Window.ActualThemeVariant);
        Assert.NotEqual(before, AccentButton());

        test.Main.Settings.UseSystemAccent = true;
        test.Main.Settings.ThemeIndex = 0;
        Assert.Equal(before, AccentButton());
    }

    [AvaloniaTheory]
    [InlineData("Light")]
    [InlineData("Dark")]
    public async Task A_window_without_transparency_effects_is_solid_in_the_color_of_the_theme(string theme)
    {
        using TestWindow test = await TestWindow.OpenAsync();

        test.Window.RequestedThemeVariant = theme == "Dark" ? ThemeVariant.Dark : ThemeVariant.Light;
        TestWindow.Settle();

        Assert.Contains("solid", test.Window.Classes);
        Assert.Equal(test.Window.FindResource(test.Window.ActualThemeVariant, "WindowFallbackBrush"), test.Window.Background);
    }

    [AvaloniaFact]
    public async Task A_window_with_transparency_effects_lets_the_chosen_share_through()
    {
        using TestWindow test = await TestWindow.OpenAsync();
        Func<bool> before = WindowTheming.TransparencyEffects;
        try
        {
            WindowTheming.TransparencyEffects = () => true;
            WindowTheming.SetTransparency(0.4);

            Assert.DoesNotContain("solid", test.Window.Classes);
            Assert.Equal(0.6, Assert.IsAssignableFrom<ISolidColorBrush>(test.Window.Background).Opacity, 2);
        }
        finally
        {
            WindowTheming.TransparencyEffects = before;
            WindowTheming.SetTransparency(0.25);
        }
    }

    [AvaloniaFact]
    public void The_app_icon_is_in_the_assets() =>
        Assert.True(AssetLoader.Exists(new Uri("avares://TTS.ServerManager/Assets/app-icon.ico")));
}
