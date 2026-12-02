using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows.Media;
using System.Xml.Linq;
using NetArchTest.Rules;
using UTech.Application.Authorization;
using UTech.Domain.Common;
using UTech.Infrastructure.Persistence;

namespace UTech.Architecture.Tests;

public sealed class ArchitectureRulesTests
{
    private static readonly HashSet<string> NamedColors = typeof(Colors)
        .GetProperties(BindingFlags.Public | BindingFlags.Static)
        .Select(property => property.Name)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    [Fact]
    public void Domain_DoesNotDependOnInfrastructureOrDesktop()
    {
        var result = Types.InAssembly(typeof(Money).Assembly)
            .ShouldNot()
            .HaveDependencyOn("UTech.Infrastructure")
            .And()
            .HaveDependencyOn("System.Windows")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Application_DoesNotDependOnInfrastructureOrDesktop()
    {
        var result = Types.InAssembly(typeof(AuthorizationService).Assembly)
            .ShouldNot()
            .HaveDependencyOn("UTech.Infrastructure")
            .And()
            .HaveDependencyOn("System.Windows")
            .And()
            .HaveDependencyOn("Microsoft.EntityFrameworkCore")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Infrastructure_DoesNotDependOnDesktop()
    {
        var result = Types.InAssembly(typeof(UTechDbContext).Assembly)
            .ShouldNot()
            .HaveDependencyOn("UTech.Desktop")
            .GetResult();

        Assert.True(result.IsSuccessful);
    }

    [Fact]
    public void Xaml_UsesThemeResourcesInsteadOfLiteralColors()
    {
        var sourceRoot = FindRepositoryRoot();
        var xamlFiles = Directory.EnumerateFiles(
            Path.Combine(sourceRoot, "src", "UTech.Desktop"),
            "*.xaml",
            SearchOption.AllDirectories)
            .Where(path => !string.Equals(
                Path.GetRelativePath(sourceRoot, path).Replace('\\', '/'),
                "src/UTech.Desktop/Resources/Styles/Theme.xaml",
                StringComparison.Ordinal));

        var violations = xamlFiles.SelectMany(path =>
            XDocument.Load(path)
                .Descendants()
                .Attributes()
                .Where(attribute => IsColorAttribute(attribute.Name.LocalName)
                    && IsLiteralColor(attribute.Value))
                .Select(attribute => $"{Path.GetRelativePath(sourceRoot, path)}: {attribute}"))
            .ToArray();

        Assert.Empty(violations);
    }

    [Fact]
    public void Theme_DeclaresLightAndDarkPalettesForShellBrushes()
    {
        var sourceRoot = FindRepositoryRoot();
        var themePath = Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Resources",
            "Styles",
            "Theme.xaml");
        var keys = XDocument.Load(themePath)
            .Root!
            .Elements()
            .Select(element => (string?)element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")))
            .ToHashSet(StringComparer.Ordinal);
        var brushKeys = new[]
        {
            "AppSurfaceBrush",
            "AppTextBrush",
            "AppBorderBrush",
            "AppSelectedBrush",
            "AppSelectedTextBrush",
            "AppStatusTextBrush",
            "AppInfoBackgroundBrush",
            "AppInfoTextBrush",
            "AppErrorBackgroundBrush",
            "AppErrorTextBrush",
            "AppSuccessBackgroundBrush",
            "AppSuccessTextBrush"
        };

        Assert.All(
            brushKeys,
            key =>
            {
                Assert.Contains($"Light.{key}", keys);
                Assert.Contains($"Dark.{key}", keys);
            });
    }

    [Fact]
    public void Theme_ProvidesSharedStylesForInteractiveControls()
    {
        var sourceRoot = FindRepositoryRoot();
        var themePath = Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Resources",
            "Styles",
            "Theme.xaml");
        var theme = XDocument.Load(themePath);
        var styles = theme.Root!
            .Elements()
            .Where(element => element.Name.LocalName == "Style")
            .Select(element => (
                Key: (string?)element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")),
                TargetType: (string?)element.Attribute("TargetType")))
            .ToArray();
        var paletteKeys = theme.Root!
            .Elements()
            .Select(element => (string?)element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml")))
            .ToHashSet(StringComparer.Ordinal);

        Assert.Contains(styles, style => style.TargetType == "{x:Type DataGrid}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type ComboBox}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type DatePicker}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type TextBox}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type CheckBox}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type ScrollBar}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type ToolTip}");
        Assert.Contains(styles, style => style.TargetType == "{x:Type TabControl}");
        Assert.Contains(styles, style => style.Key == "PrimaryButton");
        Assert.Contains(styles, style => style.Key == "SecondaryButton");
        Assert.Contains(styles, style => style.Key == "QuietButton");
        Assert.Contains("Light.AppAccentBrush", paletteKeys);
        Assert.Contains("Dark.AppAccentBrush", paletteKeys);
        Assert.Contains("Light.AppWarningBackgroundBrush", paletteKeys);
        Assert.Contains("Dark.AppDangerBackgroundBrush", paletteKeys);
        Assert.Contains(styles, style => style.Key == "PageHeaderTitleTextStyle");
        Assert.Contains(styles, style => style.Key == "StatusPillButtonStyle");
        Assert.Contains(styles, style => style.Key == "StockBadgeSurfaceStyle");
        Assert.Contains(styles, style => style.Key == "EmptyStateSurfaceStyle");
        Assert.Contains(styles, style => style.Key == "ToastSurfaceStyle");
        Assert.Contains(styles, style => style.Key == "CashTotalTextStyle");
        Assert.Contains(styles, style => style.Key == "CaptionTextStyle");
    }

    [Fact]
    public void ReusableVisualStates_AreUsedByShellAndSalesScreens()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var cashierView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Sales",
            "CashierView.xaml"));
        var dashboardView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Reports",
            "DashboardView.xaml"));
        var salesHistoryView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Sales",
            "SalesHistoryView.xaml"));
        var reportsView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Reports",
            "ReportsView.xaml"));

        Assert.Contains(mainWindow.Descendants(), element => element.Name.LocalName == "PageHeader");
        Assert.Contains(mainWindow.Descendants(), element => element.Name.LocalName == "StatusPill");
        Assert.Contains(cashierView.Descendants(), element => element.Name.LocalName == "StockBadge");
        Assert.Contains(cashierView.Descendants(), element => element.Name.LocalName == "ToastHost");
        Assert.Contains(cashierView.Descendants(), element => element.Name.LocalName == "EmptyState");
        Assert.Contains(dashboardView.Descendants(), element => element.Name.LocalName == "EmptyState");
        Assert.Contains(salesHistoryView.Descendants(), element => element.Name.LocalName == "EmptyState");
        Assert.DoesNotContain(
            new[] { mainWindow, cashierView, dashboardView, salesHistoryView, reportsView }
                .SelectMany(document => document.Descendants())
                .SelectMany(element => element.Attributes()),
            attribute => attribute.Name.LocalName == "FontSize");
    }

    [Fact]
    public void StatusMessages_UseTheSharedThemedControlAndIcons()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var control = XDocument.Load(Path.Combine(
            desktopRoot,
            "Controls",
            "StatusMessage.xaml"));
        var xamlFiles = new[]
        {
            Path.Combine(desktopRoot, "MainWindow.xaml"),
            Path.Combine(desktopRoot, "Features", "Sales", "CashierView.xaml"),
            Path.Combine(desktopRoot, "Features", "Sales", "PaymentWindow.xaml")
        };
        var messageBindings = xamlFiles
            .SelectMany(path => XDocument.Load(path).Descendants())
            .Where(element => element.Name.LocalName == "TextBlock")
            .Select(element => (string?)element.Attribute("Text"))
            .Where(value => value?.StartsWith("{Binding ", StringComparison.Ordinal) == true)
            .Where(value => value!.Contains("ErrorMessage", StringComparison.Ordinal)
                || value.Contains("SuccessMessage", StringComparison.Ordinal)
                || value.Contains("WarningText", StringComparison.Ordinal)
                || value.Contains("DiscountAuthorizationMessage", StringComparison.Ordinal)
                || value.Contains("ShopLogo.StatusMessage", StringComparison.Ordinal))
            .ToArray();

        Assert.Empty(messageBindings);
        Assert.Contains(
            control.Descendants().Where(element => element.Name.LocalName == "TextBlock"),
            element => element.Attribute("FontFamily")?.Value == "Segoe Fluent Icons");
    }

    [Fact]
    public void AuthenticationScreens_UseSharedCenteredAuthCardAndNoFormScrolling()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var cardStyles = XDocument.Load(Path.Combine(
            desktopRoot,
            "Resources",
            "Styles",
            "AuthCard.xaml"));
        var card = mainWindow.Descendants()
            .Single(element => element.Name.LocalName == "AuthCard");
        var styleValues = cardStyles.Descendants()
            .Attributes()
            .Select(attribute => attribute.Value)
            .ToArray();

        Assert.Equal("{Binding AuthenticationShopName}", card.Attribute("ShopName")?.Value);
        Assert.DoesNotContain(
            card.Descendants(),
            element => element.Name.LocalName == "ScrollViewer");
        Assert.Contains(
            card.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding SignInCommand}"
                && element.Attribute("IsDefault")?.Value == "True");
        Assert.Contains(
            card.Descendants().Where(element => element.Name.LocalName == "TextBox"),
            element => element.Attribute(XName.Get("Name", "http://schemas.microsoft.com/winfx/2006/xaml"))
                ?.Value == "LoginUsername"
                && element.Attribute("GotKeyboardFocus")?.Value
                    == "OnAuthenticationInputGotKeyboardFocus");
        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "Style"),
            element => element.Attribute(XName.Get("Key", "http://schemas.microsoft.com/winfx/2006/xaml"))
                    ?.Value == "SetupNextDefaultButtonStyle"
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "Setter"
                    && descendant.Attribute("Property")?.Value == "IsDefault"
                    && descendant.Attribute("Value")?.Value == "True"));
        Assert.Contains(
            card.Descendants().Where(element => element.Name.LocalName == "PasswordBox"),
            element => element.Attribute("PasswordChanged")?.Value == "OnSetupPasswordChanged");
        Assert.Contains("420", styleValues);
        Assert.Contains("320", styleValues);
        Assert.Contains("{DynamicResource AppSurfaceBrush}", styleValues);
        Assert.Contains("{DynamicResource AppTextBrush}", styleValues);
        Assert.DoesNotContain(styleValues, value =>
            Regex.IsMatch(value, @"#[0-9A-Fa-f]{6}\b", RegexOptions.CultureInvariant)
            || NamedColors.Contains(value));
    }

    [Fact]
    public void CashierPage_IsMappedAndContainsSaleEntryAndCheckout()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var cashierView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Sales",
            "CashierView.xaml"));
        XNamespace xaml = "http://schemas.microsoft.com/winfx/2006/xaml";

        Assert.Equal(
            "{DynamicResource AppTextBrush}",
            cashierView.Root?.Attribute("Foreground")?.Value);
        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding Cashier}"
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type features:CashierViewModel}"));
        Assert.Contains(
            cashierView.Descendants().Where(element => element.Name.LocalName == "TextBox"),
            element => element.Attribute(xaml + "Name")?.Value == "SearchBox");
        Assert.Contains(
            cashierView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Content")?.Value
                == "{x:Static resources:Strings.CheckoutStart}");
    }

    [Fact]
    public void ProductsPage_IsMappedAndSeparatesCatalogFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var productsView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Catalog",
            "ProductsView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Attribute("DataContext")?.Value is "{Binding ProductList}"
                or "{Binding CatalogProduct}");
        Assert.Contains(
            productsView.Descendants().Where(element => element.Name.LocalName == "ListView"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding ProductList.Products}");
        Assert.Contains(
            productsView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding CatalogProduct.StartNewProductCommand}"
                && element.Attribute("Visibility")?.Value
                    == "{Binding CanManageCatalog, Converter={StaticResource BooleanToVisibilityConverter}}");
    }

    [Fact]
    public void StockPage_IsMappedAndSeparatesInventoryFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var stockView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Inventory",
            "StockView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                    && element.Attribute("Visibility")?.Value?.Contains("Stock", StringComparison.Ordinal)
                        == true
                    && element.Descendants().Any(descendant =>
                        descendant.Name.LocalName == "DataTemplate"
                        && descendant.Attribute("DataType")?.Value
                            == "{x:Type identityViewModels:MainWindowViewModel}"
                        && descendant.Descendants().Any(view =>
                            view.Name.LocalName == "StockView")));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Attribute("DataContext")?.Value == "{Binding Inventory}");
        Assert.Contains(
            stockView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Inventory.Variants}");
        Assert.Contains(
            stockView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                    == "{Binding Inventory.ReceiveStockCommand}");
    }

    [Fact]
    public void AuditPage_IsMappedToOwnerAuditView()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var auditView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Audit",
            "AuditView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "Audit",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "AuditView")));
        Assert.Contains(
            auditView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Entries}");
        Assert.Contains(
            auditView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding LoadCommand}");
    }

    [Fact]
    public void CashJournalPage_IsMappedAndSeparatesJournalFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var cashJournalView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Sales",
            "CashJournalView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "CashJournal",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "CashJournalView")));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Name.LocalName == "StackPanel"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "ConverterParameter=CashJournal",
                    StringComparison.Ordinal) == true);
        Assert.Contains(
            cashJournalView.Descendants().Where(element => element.Name.LocalName == "ItemsControl"),
            element => element.Attribute("ItemsSource")?.Value
                == "{Binding SalesOperations.CashJournalSales}");
        Assert.Contains(
            cashJournalView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding SalesOperations.PrintCashDailySummaryCommand}");
    }

    [Fact]
    public void SalesHistoryPage_IsMappedAndSeparatesHistoryFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var salesHistoryView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Sales",
            "SalesHistoryView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "Sales",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "SalesHistoryView")));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Name.LocalName == "StackPanel"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "ConverterParameter=Sales",
                    StringComparison.Ordinal) == true);
        Assert.Contains(
            salesHistoryView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding SalesOperations.Sales}");
        Assert.Contains(
            salesHistoryView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Content")?.Value
                    == "{x:Static resources:Strings.HistoryCancelSale}"
                && element.Attribute("Click")?.Value == "OnCancelSaleClick");
        Assert.Contains(
            salesHistoryView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Click")?.Value == "OnIssueSelectedInvoiceClick");
    }

    [Fact]
    public void CashSessionsPage_IsMappedAndSeparatesRemittancesAndHistoryFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var cashSessionsView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Sales",
            "CashSessionsView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "CashSessions",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "CashSessionsView")));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Name.LocalName == "StackPanel"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "ConverterParameter=CashSessions",
                    StringComparison.Ordinal) == true);
        Assert.Contains(
            cashSessionsView.Descendants().Where(element => element.Name.LocalName == "ItemsControl"),
            element => element.Attribute("ItemsSource")?.Value
                == "{Binding SalesOperations.PendingCashRemittances}");
        Assert.Contains(
            cashSessionsView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                    == "{Binding DataContext.SalesOperations.ConfirmCashRemittanceCommand, RelativeSource={RelativeSource AncestorType={x:Type Window}}}"
                && element.Attribute("CommandParameter")?.Value == "{Binding}");
        Assert.Contains(
            cashSessionsView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Sessions}");
        Assert.Contains(
            cashSessionsView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding NextPageCommand}");
    }

    [Fact]
    public void DashboardPage_IsMappedAndSeparatesSalesReportFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var dashboardView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Reports",
            "DashboardView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "Dashboard",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "DashboardView")));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Name.LocalName == "StackPanel"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "ConverterParameter=Dashboard",
                    StringComparison.Ordinal) == true);
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding SalesReport.LoadReportCommand}");
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "StatusMessage"),
            element => element.Attribute("Message")?.Value
                == "{Binding SalesReport.ErrorMessage}");
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "ComboBox"),
            element => element.Attribute("SelectedValue")?.Value
                == "{Binding SalesReport.SelectedCategoryId}");
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "ComboBox"),
            element => element.Attribute("SelectedValue")?.Value
                == "{Binding SalesReport.SelectedGender}");
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "ComboBox"),
            element => element.Attribute("SelectedValue")?.Value
                == "{Binding SalesReport.SelectedTopSellingSort}");
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "CheckBox"),
            element => element.Attribute("IsChecked")?.Value
                == "{Binding SalesReport.GroupTopProductsByVariant}");
        Assert.Contains(
            dashboardView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value
                == "{Binding SalesReport.TopSellingProducts}");
    }

    [Fact]
    public void ReportsPage_IsMappedToOwnerReportView()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var reportsView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Reports",
            "ReportsView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "ConverterParameter=Reports",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "ReportsView")));
        Assert.Contains(
            reportsView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Reports.CategorySales}");
        Assert.Contains(
            reportsView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Reports.SellerSales}");
        Assert.Contains(
            reportsView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Reports.PaymentMethodSales}");
        Assert.Contains(
            reportsView.Descendants().Where(element => element.Name.LocalName == "DataGrid"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Reports.DeadStock}");
        Assert.Contains(
            reportsView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Content")?.Value == "{x:Static resources:Strings.ReportExportCsv}"
                && element.Attribute("Command")?.Value == "{Binding Reports.ExportCsvCommand}");
        var charts = reportsView.Descendants()
            .Where(element => element.Name.LocalName == "CartesianChart")
            .ToArray();
        Assert.Equal(3, charts.Length);
        Assert.Contains(
            charts,
            chart => chart.Attribute("SeriesSource")?.Value == "{Binding Reports.CategoryChartSeries}");
        Assert.Contains(
            charts,
            chart => chart.Attribute("SeriesSource")?.Value == "{Binding Reports.SellerChartSeries}");
        Assert.Contains(
            charts,
            chart => chart.Attribute("SeriesSource")?.Value == "{Binding Reports.PaymentMethodChartSeries}");
        Assert.All(
            charts,
            chart => Assert.Contains(
                chart.Descendants().Where(element => element.Name.LocalName == "XamlColumnSeries"),
                series => series.Attribute("Values")?.Value == "{Binding Values}"));
    }

    [Fact]
    public void UsersPage_IsMappedAndSeparatesUserManagementFromMainWindow()
    {
        var sourceRoot = FindRepositoryRoot();
        var desktopRoot = Path.Combine(sourceRoot, "src", "UTech.Desktop");
        var mainWindow = XDocument.Load(Path.Combine(desktopRoot, "MainWindow.xaml"));
        var usersView = XDocument.Load(Path.Combine(
            desktopRoot,
            "Features",
            "Identity",
            "UsersView.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "ContentControl"),
            element => element.Attribute("Content")?.Value == "{Binding}"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "Users",
                    StringComparison.Ordinal) == true
                && element.Descendants().Any(descendant =>
                    descendant.Name.LocalName == "DataTemplate"
                    && descendant.Attribute("DataType")?.Value
                        == "{x:Type identityViewModels:MainWindowViewModel}"
                    && descendant.Descendants().Any(view =>
                        view.Name.LocalName == "UsersView")));
        Assert.DoesNotContain(
            mainWindow.Descendants(),
            element => element.Name.LocalName == "StackPanel"
                && element.Attribute("Visibility")?.Value?.Contains(
                    "ConverterParameter=Users",
                    StringComparison.Ordinal) == true);
        Assert.Contains(
            usersView.Descendants().Where(element => element.Name.LocalName == "ListBox"),
            element => element.Attribute("ItemsSource")?.Value == "{Binding Users}");
        Assert.Contains(
            usersView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding CreateUserCommand}");
        Assert.Contains(
            usersView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding ChangeSelectedUserRoleCommand}");
        Assert.Contains(
            usersView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding ResetUserPasswordCommand}");
        Assert.Contains(
            usersView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value == "{Binding DeactivateUserCommand}");
    }

    [Fact]
    public void ShellAndJournal_ExposeCashOpeningAndClosingActions()
    {
        var sourceRoot = FindRepositoryRoot();
        var mainWindow = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "MainWindow.xaml"));
        var cashJournalView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Sales",
            "CashJournalView.xaml"));
        var cashierView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Sales",
            "CashierView.xaml"));

        var buttons = mainWindow.Descendants()
            .Where(element => element.Name.LocalName == "Button")
            .ToArray();
        Assert.DoesNotContain(
            buttons,
            element => element.Attribute("Command")?.Value == "{Binding Shell.OpenCashierCommand}");
        Assert.Single(
            buttons,
            element => element.Attribute("Command")?.Value
                == "{Binding Cashier.OpenCashClosePanelCommand}");
        Assert.Contains(
            cashierView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding SalesOperations.OpenCashSessionCommand}");
        Assert.Contains(
            cashierView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding OpenCashClosePanelCommand}");
        Assert.Contains(
            cashJournalView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding Shell.OpenCashierCommand}");
        Assert.Contains(
            cashJournalView.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Command")?.Value
                == "{Binding Cashier.OpenCashClosePanelCommand}");
    }

    [Fact]
    public void Shell_ShowsPreviousSessionWarningAndCloseNowAction()
    {
        var sourceRoot = FindRepositoryRoot();
        var mainWindow = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "MainWindow.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "StatusMessage"),
            element => element.Attribute("Message")?.Value
                == "{Binding SalesOperations.PreviousSessionWarningText}");
        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "Button"),
            element => element.Attribute("Content")?.Value
                    == "{x:Static resources:Strings.CashCloseNow}"
                && element.Attribute("Command")?.Value
                    == "{Binding Cashier.OpenCashClosePanelCommand}");
    }

    [Fact]
    public void MainContent_IsTopAlignedWithSharedMaximumWidthAndMargins()
    {
        var sourceRoot = FindRepositoryRoot();
        var mainWindow = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "MainWindow.xaml"));

        Assert.Contains(
            mainWindow.Descendants().Where(element => element.Name.LocalName == "StackPanel"),
            element => element.Attribute("MaxWidth")?.Value == "1120"
                    && element.Attribute("HorizontalAlignment")?.Value == "Left"
                    && element.Attribute("VerticalAlignment")?.Value == "Top"
                    && element.Attribute("Margin")?.Value == "16,8,16,16");
    }

    [Fact]
    public void FiltersAndReferenceInputs_HaveVisibleLabelsAndAllDefaults()
    {
        var sourceRoot = FindRepositoryRoot();
        var app = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "App.xaml"));
        var mainWindow = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "MainWindow.xaml"));
        var productsView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Catalog",
            "ProductsView.xaml"));
        var salesHistoryView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Sales",
            "SalesHistoryView.xaml"));
        var cashSessionsView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Sales",
            "CashSessionsView.xaml"));
        var cashJournalView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Sales",
            "CashJournalView.xaml"));
        var dashboardView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Reports",
            "DashboardView.xaml"));
        var reportsView = XDocument.Load(Path.Combine(
            sourceRoot,
            "src",
            "UTech.Desktop",
            "Features",
            "Reports",
            "ReportsView.xaml"));
        var desktopElements = mainWindow.Descendants()
            .Concat(productsView.Descendants())
            .Concat(salesHistoryView.Descendants())
            .Concat(cashSessionsView.Descendants())
            .Concat(dashboardView.Descendants())
            .ToArray();
        var visibleLabels = desktopElements
            .Where(element => element.Name.LocalName == "TextBlock")
            .Select(element => element.Attribute("Text")?.Value)
            .ToArray();

        Assert.Contains("{x:Static resources:Strings.HistoryTicketFilter}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.HistoryFromDate}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.HistoryToDate}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.HistorySeller}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.CatalogSearch}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.CatalogCategoryFilter}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.CatalogGenderFilter}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.CatalogColorFilter}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.CatalogSizeFilter}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.CancellationReason}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.RefundMethod}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.HexColor}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.SizeScale}", visibleLabels);
        Assert.Contains("{x:Static resources:Strings.Order}", visibleLabels);

        Assert.Single(app.Descendants(), element =>
            element.Name.LocalName == "Style"
            && element.Attributes().SingleOrDefault(attribute => attribute.Name.LocalName == "Key")?.Value
                == "AllFilterComboBoxStyle");
        Assert.Single(app.Descendants(), element =>
            element.Name.LocalName == "BooleanToVisibilityConverter"
            && element.Attributes().Any(attribute => attribute.Name.LocalName == "Key"
                && attribute.Value == "BooleanToVisibilityConverter"));
        Assert.DoesNotContain(mainWindow.Descendants(), element =>
            element.Attributes().Any(attribute => attribute.Name.LocalName == "Key"
                && attribute.Value is "AllFilterComboBoxStyle" or "BooleanToVisibilityConverter"));
        Assert.True(productsView.Descendants()
            .Concat(salesHistoryView.Descendants())
            .Concat(cashSessionsView.Descendants())
            .Count(element =>
            element.Name.LocalName == "ComboBox"
            && element.Attribute("Style")?.Value == "{StaticResource AllFilterComboBoxStyle}") >= 6);
        Assert.Contains(dashboardView.Descendants(), element => element.Attributes().Any(attribute =>
            attribute.Value.Contains("{StaticResource BooleanToVisibilityConverter}", StringComparison.Ordinal)));
        Assert.Contains(reportsView.Descendants(), element => element.Attributes().Any(attribute =>
            attribute.Value.Contains("{StaticResource BooleanToVisibilityConverter}", StringComparison.Ordinal)));
        Assert.Contains(salesHistoryView.Descendants(), element => element.Attributes().Any(attribute =>
            attribute.Value.Contains("{StaticResource BooleanToVisibilityConverter}", StringComparison.Ordinal)));
        Assert.Contains(cashSessionsView.Descendants(), element => element.Attributes().Any(attribute =>
            attribute.Value.Contains("{StaticResource BooleanToVisibilityConverter}", StringComparison.Ordinal)));
        Assert.Contains(cashJournalView.Descendants(), element => element.Attributes().Any(attribute =>
            attribute.Value.Contains("{StaticResource BooleanToVisibilityConverter}", StringComparison.Ordinal)));
    }

    private static bool IsColorAttribute(string name) =>
        name is "Background" or "Foreground" or "BorderBrush" or "Color" or "Fill" or "Stroke";

    private static bool IsLiteralColor(string value) =>
        Regex.IsMatch(value, "^#[0-9A-Fa-f]{6}$", RegexOptions.CultureInvariant)
        || NamedColors.Contains(value);

    private static string FindRepositoryRoot()
    {
        var configuredRoot = Environment.GetEnvironmentVariable("UTECH_REPOSITORY_ROOT");
        if (!string.IsNullOrWhiteSpace(configuredRoot)
            && Directory.Exists(Path.Combine(configuredRoot, "src", "UTech.Desktop")))
        {
            return configuredRoot;
        }

        foreach (var startPath in new[] { Environment.CurrentDirectory, AppContext.BaseDirectory })
        {
            for (var directory = new DirectoryInfo(startPath);
                 directory is not null;
                 directory = directory.Parent)
            {
                if (Directory.Exists(Path.Combine(directory.FullName, "src", "UTech.Desktop")))
                {
                    return directory.FullName;
                }
            }
        }

        throw new DirectoryNotFoundException("Could not locate the U-tech source root.");
    }
}
