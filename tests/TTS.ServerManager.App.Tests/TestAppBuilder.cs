using Avalonia;
using Avalonia.Headless;

[assembly: AvaloniaTestApplication(typeof(TTS.ServerManager.App.Tests.TestAppBuilder))]

namespace TTS.ServerManager.App.Tests;

/// <summary>The real app, with its styles and converters, on the headless platform.</summary>
public static class TestAppBuilder
{
    public static AppBuilder BuildAvaloniaApp() =>
        AppBuilder.Configure<App>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false });
}
