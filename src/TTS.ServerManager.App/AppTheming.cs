using System.ComponentModel;
using Avalonia;
using Avalonia.Media;
using Avalonia.Styling;
using TTS.ServerManager.App.Views;
using TTS.ServerManager.ViewModels;

namespace TTS.ServerManager.App;

/// <summary>Applies the theme, accent color and transparency settings, and follows their changes (docs/theming.md).</summary>
internal static class AppTheming
{
    // The Fluent theme reads these; app resources come before the theme's, so they replace the OS accent color.
    private static readonly (string Key, double Lightness)[] s_shades =
    [
        ("SystemAccentColorDark3", -0.30), ("SystemAccentColorDark2", -0.20), ("SystemAccentColorDark1", -0.10),
        ("SystemAccentColor", 0), ("SystemAccentColorLight1", 0.10), ("SystemAccentColorLight2", 0.20), ("SystemAccentColorLight3", 0.30),
    ];

    public static void Follow(Application app, SettingsViewModel settings)
    {
        Apply(app, settings);
        settings.PropertyChanged += (_, e) => OnChanged(app, settings, e);
    }

    private static void OnChanged(Application app, SettingsViewModel settings, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SettingsViewModel.PrefersDarkTheme) or nameof(SettingsViewModel.AccentColor)
            or nameof(SettingsViewModel.Transparency))
        {
            Apply(app, settings);
        }
    }

    private static void Apply(Application app, SettingsViewModel settings)
    {
        app.RequestedThemeVariant = settings.PrefersDarkTheme switch
        {
            false => ThemeVariant.Light,
            true => ThemeVariant.Dark,
            null => ThemeVariant.Default,
        };
        SetAccent(app, settings.AccentColor is { } hex && Color.TryParse(hex, out Color color) ? color : null);
        WindowTheming.SetTransparency(settings.Transparency / 100.0);
    }

    /// <summary>Null removes the override, so the OS accent color shows again.</summary>
    internal static void SetAccent(Application app, Color? accent)
    {
        foreach ((string key, double lightness) in s_shades)
        {
            if (accent is { } color)
            {
                app.Resources[key] = Shade(color, lightness);
            }
            else
            {
                app.Resources.Remove(key);
            }
        }
    }

    private static Color Shade(Color color, double lightness)
    {
        HslColor hsl = color.ToHsl();
        return HslColor.ToRgb(hsl.H, hsl.S, Math.Clamp(hsl.L + lightness, 0, 1), hsl.A);
    }
}
