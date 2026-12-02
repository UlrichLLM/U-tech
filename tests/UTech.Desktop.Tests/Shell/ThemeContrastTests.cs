using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using System.Windows.Threading;
using System.Xml.Linq;

namespace UTech.Desktop.Tests.Shell;

[Collection(WpfTestGroup.Name)]
public sealed class ThemeContrastTests
{
    private static readonly string[] ThemePrefixes = ["Light", "Dark"];
    private static readonly string[] GridRows = ["Selected row"];
    private static readonly string[] FilterOptions = ["All"];

    [Fact]
    public void LightAndDarkControlPalettes_MeetWcagContrastRequirements()
    {
        var sourceRoot = FindRepositoryRoot();
        var themePath = System.IO.Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Resources",
            "Styles",
            "Theme.xaml");
        var brushes = XDocument.Load(themePath)
            .Root!
            .Elements()
            .Where(element => element.Name.LocalName == "SolidColorBrush")
            .ToDictionary(
                element => (string)element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml"))!,
                element => (Color)ColorConverter.ConvertFromString((string)element.Attribute("Color")!)!,
                StringComparer.Ordinal);

        foreach (var palette in ThemePrefixes)
        {
            AssertTextContrast(brushes, palette, "AppTextBrush", "AppSurfaceBrush");
            AssertTextContrast(brushes, palette, "AppMutedTextBrush", "AppSurfaceBrush");
            AssertTextContrast(brushes, palette, "AppSelectedTextBrush", "AppSelectedBrush");
            AssertTextContrast(brushes, palette, "AppOnAccentBrush", "AppAccentBrush");
            AssertTextContrast(brushes, palette, "AppDisabledTextBrush", "AppDisabledSurfaceBrush");
            AssertTextContrast(brushes, palette, "AppSuccessTextBrush", "AppSuccessBackgroundBrush");
            AssertTextContrast(brushes, palette, "AppWarningTextBrush", "AppWarningBackgroundBrush");
            AssertTextContrast(brushes, palette, "AppDangerTextBrush", "AppDangerBackgroundBrush");
            AssertControlContrast(brushes, palette, "AppBorderBrush", "AppSurfaceBrush");
            AssertControlContrast(brushes, palette, "AppFocusBrush", "AppSurfaceBrush");
        }
    }

    [Fact]
    public void RenderedControls_MeetWcagContrastInLightAndDarkThemes()
    {
        RunOnSta(() =>
        {
            var themePath = System.IO.Path.Combine(
                FindRepositoryRoot(),
                "src",
                "UTech.Desktop",
                "Resources",
                "Styles",
                "Theme.xaml");
            using var themeStream = System.IO.File.OpenRead(themePath);
            var theme = (ResourceDictionary)System.Windows.Markup.XamlReader.Load(themeStream);
            var window = new Window
            {
                Width = 1366,
                Height = 768,
                ShowInTaskbar = false
            };
            window.Resources.MergedDictionaries.Add(theme);
            var grid = new DataGrid
            {
                AutoGenerateColumns = false,
                IsReadOnly = true,
                SelectionUnit = DataGridSelectionUnit.FullRow,
                ItemsSource = GridRows,
                Height = 140,
                Style = (Style)theme[typeof(DataGrid)]
            };
            grid.ColumnHeaderStyle = (Style)theme["DataGridHeaderStyle"];
            grid.CellStyle = (Style)theme["DataGridCellStyle"];
            grid.RowStyle = (Style)theme["DataGridRowStyle"];
            grid.Columns.Add(new DataGridTextColumn
            {
                Header = "Header",
                Binding = new Binding(".")
            });
            grid.SelectedIndex = 0;

            var comboBox = new ComboBox
            {
                ItemsSource = FilterOptions,
                SelectedIndex = 0
            };
            var datePicker = new DatePicker();
            var textBox = new TextBox { Text = "Input" };
            var normalButton = new Button
            {
                Content = "Primary",
                Style = (Style)theme["PrimaryButton"]
            };
            var disabledButton = new Button
            {
                Content = "Disabled",
                Style = (Style)theme["PrimaryButton"],
                IsEnabled = false
            };
            var tabs = new TabControl
            {
                Items =
                {
                    new TabItem { Header = "Active" },
                    new TabItem { Header = "Inactive" }
                },
                SelectedIndex = 0,
                Height = 100
            };
            window.Content = new StackPanel
            {
                Children =
                    {
                        grid,
                        comboBox,
                        datePicker,
                        textBox,
                        normalButton,
                        disabledButton,
                        tabs
                    }
            };

            try
            {
                window.Show();
                window.UpdateLayout();
                comboBox.IsDropDownOpen = true;
                window.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, new Action(window.UpdateLayout));

                foreach (var palette in ThemePrefixes)
                {
                    ApplyPalette(window.Resources, theme, palette);
                    window.UpdateLayout();
                    AssertRenderedControls(grid, comboBox, datePicker, textBox, normalButton, disabledButton, tabs, palette);
                }
            }
            finally
            {
                window.Close();
            }
        });
    }

    private static void AssertRenderedControls(
        DataGrid grid,
        ComboBox comboBox,
        DatePicker datePicker,
        TextBox textBox,
        Button normalButton,
        Button disabledButton,
        TabControl tabs,
        string palette)
    {
        var header = FindVisualChildren<DataGridColumnHeader>(grid).First(columnHeader => columnHeader.Column is not null);
        var row = FindVisualChildren<DataGridRow>(grid).Single();
        var cell = FindVisualChildren<DataGridCell>(grid).Single();
        ContrastTestHelper.AssertText(header, $"{palette} DataGrid header");
        ContrastTestHelper.AssertText(cell, $"{palette} DataGrid cell", row.Background);
        ContrastTestHelper.AssertText(row, $"{palette} selected DataGrid row");
        ContrastTestHelper.AssertText(comboBox, $"{palette} ComboBox");
        var comboItem = Assert.IsType<ComboBoxItem>(comboBox.ItemContainerGenerator.ContainerFromIndex(0));
        ContrastTestHelper.AssertText(comboItem, $"{palette} ComboBox option");
        ContrastTestHelper.AssertText(datePicker, $"{palette} DatePicker");
        ContrastTestHelper.AssertText(textBox, $"{palette} TextBox");
        ContrastTestHelper.AssertText(normalButton, $"{palette} primary button");
        ContrastTestHelper.AssertText(disabledButton, $"{palette} disabled button");

        var tabItems = tabs.Items.OfType<TabItem>().ToArray();
        ContrastTestHelper.AssertText(tabItems[0], $"{palette} active tab");
        ContrastTestHelper.AssertText(tabItems[1], $"{palette} inactive tab");
    }

    private static void ApplyPalette(ResourceDictionary resources, ResourceDictionary theme, string prefix)
    {
        foreach (var key in theme.Keys.OfType<string>().Where(key => key.StartsWith($"{prefix}.", StringComparison.Ordinal)))
        {
            resources[key[(prefix.Length + 1)..]] = theme[key];
        }

        resources[SystemColors.WindowBrushKey] = resources["AppSurfaceBrush"];
        resources[SystemColors.WindowTextBrushKey] = resources["AppTextBrush"];
        resources[SystemColors.ControlBrushKey] = resources["AppSurfaceBrush"];
        resources[SystemColors.ControlTextBrushKey] = resources["AppTextBrush"];
        resources[SystemColors.HighlightBrushKey] = resources["AppSelectedBrush"];
        resources[SystemColors.HighlightTextBrushKey] = resources["AppSelectedTextBrush"];
        resources[SystemColors.GrayTextBrushKey] = resources["AppDisabledTextBrush"];
    }

    private static T[] FindVisualChildren<T>(DependencyObject parent)
        where T : DependencyObject
    {
        if (parent is not Visual and not Visual3D)
        {
            return [];
        }

        return Enumerable.Range(0, VisualTreeHelper.GetChildrenCount(parent))
            .SelectMany(index =>
            {
                var child = VisualTreeHelper.GetChild(parent, index);
                return child is T match
                    ? Enumerable.Repeat(match, 1).Concat(FindVisualChildren<T>(child))
                    : FindVisualChildren<T>(child);
            })
            .ToArray();
    }

    private static void RunOnSta(Action action)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception exception)
            {
                failure = exception;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();

        if (failure is not null)
        {
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }

    private static void AssertTextContrast(
        Dictionary<string, Color> brushes,
        string palette,
        string foreground,
        string background) =>
        ContrastTestHelper.AssertRatio(
            brushes[$"{palette}.{foreground}"],
            brushes[$"{palette}.{background}"],
            4.5,
            $"{palette}: {foreground} on {background}");

    private static void AssertControlContrast(
        Dictionary<string, Color> brushes,
        string palette,
        string foreground,
        string background) =>
        ContrastTestHelper.AssertRatio(
            brushes[$"{palette}.{foreground}"],
            brushes[$"{palette}.{background}"],
            3,
            $"{palette}: {foreground} on {background}");

    private static string FindRepositoryRoot()
    {
        var directory = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !System.IO.File.Exists(System.IO.Path.Combine(directory.FullName, "UTech.slnx")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new System.IO.DirectoryNotFoundException("Could not locate UTech.slnx.");
    }
}

internal static class ContrastTestHelper
{
    public static void AssertText(Control control, string description, Brush? backgroundOverride = null)
    {
        var foreground = control.Foreground as SolidColorBrush;
        var background = (backgroundOverride ?? control.Background) as SolidColorBrush;
        Assert.NotNull(foreground);
        Assert.NotNull(background);
        AssertRatio(foreground.Color, background.Color, 4.5, description);
    }

    public static void AssertRatio(Color foreground, Color background, double minimum, string description)
    {
        var ratio = GetRatio(foreground, background);
        Assert.True(
            ratio >= minimum,
            $"{description} contrast is {ratio:F2}:1 ({foreground} on {background}); "
            + $"expected at least {minimum:F1}:1.");
    }

    private static double GetRatio(Color foreground, Color background)
    {
        var foregroundLuminance = GetLuminance(foreground);
        var backgroundLuminance = GetLuminance(background);
        var lighter = Math.Max(foregroundLuminance, backgroundLuminance);
        var darker = Math.Min(foregroundLuminance, backgroundLuminance);
        return (lighter + 0.05) / (darker + 0.05);
    }

    private static double GetLuminance(Color color)
    {
        static double Linearize(byte channel)
        {
            var value = channel / 255d;
            return value <= 0.04045
                ? value / 12.92
                : Math.Pow((value + 0.055) / 1.055, 2.4);
        }

        return 0.2126 * Linearize(color.R)
            + 0.7152 * Linearize(color.G)
            + 0.0722 * Linearize(color.B);
    }
}
