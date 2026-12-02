using System.Windows;
using Microsoft.Win32;

namespace UTech.Desktop.Shell;

public static class WindowsThemeManager
{
    private static readonly string[] BrushKeys =
    [
        "AppSurfaceBrush",
        "AppSurfaceAltBrush",
        "AppTextBrush",
        "AppMutedTextBrush",
        "AppBorderBrush",
        "AppFocusBrush",
        "AppAccentBrush",
        "AppOnAccentBrush",
        "AppHoverBrush",
        "AppDisabledSurfaceBrush",
        "AppDisabledTextBrush",
        "AppSelectedBrush",
        "AppSelectedTextBrush",
        "AppStatusTextBrush",
        "AppInfoBackgroundBrush",
        "AppInfoTextBrush",
        "AppErrorBackgroundBrush",
        "AppErrorTextBrush",
        "AppSuccessBackgroundBrush",
        "AppSuccessTextBrush",
        "AppWarningBackgroundBrush",
        "AppWarningTextBrush",
        "AppDangerBackgroundBrush",
        "AppDangerTextBrush"
    ];

    private static System.Windows.Application? _application;
    private static ResourceDictionary? _palette;

    public static void Start(
        System.Windows.Application application,
        ResourceDictionary palette)
    {
        _application = application;
        _palette = palette;
        ApplyCurrentTheme();
        SystemEvents.UserPreferenceChanged += OnUserPreferenceChanged;
    }

    public static void Stop()
    {
        SystemEvents.UserPreferenceChanged -= OnUserPreferenceChanged;
        _application = null;
        _palette = null;
    }

    public static bool IsDarkModeEnabled(object? appsUseLightThemeValue) =>
        appsUseLightThemeValue is int value && value == 0;

    private static void ApplyCurrentTheme()
    {
        if (_application is null || _palette is null)
        {
            return;
        }

        var appsUseLightThemeValue = Registry.CurrentUser
            .OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize")
            ?.GetValue("AppsUseLightTheme");
        var prefix = IsDarkModeEnabled(appsUseLightThemeValue) ? "Dark." : "Light.";

        foreach (var key in BrushKeys)
        {
            _application.Resources[key] = _palette[$"{prefix}{key}"];
        }

        _application.Resources[SystemColors.WindowBrushKey] = _application.Resources["AppSurfaceBrush"];
        _application.Resources[SystemColors.WindowTextBrushKey] = _application.Resources["AppTextBrush"];
        _application.Resources[SystemColors.ControlBrushKey] = _application.Resources["AppSurfaceBrush"];
        _application.Resources[SystemColors.ControlTextBrushKey] = _application.Resources["AppTextBrush"];
        _application.Resources[SystemColors.HighlightBrushKey] = _application.Resources["AppSelectedBrush"];
        _application.Resources[SystemColors.HighlightTextBrushKey] = _application.Resources["AppSelectedTextBrush"];
        _application.Resources[SystemColors.GrayTextBrushKey] = _application.Resources["AppDisabledTextBrush"];
    }

    private static void OnUserPreferenceChanged(object sender, UserPreferenceChangedEventArgs e)
    {
        if (e.Category is not UserPreferenceCategory.General
            and not UserPreferenceCategory.Color)
        {
            return;
        }

        _application?.Dispatcher.BeginInvoke(ApplyCurrentTheme);
    }
}
