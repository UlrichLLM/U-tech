using UTech.Desktop.Shell;

namespace UTech.Desktop.Tests.Shell;

public sealed class WindowsThemeManagerTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(null, false)]
    [InlineData("0", false)]
    public void IsDarkModeEnabled_UsesWindowsAppsUseLightThemeValue(
        object? appsUseLightThemeValue,
        bool expected)
    {
        Assert.Equal(expected, WindowsThemeManager.IsDarkModeEnabled(appsUseLightThemeValue));
    }
}
