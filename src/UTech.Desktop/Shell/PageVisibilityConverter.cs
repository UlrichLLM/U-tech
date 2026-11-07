using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace UTech.Desktop.Shell;

public sealed class PageVisibilityConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not NavigationPage currentPage)
        {
            return Visibility.Collapsed;
        }

        IEnumerable<NavigationPage> targetPages = parameter switch
        {
            NavigationPage targetPage => [targetPage],
            string pageNames => pageNames.Split(
                    ',',
                    StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(name => Enum.TryParse(name, ignoreCase: true, out NavigationPage parsed)
                    ? (NavigationPage?)parsed
                    : null)
                .OfType<NavigationPage>(),
            _ => Enumerable.Empty<NavigationPage>()
        };
        return targetPages.Contains(currentPage) ? Visibility.Visible : Visibility.Collapsed;
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
