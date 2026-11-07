using System.Globalization;
using System.Windows;
using UTech.Application.Features.ReferenceData;
using UTech.Desktop.Shell;

namespace UTech.Desktop.Tests.Shell;

public sealed class SizeScaleNameConverterTests
{
    [Fact]
    public void Convert_ReturnsMatchingSizeScaleName()
    {
        var converter = new SizeScaleNameConverter();
        object[] values =
        [
            2L,
            new[]
            {
                new SizeScaleReference(1, "EU", "Européen"),
                new SizeScaleReference(2, "US", "Américain")
            }
        ];

        var actual = converter.Convert(values, typeof(string), null!, CultureInfo.InvariantCulture);

        Assert.Equal("Américain", actual);
    }

    [Fact]
    public void Convert_MissingSizeScaleDoesNotExposeRawId()
    {
        var converter = new SizeScaleNameConverter();
        object[] values = [42L, Array.Empty<SizeScaleReference>()];

        var actual = converter.Convert(values, typeof(string), null!, CultureInfo.InvariantCulture);

        Assert.Equal(string.Empty, actual);
    }

    [Fact]
    public void Convert_InvalidValuesReturnEmptyText()
    {
        var converter = new SizeScaleNameConverter();

        var actual = converter.Convert(
            [DependencyProperty.UnsetValue, Array.Empty<SizeScaleReference>()],
            typeof(string),
            null!,
            CultureInfo.InvariantCulture);

        Assert.Equal(string.Empty, actual);
    }
}
