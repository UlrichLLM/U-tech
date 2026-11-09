using System.Windows;
using System.Windows.Controls;

namespace UTech.Desktop.Features.Sales;

public partial class CashJournalView : UserControl
{
    public CashJournalView()
    {
        InitializeComponent();
    }

    private async void OnIssueJournalInvoiceClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UTech.Domain.Cash.CashJournalSale sale }
            || sale.SaleId <= 0)
        {
            return;
        }

        var owner = Window.GetWindow(this) as MainWindow
            ?? throw new InvalidOperationException("The cash journal view must be attached to the main window.");
        await owner.IssueJournalInvoiceAsync(sale.SaleId);
    }
}
