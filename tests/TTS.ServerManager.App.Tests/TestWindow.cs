using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Threading;
using Avalonia.VisualTree;
using TTS.ServerManager.App.Views;
using TTS.ServerManager.ViewModels;
using TTS.ServerManager.ViewModels.Tests;

namespace TTS.ServerManager.App.Tests;

/// <summary>The main window over fakes, with the work that a user does on it.</summary>
internal sealed class TestWindow : IDisposable
{
    private TestWindow()
    {
        Main = new MainViewModel(Services, Dialogs);
        Window = new MainWindow { DataContext = Main };
        Window.Show();
    }

    public FakeServices Services { get; } = new();

    public FakeDialogs Dialogs { get; } = new();

    public MainViewModel Main { get; }

    public MainWindow Window { get; }

    public static async Task<TestWindow> OpenAsync()
    {
        var test = new TestWindow();
        await test.Main.StartCommand.ExecuteAsync(null);
        Settle();
        return test;
    }

    public void Dispose()
    {
        Main.Settings.RunsInTray = false;
        Window.Close();
        Services.Dispose();
    }

    /// <summary>Runs the layout and the render passes that the last change asked for.</summary>
    public static void Settle()
    {
        for (int i = 0; i < 3; i++)
        {
            Dispatcher.UIThread.RunJobs();
            AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        }
    }

    public T Find<T>(Func<T, bool> match) where T : Control =>
        Window.GetVisualDescendants().OfType<T>().First(c => c.IsEffectivelyVisible && match(c));

    public bool Has(string name) => Window.GetVisualDescendants().OfType<Control>().Any(c => c.Name == name && c.IsEffectivelyVisible);

    public Grid Header(string name) => Find<Grid>(g => g.Name == name);

    public Grid[] RowsOf(Grid header) =>
        [.. Window.GetVisualDescendants().OfType<Grid>().Where(g => TableColumns.GetHeader(g) == header && g.IsEffectivelyVisible)];

    public void Click(Visual target, Point at)
    {
        Point point = target.TranslatePoint(at, Window)!.Value;
        Window.MouseDown(point, MouseButton.Left);
        Window.MouseUp(point, MouseButton.Left);
        Settle();
    }

    public void DragSplitter(Grid header, int column, double by)
    {
        GridSplitter splitter = header.Children.OfType<GridSplitter>().Single(s => Grid.GetColumn(s) == column);
        Point from = splitter.TranslatePoint(new Point(splitter.Bounds.Width / 2, splitter.Bounds.Height / 2), Window)!.Value;
        Window.MouseDown(from, MouseButton.Left);
        Window.MouseMove(from + new Point(by / 2, 0));
        Window.MouseMove(from + new Point(by, 0));
        Window.MouseUp(from + new Point(by, 0), MouseButton.Left);
        Settle();
    }

    /// <summary>Where the columns start, as an edge of the window's client area.</summary>
    public double[] ColumnStarts(Grid grid)
    {
        double left = grid.TranslatePoint(default, Window)!.Value.X;
        var starts = new List<double>();
        foreach (ColumnDefinition column in grid.ColumnDefinitions)
        {
            starts.Add(Math.Round(left, 1));
            left += column.ActualWidth;
        }

        return [.. starts];
    }
}
