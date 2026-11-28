using System;
using System.Globalization;
using Avalonia.Data.Converters;
using Material.Icons;

namespace InterPage.Converters;

public sealed class MenuIconConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        return value is string name &&
               Enum.TryParse<MaterialIconKind>(name, ignoreCase: true, out var kind)
            ? kind
            : MaterialIconKind.CircleOutline;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
