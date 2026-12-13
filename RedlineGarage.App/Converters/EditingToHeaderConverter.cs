using System.Globalization;
using System.Windows.Data;

namespace RedlineGarage.Converters;

public class EditingToHeaderConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is true ? "EDITING EXISTING LOG" : "NEW MAINTENANCE ENTRY";

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}