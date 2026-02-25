using System.Globalization;

namespace ConejoRag.Converters;

// Invierte un valor booleano — usado para ocultar la lista mientras IsLoading=true
public class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && !b;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is bool b && !b;
}
