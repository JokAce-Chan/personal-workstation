using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace PersonalWorkstation.Views;

/// <summary>true 时折叠、false 时显示（用于"今天"按钮：不是今天才显示）。</summary>
public sealed class InvertBoolToVisibility : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is Visibility v && v == Visibility.Visible ? false : true;
}

/// <summary>计数为 0 时显示（用于空状态提示），大于 0 时折叠。</summary>
public sealed class CountToVisibility : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var n = value switch
        {
            int i => i,
            string s => int.TryParse(s, out var v) ? v : 0,
            _ => 0,
        };
        return n == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>bool 转透明度：true=1.0，false=0.45（用于区分当月/非当月日期）。</summary>
public sealed class BoolToOpacity : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is true ? 1.0 : 0.45;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
