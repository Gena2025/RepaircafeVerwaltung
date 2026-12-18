using System;
using System.Globalization;
using System.Windows.Data;

namespace Repaircafe.UI.Converters
{
    public class BoolToAktivButtonTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is bool isAktiv)
            {
                return isAktiv ? "Deaktivieren" : "Aktivieren";
            }
            return "Aktivieren";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}