using System.Globalization;
using System.Windows.Data;

namespace MathMazeExplorer.Converters;

public class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) =>
        v is true ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) =>
        v is System.Windows.Visibility vis && vis == System.Windows.Visibility.Visible;
}

public class InverseBoolConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => v is bool b && !b;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => v is bool b && !b;
}

public class NullToVisibilityConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is null) return System.Windows.Visibility.Collapsed;
        if (v is string s && string.IsNullOrWhiteSpace(s)) return System.Windows.Visibility.Collapsed;
        return System.Windows.Visibility.Visible;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

public class EnumToStringConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => v?.ToString() ?? string.Empty;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

public class ScoreColorConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is int score)
            return score >= 100 ? System.Windows.Media.Brushes.Gold
                 : score >= 50  ? System.Windows.Media.Brushes.LimeGreen
                 : System.Windows.Media.Brushes.Gray;
        return System.Windows.Media.Brushes.Gray;
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}
