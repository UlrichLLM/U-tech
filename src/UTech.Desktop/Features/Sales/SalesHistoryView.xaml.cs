using System.Windows;
using System.Windows.Controls;

namespace UTech.Desktop.Features.Sales;

public partial class SalesHistoryView : UserControl
{
    public SalesHistoryView()
    {
        InitializeComponent();
    }

    private async void OnIssueSelectedInvoiceClick(object sender, RoutedEventArgs e)
    {
        var owner = Window.GetWindow(this) as MainWindow
            ?? throw new InvalidOperationException("The sales history view must be attached to the main window.");
        await owner.IssueSelectedInvoiceAsync();
    }

    private void OnCancelSaleClick(object sender, RoutedEventArgs e)
    {
        var owner = Window.GetWindow(this) as MainWindow
            ?? throw new InvalidOperationException("The sales history view must be attached to the main window.");
        owner.ConfirmSelectedSaleCancellation();
    }
}
