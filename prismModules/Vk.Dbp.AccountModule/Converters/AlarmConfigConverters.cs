using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace Vk.Dbp.AccountModule.Converters;

/// <summary>Converts the configured color name or hex value to a display brush.</summary>
public sealed class StringToColorConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is string text && !string.IsNullOrWhiteSpace(text))
        {
            try
            {
                if (ColorConverter.ConvertFromString(text.Trim()) is Color color)
                {
                    var brush = new SolidColorBrush(color);
                    brush.Freeze();
                    return brush;
                }
            }
            catch (FormatException) { }
            catch (NotSupportedException) { }
            catch (ArgumentException) { }
        }

        return Brushes.Gray;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>Distinguishes a new alarm configuration from an existing one.</summary>
public sealed class IdToTitleConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is int id && id > 0 ? "编辑告警配置" : "新增告警配置";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
