using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Audit;
using UTech.Application.Features.Identity;
using UTech.Desktop.Controls;
using UTech.Desktop.Features.Audit;
using UTech.Desktop.Features.Identity;
using UTech.Desktop.Features.Reports;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Resources;
using UTech.Desktop.Shell;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Shell;

[Collection(WpfTestGroup.Name)]
public sealed class PageRenderingTests
{
    [Fact]
    public void Bug_M5UX_EmptyViews_RendersDashboardReportsAndCashSessions()
    {
        RunOnSta(() =>
        {
            EnsureApplication();

            var stockBadge = new StockBadge { QuantityOnHand = 8 };
            Assert.Equal(Strings.CashierStockAvailable, stockBadge.StatusText);
            stockBadge.HasLowStock = true;
            Assert.Equal(Strings.CashierStockLow, stockBadge.StatusText);
            stockBadge.QuantityOnHand = 0;
            Assert.Equal(Strings.CashierOutOfStock, stockBadge.StatusText);

            var emptyState = new EmptyState { Description = "Aide" };
            Assert.True(emptyState.HasDescription);
            emptyState.ActionText = "Réessayer";
            emptyState.ActionCommand = ApplicationCommands.Copy;
            Assert.True(emptyState.HasAction);
            emptyState.ActionCommand = null;
            Assert.False(emptyState.HasAction);
            emptyState.Description = string.Empty;
            Assert.False(emptyState.HasDescription);

            var toast = new ToastHost { Message = "Enregistré", Kind = StatusMessageKind.Success };
            Assert.True(toast.IsSuccess);
            Assert.False(toast.IsError);
            toast.Kind = StatusMessageKind.Error;
            Assert.False(toast.IsSuccess);
            Assert.True(toast.IsError);

            var session = new UserSession();
            session.SignIn(new AuthenticatedUser(42, "owner", "Owner", Role.Owner, false));
            var navigation = new NavigationService(new AuthorizationService(session), session);
            var shell = new ShellViewModel(navigation, session);
            shell.OnSignedIn();

            var viewModel = new MainWindowViewModel(
                null!,
                null!,
                null!,
                null!,
                null!,
                null!,
                null!,
                null!,
                null!,
                session,
                null!,
                null!,
                null!,
                null!,
                null!,
                shell: shell)
            {
                IsAuthenticated = true
            };
            var window = new MainWindow(viewModel);
            window.ShowInTaskbar = false;
            window.Show();
            window.UpdateLayout();
            window.Dispatcher.Invoke(
                System.Windows.Threading.DispatcherPriority.ApplicationIdle,
                new Action(window.UpdateLayout));

            try
            {
                AssertPageRenders(
                    window,
                    shell,
                    NavigationPage.Dashboard,
                    typeof(DashboardView),
                    Strings.ReportTopProductsTitle);
                AssertPageRenders(
                    window,
                    shell,
                    NavigationPage.Reports,
                    typeof(ReportsView),
                    Strings.ReportCategoryChartTitle);
                AssertPageRenders(
                    window,
                    shell,
                    NavigationPage.CashSessions,
                    typeof(CashSessionsView),
                    Strings.CashRemittancePendingTitle);

                var audit = new AuditViewModel(
                    new AuditLogHandler(
                        new SingleEntryAuditLogStore(),
                        new AuthorizationService(session)));
                audit.InitializeAsync([], CancellationToken.None).GetAwaiter().GetResult();
                var auditViewModel = new MainWindowViewModel(
                    null!,
                    null!,
                    null!,
                    null!,
                    null!,
                    null!,
                    null!,
                    null!,
                    null!,
                    session,
                    null!,
                    null!,
                    null!,
                    null!,
                    null!,
                    audit: audit);
                var auditView = new AuditView { DataContext = auditViewModel };
                auditView.Measure(new Size(1200, 800));
                auditView.Arrange(new Rect(0, 0, 1200, 800));
                auditView.UpdateLayout();

                var auditGrid = Assert.Single(FindVisualChildren(auditView).OfType<DataGrid>());
                Assert.Single(auditGrid.Items.Cast<object>());
                var pageStatus = FindVisualChildren(auditView)
                    .OfType<TextBlock>()
                    .Single(element => element.Text == audit.PageDescription);
                Assert.Equal(Visibility.Visible, pageStatus.Visibility);
            }
            finally
            {
                window.Close();
            }
        });
    }

    private sealed class SingleEntryAuditLogStore : IAuditLogStore
    {
        private static readonly PagedAuditLogs Page = new(
            [new AuditLogItem(
                1,
                new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc),
                "PAPA Ulrich",
                "SaleCompleted",
                "Sale",
                25,
                null)],
            1,
            0,
            25);

        public Task<PagedAuditLogs> GetAsync(
            AuditLogQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(Page);
    }

    private static void AssertPageRenders(
        MainWindow window,
        ShellViewModel shell,
        NavigationPage page,
        Type expectedViewType,
        string expectedLabel)
    {
        shell.NavigateCommand.Execute(page);
        window.UpdateLayout();
        window.Dispatcher.Invoke(
            System.Windows.Threading.DispatcherPriority.ApplicationIdle,
            new Action(window.UpdateLayout));

        var view = Assert.Single(
            FindVisualChildren(window),
            element => element.GetType() == expectedViewType
                && element.Visibility == Visibility.Visible);
        Assert.IsType<MainWindowViewModel>(view.DataContext);
        var textBlocks = FindVisualChildren(view).OfType<TextBlock>().ToArray();
        Assert.True(
            textBlocks.Any(element => element.Text == expectedLabel
                && element.Visibility == Visibility.Visible
                && element.ActualWidth > 0
                && element.ActualHeight > 0),
            $"{expectedViewType.Name} labels: {string.Join(" | ", textBlocks.Select(element => element.Text))}");
        var label = Assert.Single(textBlocks, element => element.Text == expectedLabel
            && element.Visibility == Visibility.Visible
            && element.ActualWidth > 0
            && element.ActualHeight > 0);
        var point = label.TranslatePoint(
            new Point(label.ActualWidth / 2, label.ActualHeight / 2),
            window);
        var hit = window.InputHitTest(point);
        Assert.NotNull(hit);

        DependencyObject? hitElement = hit as DependencyObject;
        var hitPath = new List<string>();
        while (hitElement is not null && !ReferenceEquals(hitElement, view))
        {
            hitPath.Add(hitElement.GetType().FullName ?? hitElement.GetType().Name);
            hitElement = VisualTreeHelper.GetParent(hitElement);
        }

        Assert.True(
            ReferenceEquals(view, hitElement),
            $"Hit target {hit?.GetType().FullName} at {point}; path {string.Join(" -> ", hitPath)} did not resolve to {expectedViewType.FullName}. "
            + $"Authentication state: {((MainWindowViewModel)window.DataContext).IsAuthenticated}; "
            + $"card visibility: {FindVisualChildren(window).OfType<UTech.Desktop.Controls.AuthCard>().Single().Visibility}.");
    }

    private static IEnumerable<FrameworkElement> FindVisualChildren(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is FrameworkElement element)
            {
                yield return element;
            }

            foreach (var descendant in FindVisualChildren(child))
            {
                yield return descendant;
            }
        }
    }

    private static void EnsureApplication()
    {
        if (System.Windows.Application.Current is not null)
        {
            return;
        }

        var app = new App();
        app.InitializeComponent();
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
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}

[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class WpfTestGroup
{
    public const string Name = "WPF UI";
}
