using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using TTS.ServerManager.App.Views;
using TTS.ServerManager.Platform;
using TTS.ServerManager.ViewModels;

namespace TTS.ServerManager.App;

internal sealed class App : Application
{
    // The platform implementation is chosen at build time (build/Platform.targets).
    private IPlatform Platform { get; } = PlatformProvider.Create(AppServices.DefaultPaths);

    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            LogCrashes(Platform.ErrorLog);
            WindowTheming.TransparencyEffects = () => Platform.TransparencyEffects;
            var window = new MainWindow();
            var main = new MainViewModel(new AppServices(Platform), new Dialogs(window, Platform.ErrorLog));
            AppTheming.Follow(this, main.Settings);
            window.DataContext = main;
            window.Opened += (_, _) => main.StartCommand.Execute(null);

            // A dialog can be the last window that closes while the main window is hidden.
            desktop.ShutdownMode = ShutdownMode.OnMainWindowClose;

            // Later, because the lifetime shows a main window that it already has when it starts.
            Dispatcher.UIThread.Post(() => EventTask.FireAndForget(
                RunAsync(desktop, window, main), ex => Platform.ErrorLog.Write("Messages from other programs", ex)));
        }

        base.OnFrameworkInitializationCompleted();
    }

    /// <summary>Only one app runs for each user: a second start shows the window of the first one, and ends.</summary>
    private async Task RunAsync(IClassicDesktopStyleApplicationLifetime desktop, Window window, MainViewModel main)
    {
        bool isTray = desktop.Args?.Contains(AppProcess.TrayOption) == true;
        if (await Platform.App.SendAsync(isTray ? AppMessage.Ping : AppMessage.Show, CancellationToken.None) == AppReply.None)
        {
            desktop.MainWindow = window;
            TrayIcon.SetIcons(this, [Tray.Create(window, main, () => desktop.Shutdown())]);
            Begin(window, main, isTray);
            await Platform.App.ListenAsync(m => AppMessages.Answer(m, window, main), CancellationToken.None);
        }

        desktop.Shutdown();
    }

    /// <summary>Does not wait for the load. The window starts it when it opens.</summary>
    private static void Begin(Window window, MainViewModel main, bool isTray)
    {
        if (isTray)
        {
            main.StartCommand.Execute(null);
        }
        else
        {
            window.Show();
        }
    }

    /// <summary>A crash is written down before the app ends; an exception of a task that nothing awaited only is.</summary>
    private static void LogCrashes(IErrorLog log)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            log.Write("Crash", e.ExceptionObject as Exception ?? new InvalidOperationException($"{e.ExceptionObject}"));

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            log.Write("Task that nothing awaited", e.Exception);
            e.SetObserved();
        };
    }
}
