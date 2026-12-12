using System.Globalization;
using System.Windows;
using System.Windows.Data;
using WpfBinding = System.Windows.Data.Binding;

namespace AltKey.Converters;

public class SegmentSizeConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        double fontSize = value is double size ? size : 12.0;
        return (parameter as string) switch
        {
            "MinHeight" => fontSize * 2.5,
            "Padding" => new Thickness(fontSize * 0.95, fontSize * 0.4, fontSize * 0.95, fontSize * 0.4),
            "ContainerPadding" => fontSize * 0.25,
            _ => WpfBinding.DoNothing
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => WpfBinding.DoNothing;
}