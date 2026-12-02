using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Markup;
using System.Windows.Threading;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Serilog;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Audit;
using UTech.Application.Features.Backup;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Identity;
using UTech.Application.Features.Inventory;
using UTech.Application.Features.Invoices;
using UTech.Application.Features.Printing;
using UTech.Application.Features.ReferenceData;
using UTech.Application.Features.Reports;
using UTech.Application.Features.Sales;
using UTech.Application.Features.Settings;
using UTech.Application.Security;
using UTech.Application.Time;
using UTech.Desktop.Features.Audit;
using UTech.Desktop.Features.Backup;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Identity;
using UTech.Desktop.Features.Inventory;
using UTech.Desktop.Features.Invoices;
using UTech.Desktop.Features.Printing;
using UTech.Desktop.Features.ReferenceData;
using UTech.Desktop.Features.Reports;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Features.Settings;
using UTech.Desktop.Resources;
using UTech.Desktop.Shell;
using UTech.Infrastructure.Images;
using UTech.Infrastructure.Persistence;
using UTech.Infrastructure.Printing;
using UTech.Infrastructure.Security;

namespace UTech.Desktop;

public partial class App : System.Windows.Application
{
    private const string MutexName = "U-tech-Desktop-SingleInstance";
    private static readonly Mutex InstanceMutex = new(false, MutexName);
    private bool _ownsInstanceMutex;
    private bool _restartRequested;
    private IHost? _host;
    private IServiceScope? _windowScope;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        var themeDictionary = Resources.MergedDictionaries.Single(dictionary =>
            dictionary.Source?.OriginalString.EndsWith("Theme.xaml", StringComparison.Ordinal) == true);
        WindowsThemeManager.Start(this, themeDictionary);

        CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("fr-FR");
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage("fr-FR")));

        if (!InstanceMutex.WaitOne(TimeSpan.Zero))
        {
            MessageBox.Show(
                Strings.AnotherInstanceRunning,
                Strings.ApplicationName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        _ownsInstanceMutex = true;
        try
        {
            ConfigureLogging();
            DispatcherUnhandledException += OnDispatcherUnhandledException;
            _host = CreateHost();
            await _host.StartAsync();

            await using (var context = _host.Services.GetRequiredService<UTechDbContext>())
            {
                await _host.Services.GetRequiredService<SqliteMigrationCoordinator>()
                    .MigrateAsync(context, CancellationToken.None);
            }

            using (var backupScope = _host.Services.CreateScope())
            {
                var automaticBackup = await backupScope.ServiceProvider
                    .GetRequiredService<IBackupService>()
                    .CreateDailyIfDueAsync(CancellationToken.None);
                if (!automaticBackup.IsSuccess)
                {
                    Log.Error("Automatic startup backup failed: {ErrorCode}", automaticBackup.Error.Code);
                    MessageBox.Show(
                        Strings.BackupAutomaticFailure,
                        Strings.ApplicationName,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
                else if (automaticBackup.Value is { } backup
                    && (backup.RemovableCopyFailures > 0 || backup.RetentionWarning))
                {
                    Log.Warning(
                        "Automatic backup completed with warnings. USB failures: {UsbFailures}; retention warning: {RetentionWarning}",
                        backup.RemovableCopyFailures,
                        backup.RetentionWarning);
                    MessageBox.Show(
                        Strings.BackupAutomaticWarning,
                        Strings.ApplicationName,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }
            }

            _windowScope = _host.Services.CreateScope();
            var mainWindow = _windowScope.ServiceProvider.GetRequiredService<MainWindow>();
            await mainWindow.InitializeAsync(CancellationToken.None);
            MainWindow = mainWindow;
            mainWindow.Show();
        }
        catch (Exception exception)
        {
            Log.Error(exception, "Application startup failed");
            MessageBox.Show(
                Strings.StartupFailed,
                Strings.ApplicationName,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Shutdown(1);
        }
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        WindowsThemeManager.Stop();
        if (_host is not null)
        {
            await _host.StopAsync();
            _windowScope?.Dispose();
            _host.Dispose();
        }

        Log.CloseAndFlush();
        if (_ownsInstanceMutex)
        {
            InstanceMutex.ReleaseMutex();
            _ownsInstanceMutex = false;
        }

        InstanceMutex.Dispose();
        if (_restartRequested)
        {
            RestartProcess();
        }

        base.OnExit(e);
    }

    public void RequestRestart()
    {
        _restartRequested = true;
        Shutdown();
    }

    private static IHost CreateHost()
    {
        var host = Host.CreateDefaultBuilder()
            .UseSerilog()
            .ConfigureServices((_, services) =>
            {
                var dataDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                    "U-tech",
                    "data");
                Directory.CreateDirectory(dataDirectory);

                services.AddSingleton(TimeProvider.System);
                services.AddSingleton<IBusinessClock, BusinessClock>();
                services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
                services.AddSingleton<UserSession>();
                services.AddSingleton<ICurrentUser>(provider => provider.GetRequiredService<UserSession>());
                services.AddSingleton<SqliteConnectionInterceptor>();
                services.AddSingleton<SqliteMigrationCoordinator>();
                services.AddSingleton<IRemovableDriveCatalog, WindowsRemovableDriveCatalog>();
                services.AddDbContext<UTechDbContext>((provider, options) =>
                {
                    options.UseSqlite($"Data Source={Path.Combine(dataDirectory, "utech.db")}");
                    options.AddInterceptors(provider.GetRequiredService<SqliteConnectionInterceptor>());
                });
                services.AddTransient<IAuthorizationService, AuthorizationService>();
                services.AddScoped<IIdentityStore, EfIdentityStore>();
                services.AddScoped<IReferenceDataStore, EfReferenceDataStore>();
                services.AddScoped<ICatalogStore, EfCatalogStore>();
                services.AddScoped<IProductLifecycleStore, EfCatalogStore>();
                services.AddScoped<IInventoryStore, EfInventoryStore>();
                services.AddScoped<ICartDiscountPolicyStore, EfCartDiscountPolicyStore>();
                services.AddScoped<ISalesStore, EfSalesStore>();
                services.AddScoped<ISalesReportStore, EfSalesReportStore>();
                services.AddScoped<IReceiptStore, EfReceiptStore>();
                services.AddScoped<IInvoiceStore, EfInvoiceStore>();
                services.AddScoped<IInvoicePdfRenderer, QuestPdfInvoiceRenderer>();
                services.AddScoped<IInvoiceFileDelivery, LocalInvoiceFileDelivery>();
                services.AddScoped<IReportCsvFileDelivery, LocalReportCsvFileDelivery>();
                services.AddScoped<ICashSessionStore, EfCashSessionStore>();
                services.AddScoped<ICashSessionHistoryStore, EfCashSessionHistoryStore>();
                services.AddScoped<IAuditLogStore, EfAuditLogStore>();
                services.AddScoped<ICashRemittanceStore, EfCashRemittanceStore>();
                services.AddScoped<ICashSessionBackup, SqliteCashSessionBackup>();
                services.AddScoped<IBackupService, SqliteBackupService>();
                services.AddScoped<IApplicationResetService>(provider =>
                    new SqliteApplicationResetService(
                        provider.GetRequiredService<UTechDbContext>(),
                        dataDirectory,
                        provider.GetRequiredService<TimeProvider>()));
                services.AddScoped<IPrinterSettingsStore, EfPrinterSettingsStore>();
                services.AddScoped<IShopProfileStore, EfShopProfileStore>();
                services.AddScoped<IShopLogoStore, EfShopLogoStore>();
                services.AddSingleton<IInstalledPrinterCatalog, WindowsPrinterCatalog>();
                services.AddScoped<IReceiptTransport, RawSpoolerTransport>();
                services.AddScoped<IReceiptPrinter, EscPosReceiptPrinter>();
                services.AddScoped<INumberSequence, EfNumberSequence>();
                services.AddSingleton<IProductImageStorage>(
                    _ => new ProductImageStorage(dataDirectory));
                services.AddTransient<SetupOwnerHandler>();
                services.AddTransient<SignInHandler>();
                services.AddTransient<ListUsersHandler>();
                services.AddTransient<CreateUserHandler>();
                services.AddTransient<DeactivateUserHandler>();
                services.AddTransient<ChangeUserRoleHandler>();
                services.AddTransient<ResetUserPasswordHandler>();
                services.AddTransient<CompletePasswordChangeHandler>();
                services.AddTransient<PrinterSettingsHandler>();
                services.AddTransient<ShopProfileHandler>();
                services.AddTransient<CreateBackupHandler>();
                services.AddTransient<RestoreBackupHandler>();
                services.AddTransient<ResetApplicationHandler>();
                services.AddTransient<ShopLogoHandler>();
                services.AddTransient<ShopLogoViewModel>();
                services.AddTransient<BackupViewModel>();
                services.AddTransient<TestReceiptPrinterHandler>();
                services.AddTransient<ReferenceDataHandler>();
                services.AddTransient<ReferenceDataViewModel>();
                services.AddTransient<CreateProductHandler>();
                services.AddTransient<ListProductsHandler>();
                services.AddTransient<ProductLifecycleHandler>();
                services.AddTransient<InventoryHandler>();
                services.AddTransient<GetCartDiscountPolicyHandler>();
                services.AddTransient<OpenCashSessionHandler>();
                services.AddTransient<CloseCashSessionHandler>();
                services.AddTransient<RecordCashMovementHandler>();
                services.AddTransient<CashJournalHandler>();
                services.AddTransient<CashRemittanceHandler>();
                services.AddTransient<CashSessionHistoryHandler>();
                services.AddTransient<AuditLogHandler>();
                services.AddTransient<CompleteSaleHandler>();
                services.AddTransient<PrintSaleReceiptHandler>();
                services.AddTransient<PrintCashReportHandler>();
                services.AddTransient<IssueInvoiceHandler>();
                services.AddTransient<ListPaymentMethodsHandler>();
                services.AddTransient<HoldCartHandler>();
                services.AddTransient<ResumeHeldCartHandler>();
                services.AddTransient<CancelSaleHandler>();
                services.AddTransient<SalesHistoryHandler>();
                services.AddTransient<GetSalesPerformanceHandler>();
                services.AddTransient<GetTopSellingProductsHandler>();
                services.AddTransient<GetSalesAnalysisHandler>();
                services.AddTransient<CatalogProductViewModel>();
                services.AddScoped<ProductListViewModel>();
                services.AddTransient<InventoryViewModel>();
                services.AddScoped<PosCartViewModel>();
                services.AddScoped<HeldCartStore>();
                services.AddScoped<SalesOperationsViewModel>();
                services.AddScoped<SalesReportViewModel>();
                services.AddScoped<ReportsViewModel>();
                services.AddTransient<CashSessionHistoryViewModel>();
                services.AddTransient<AuditViewModel>();
                services.AddTransient<PrinterSettingsViewModel>();
                services.AddTransient<ShopProfileViewModel>();
                services.AddTransient<NavigationService>();
                services.AddTransient<ShellViewModel>();
                services.AddTransient<MainWindowViewModel>();
                services.AddTransient<MainWindow>();
            })
            .Build();

        return host;
    }

    private static void RestartProcess()
    {
        var executablePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            Log.Error("Application restart failed because the executable path is unavailable.");
            MessageBox.Show(
                Strings.ResetApplicationRestartFailed,
                Strings.ResetApplicationTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo(executablePath) { UseShellExecute = true });
        }
        catch (Exception exception) when (exception is Win32Exception
            or InvalidOperationException
            or FileNotFoundException)
        {
            Log.Error(exception, "Application restart failed");
            MessageBox.Show(
                Strings.ResetApplicationRestartFailed,
                Strings.ResetApplicationTitle,
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private static void ConfigureLogging()
    {
        var logDirectory = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
            "U-tech",
            "logs");
        Directory.CreateDirectory(logDirectory);
        Log.Logger = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                Path.Combine(logDirectory, "utech-.log"),
                formatProvider: System.Globalization.CultureInfo.InvariantCulture,
                rollingInterval: RollingInterval.Day)
            .CreateLogger();
    }

    private static void OnDispatcherUnhandledException(
        object sender,
        DispatcherUnhandledExceptionEventArgs e)
    {
        Log.Error(e.Exception, "Unhandled desktop exception");
        MessageBox.Show(
            Strings.UnexpectedError,
            Strings.ApplicationName,
            MessageBoxButton.OK,
            MessageBoxImage.Error);
        e.Handled = true;
    }
}
