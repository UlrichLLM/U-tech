using System.Windows;

namespace UTech.Desktop.Features.Sales;

public partial class PaymentWindow : Window
{
    private readonly PaymentDialogViewModel _viewModel;

    public PaymentWindow(PaymentDialogViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
    }

    private void OnConfirmClick(object sender, RoutedEventArgs e)
    {
        if (_viewModel.TryConfirm())
        {
            DialogResult = true;
        }
    }
}
