using System.Globalization;

namespace TelemetryExporter.UI.Converters
{
    public class ExpandLabelTextConverter : IValueConverter
    {
        public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            if (value is bool boolValue)
            {
                return boolValue ? "X" : "V";
            }

            return "V"; // Default to "V" if the value is not a boolean
        }

        public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}
