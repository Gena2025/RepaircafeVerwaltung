using System;
using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace Repaircafe.UI.Converters;

public class ActiveFilterConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2) return new SolidColorBrush(Colors.Transparent);

        string currentFilter = values[0]?.ToString() ?? "";
        string buttonFilter = values[1]?.ToString() ?? "";

        if (currentFilter == buttonFilter)
        {
            // Aktiver Filter: Primärfarbe
            if (Application.Current.Resources["PrimaryColor"] is SolidColorBrush primaryBrush)
                return primaryBrush;
        }

        // Inaktiver Filter: Neutralfarbe
        if (Application.Current.Resources["NeutralColor"] is SolidColorBrush neutralBrush)
            return neutralBrush;

        return new SolidColorBrush(Colors.Transparent);
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
    {
        throw new NotImplementedException();
    }
}