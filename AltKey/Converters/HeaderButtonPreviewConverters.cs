using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace AltKey.Converters;

public class HeaderButtonSelectionConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        var selected = values.Length == 2
            && values[0] is string id
            && values[1] is string selectedId
            && id.Length > 0
            && string.Equals(id, selectedId, StringComparison.Ordinal);

        return selected ? Visibility.Visible : Visibility.Collapsed;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class HeaderButtonIconFontSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => HeaderButtonIconText.IsTextIcon(value as string) ? 11.5 : 14.0;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

public class HeaderButtonIconFontWeightConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => HeaderButtonIconText.IsTextIcon(value as string) ? FontWeights.SemiBold : FontWeights.Normal;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}

internal static class HeaderButtonIconText
{
    internal static bool IsTextIcon(string? icon)
    {
        if (string.IsNullOrEmpty(icon))
            return false;

        foreach (var c in icon)
        {
            if (c is >= '\u1100' and <= '\u11FF'
                or >= '\u3130' and <= '\u318F'
                or >= '\uAC00' and <= '\uD7A3'
                or >= '\u4E00' and <= '\u9FFF')
                return true;
        }

        return false;
    }
}