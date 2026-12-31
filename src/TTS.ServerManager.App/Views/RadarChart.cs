using System.ComponentModel;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using TTS.ServerManager.ViewModels.Servers;

namespace TTS.ServerManager.App.Views;

/// <summary>The voice as a shape. A drag moves the nearest axis; the sliders next to it do the same with the keyboard.</summary>
internal sealed class RadarChart : Control
{
    public static readonly StyledProperty<IReadOnlyList<VoiceFacetViewModel>?> FacetsProperty =
        AvaloniaProperty.Register<RadarChart, IReadOnlyList<VoiceFacetViewModel>?>(nameof(Facets));

    public static readonly StyledProperty<IBrush?> ShapeBrushProperty = AvaloniaProperty.Register<RadarChart, IBrush?>(nameof(ShapeBrush));

    public static readonly StyledProperty<IBrush?> GridBrushProperty = AvaloniaProperty.Register<RadarChart, IBrush?>(nameof(GridBrush));

    public static readonly StyledProperty<IBrush?> TextBrushProperty = AvaloniaProperty.Register<RadarChart, IBrush?>(nameof(TextBrush));

    private const double LabelSize = 12;
    private const double LabelRoom = 34;
    private const double PointRadius = 5;

    private int? _dragged;

    static RadarChart() => AffectsRender<RadarChart>(FacetsProperty, ShapeBrushProperty, GridBrushProperty, TextBrushProperty);

    public RadarChart() => Cursor = new Cursor(StandardCursorType.Hand);

    public IReadOnlyList<VoiceFacetViewModel>? Facets
    {
        get => GetValue(FacetsProperty);
        set => SetValue(FacetsProperty, value);
    }

    public IBrush? ShapeBrush
    {
        get => GetValue(ShapeBrushProperty);
        set => SetValue(ShapeBrushProperty, value);
    }

    public IBrush? GridBrush
    {
        get => GetValue(GridBrushProperty);
        set => SetValue(GridBrushProperty, value);
    }

    public IBrush? TextBrush
    {
        get => GetValue(TextBrushProperty);
        set => SetValue(TextBrushProperty, value);
    }

    private Point Center => new(Bounds.Width / 2, Bounds.Height / 2);

    private double Radius => Math.Max(0, (Math.Min(Bounds.Width, Bounds.Height) / 2) - LabelRoom);

    /// <summary>The lowest level is not in the center, because all axes meet there.</summary>
    private double Step => Radius / (VoiceFacetViewModel.HighestLevel + 1);

    public override void Render(DrawingContext context)
    {
        // Also makes the empty parts take the pointer.
        context.FillRectangle(Brushes.Transparent, new Rect(Bounds.Size));
        if (Facets is not { Count: > 2 } facets)
        {
            return;
        }

        var thin = new Pen(GridBrush);
        var middle = new Pen(GridBrush, 2);
        for (int level = 0; level <= VoiceFacetViewModel.HighestLevel; level++)
        {
            int ring = level;
            Pen pen = level == VoiceFacetViewModel.MiddleLevel ? middle : thin;
            context.DrawGeometry(brush: null, pen, Shape([.. facets.Select((_, i) => PointOf(i, ring))]));
        }

        Point[] points = [.. facets.Select((f, i) => PointOf(i, f.Level))];
        for (int i = 0; i < facets.Count; i++)
        {
            context.DrawLine(thin, Center, PointOf(i, VoiceFacetViewModel.HighestLevel));
            DrawLabel(context, facets[i].Name, i);
        }

        using (context.PushOpacity(0.25))
        {
            context.DrawGeometry(ShapeBrush, pen: null, Shape(points));
        }

        context.DrawGeometry(brush: null, new Pen(ShapeBrush, 2), Shape(points));
        foreach (Point point in points)
        {
            context.DrawEllipse(ShapeBrush, pen: null, point, PointRadius, PointRadius);
        }
    }

    internal Point PointOf(int facet, int level) => Center + (Direction(facet) * (Step * (level + 1)));

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property != FacetsProperty)
        {
            return;
        }

        (IReadOnlyList<VoiceFacetViewModel>? old, IReadOnlyList<VoiceFacetViewModel>? facets) =
            change.GetOldAndNewValue<IReadOnlyList<VoiceFacetViewModel>?>();

        foreach (VoiceFacetViewModel facet in old ?? [])
        {
            facet.PropertyChanged -= OnFacetChanged;
        }

        foreach (VoiceFacetViewModel facet in facets ?? [])
        {
            facet.PropertyChanged += OnFacetChanged;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (Facets is { Count: > 0 } facets && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            Vector from = e.GetPosition(this) - Center;
            _dragged = Enumerable.Range(0, facets.Count).MaxBy(i => Vector.Dot(from, Direction(i)));
            Move(e);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        Move(e);
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        _dragged = null;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        _dragged = null;
    }

    private void Move(PointerEventArgs e)
    {
        if (_dragged is not { } facet || Facets is not { } facets || Step <= 0)
        {
            return;
        }

        double distance = Vector.Dot(e.GetPosition(this) - Center, Direction(facet));
        facets[facet].Level = Math.Clamp((int)Math.Round(distance / Step) - 1, 0, VoiceFacetViewModel.HighestLevel);
        e.Handled = true;
    }

    private void OnFacetChanged(object? sender, PropertyChangedEventArgs e) => InvalidateVisual();

    /// <summary>The first axis goes up, and the others follow clockwise.</summary>
    private Vector Direction(int facet)
    {
        double angle = 2 * Math.PI * facet / (Facets?.Count ?? 1);
        return new Vector(Math.Sin(angle), -Math.Cos(angle));
    }

    private void DrawLabel(DrawingContext context, string name, int facet)
    {
        var text = new FormattedText(
            name, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, LabelSize, TextBrush);

        Vector direction = Direction(facet);
        Point end = Center + (direction * (Radius + 8));

        // The side of the text that is near the chart touches the end of the axis.
        double left = end.X - (text.Width * (1 - direction.X) / 2);
        double top = end.Y - (text.Height * (1 - direction.Y) / 2);
        context.DrawText(text, new Point(left, top));
    }

    private static PolylineGeometry Shape(Point[] points) => new([.. points, points[0]], isFilled: true);
}
