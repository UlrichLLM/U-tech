using System.Globalization;
using System.Windows.Data;
using UTech.Application.Features.ReferenceData;

namespace UTech.Desktop.Shell;

public sealed class SizeScaleNameConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        if (values.Length < 2
            || values[0] is not long sizeScaleId
            || values[1] is not IEnumerable<SizeScaleReference> sizeScales)
        {
            return string.Empty;
        }

        return sizeScales.FirstOrDefault(scale => scale.Id == sizeScaleId)?.Name ?? string.Empty;
    }

    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
