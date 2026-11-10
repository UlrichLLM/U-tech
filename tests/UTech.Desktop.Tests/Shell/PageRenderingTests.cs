using System.Runtime.ExceptionServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using UTech.Application.Authorization;
using UTech.Application.Features.Identity;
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
            var app = new App();
            app.InitializeComponent();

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
            window.Opacity = 0;
            window.ShowInTaskbar = false;
            window.Show();
            window.UpdateLayout();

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
                    Strings.ReportsPageTitle);
                AssertPageRenders(
                    window,
                    shell,
                    NavigationPage.CashSessions,
                    typeof(CashSessionsView),
                    Strings.CashRemittancePendingTitle);
            }
            finally
            {
                window.Close();
            }
        });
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
        var hit = VisualTreeHelper.HitTest(window, point);
        Assert.NotNull(hit);

        DependencyObject? hitElement = hit.VisualHit;
        while (hitElement is not null && !ReferenceEquals(hitElement, view))
        {
            hitElement = VisualTreeHelper.GetParent(hitElement);
        }

        Assert.Same(view, hitElement);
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
