using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace TTS.ServerManager.App;

/// <summary>A <c>#RRGGBB</c> text to a brush, for the accent color swatches; null when the text is not a color.</summary>
internal sealed class BrushConverter : IValueConverter
{
    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string text && Color.TryParse(text, out Color color) ? new SolidColorBrush(color) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) => throw new NotSupportedException();
}
