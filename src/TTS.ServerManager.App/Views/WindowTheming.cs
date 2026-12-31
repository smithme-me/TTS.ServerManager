using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace TTS.ServerManager.App.Views;

/// <summary>
/// The look of a window with the "chrome" class: the blurred desktop under a theme tint when the
/// OS has transparency effects on, else the solid theme background. Checked again on activation, so a change of the OS
/// setting applies without a restart.
/// </summary>
internal static class WindowTheming
{
    // Where the OS gives transparency without blur, the desktop would show through sharp behind the text, so only
    // this share of the see-through part is kept.
    private const double UnblurredSeeThrough = 0.1;

    private static readonly List<WeakReference<Window>> s_windows = [];

    /// <summary>The see-through share of the tint, from 0 (solid) to 0.8.</summary>
    private static double s_transparency = 0.25;

    /// <summary>The OS transparency setting; the app sets it from the platform at startup.</summary>
    public static Func<bool> TransparencyEffects { get; set; } = () => false;

    public static void Apply(Window window)
    {
        s_windows.Add(new WeakReference<Window>(window));
        Update(window);
        window.Activated += (_, _) => Update(window);
        window.ActualThemeVariantChanged += (_, _) => Update(window);
        window.PropertyChanged += (_, e) =>
        {
            if (e.Property == TopLevel.ActualTransparencyLevelProperty)
            {
                Update(window);
            }
        };
    }

    public static void SetTransparency(double transparency)
    {
        s_transparency = transparency;
        s_windows.RemoveAll(w => !w.TryGetTarget(out _));
        foreach (WeakReference<Window> reference in s_windows)
        {
            if (reference.TryGetTarget(out Window? window))
            {
                Update(window);
            }
        }
    }

    // The window paints its own theme background: Avalonia's transparency fallback brush keeps the colour of the theme
    // it started with, so a switch from light to dark left white text on a light window.
    private static void Update(Window window)
    {
        if (!TransparencyEffects())
        {
            window.TransparencyLevelHint = [WindowTransparencyLevel.None];
            window.Classes.Add("solid");
            window.ClearValue(TemplatedControl.BackgroundProperty);
            return;
        }

        window.TransparencyLevelHint = [WindowTransparencyLevel.Blur, WindowTransparencyLevel.AcrylicBlur, WindowTransparencyLevel.Transparent];
        window.Classes.Remove("solid");

        double seeThrough = window.ActualTransparencyLevel == WindowTransparencyLevel.Transparent
            ? s_transparency * UnblurredSeeThrough
            : s_transparency;

        window.Background = new SolidColorBrush(Tint(window), 1 - seeThrough);
    }

    private static Color Tint(Window window) =>
        window.FindResource(window.ActualThemeVariant, "WindowFallbackBrush") is ISolidColorBrush solid ? solid.Color : Colors.Gray;
}
