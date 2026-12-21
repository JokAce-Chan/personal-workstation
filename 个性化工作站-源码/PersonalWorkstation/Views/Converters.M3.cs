using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;

namespace PersonalWorkstation.Views;

/// <summary>截止日期 → 状态色：逾期 danger / 3天内 warning / 其他 normal。</summary>
public sealed class DueToneConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value as string;
        if (string.IsNullOrWhiteSpace(text) || !DateTime.TryParse(text, out var d)) return "normal";
        var days = (d.Date - DateTime.Today).Days;
        if (days < 0) return "danger";
        if (days <= 3) return "warning";
        return "normal";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>日期字符串 → 倒计时文本（还有 N 天 / 已过期 N 天 / 今天）。</summary>
public sealed class CountdownConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        var text = value as string;
        if (string.IsNullOrWhiteSpace(text) || !DateTime.TryParse(text, out var d)) return "未设置";
        var days = (d.Date - DateTime.Today).Days;
        if (days < 0) return $"已过期 {-days} 天";
        if (days == 0) return "今天";
        return $"还有 {days} 天";
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>字符串值 → 是否相等（用于 ComboBox/DataTrigger 状态高亮）。</summary>
public sealed class StringEqualConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => Equals(value?.ToString(), parameter?.ToString()) ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}

/// <summary>字符串值 → bool 相等（用于 CheckBox.IsChecked）。</summary>
public sealed class StringEqualBoolConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => Equals(value?.ToString(), parameter?.ToString());

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => Binding.DoNothing;
}
