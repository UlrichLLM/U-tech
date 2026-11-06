using System.Windows;
using UTech.Application.Features.Invoices;

namespace UTech.Desktop.Features.Invoices;

public partial class InvoiceCustomerWindow : Window
{
    public InvoiceCustomerWindow()
    {
        InitializeComponent();
    }

    public InvoiceCustomerDetails Customer =>
        new(CustomerName.Text, CustomerNif.Text, CustomerAddress.Text);

    private void OnIssueClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CustomerName.Text))
        {
            CustomerName.Focus();
            return;
        }

        DialogResult = true;
    }
}
