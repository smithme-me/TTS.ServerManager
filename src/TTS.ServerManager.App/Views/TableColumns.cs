using Avalonia;
using Avalonia.Controls;

namespace TTS.ServerManager.App.Views;

/// <summary>Gives the grid of a table row the column widths of the header grid, also while the user drags a header splitter.</summary>
internal static class TableColumns
{
    public static readonly AttachedProperty<Grid?> HeaderProperty =
        AvaloniaProperty.RegisterAttached<Grid, Grid?>("Header", typeof(TableColumns));

    private static readonly AttachedProperty<List<IDisposable>?> s_bindingsProperty =
        AvaloniaProperty.RegisterAttached<Grid, List<IDisposable>?>("Bindings", typeof(TableColumns));

    static TableColumns()
    {
        HeaderProperty.Changed.AddClassHandler<Grid>((row, _) =>
        {
            row.AttachedToVisualTree -= OnAttached;
            row.DetachedFromVisualTree -= OnDetached;
            row.AttachedToVisualTree += OnAttached;
            row.DetachedFromVisualTree += OnDetached;
            Follow(row);
        });
    }

    public static Grid? GetHeader(Grid row) => row.GetValue(HeaderProperty);

    public static void SetHeader(Grid row, Grid? header) => row.SetValue(HeaderProperty, header);

    private static void OnAttached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Grid row)
        {
            Follow(row);
        }
    }

    // The header must not keep the rows that the list no longer shows.
    private static void OnDetached(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (sender is Grid row)
        {
            Release(row);
        }
    }

    private static void Follow(Grid row)
    {
        Release(row);
        if (GetHeader(row) is not { } header)
        {
            return;
        }

        var bindings = new List<IDisposable>();
        row.ColumnDefinitions.Clear();
        foreach (ColumnDefinition column in header.ColumnDefinitions)
        {
            var copy = new ColumnDefinition { MinWidth = column.MinWidth };
            bindings.Add(copy.Bind(ColumnDefinition.WidthProperty, column.GetObservable(ColumnDefinition.WidthProperty)));
            row.ColumnDefinitions.Add(copy);
        }

        row.SetValue(s_bindingsProperty, bindings);
    }

    private static void Release(Grid row)
    {
        row.GetValue(s_bindingsProperty)?.ForEach(b => b.Dispose());
        row.ClearValue(s_bindingsProperty);
    }
}
