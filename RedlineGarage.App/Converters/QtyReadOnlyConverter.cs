using System.Globalization;
using System.Windows.Data;

namespace RedlineGarage.Converters;

// Part Id != 0 → read-only (stock changes must flow through the ledger).
// Part Id == 0 (brand-new, unsaved part) → editable, so initial stock can be typed.
public class QtyReadOnlyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is int id && id != 0;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => throw new NotSupportedException();
}