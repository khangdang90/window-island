using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DynamicIsland.App;

public sealed class VisibleWhen : IValueConverter
{
    public bool Value { get; set; }

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture) =>
        value is bool actual && actual == Value ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) => throw new NotSupportedException();
}
