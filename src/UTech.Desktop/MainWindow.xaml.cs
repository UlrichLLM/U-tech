using System.ComponentModel;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Microsoft.Win32;
using UTech.Desktop.Features.Identity;
using UTech.Desktop.Features.Invoices;
using UTech.Desktop.Features.Sales;
using UTech.Desktop.Resources;

namespace UTech.Desktop;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel _viewModel;
    private bool _isLoginPasswordVisible;

    public MainWindow(MainWindowViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = viewModel;
        _viewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    public Task InitializeAsync(CancellationToken cancellationToken) =>
        _viewModel.InitializeAsync(cancellationToken);

    private void OnMainWindowLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCapsLockWarning();
        Keyboard.Focus(_viewModel.IsSetupRequired ? SetupShopName : LoginUsername);
    }

    private void OnAuthenticationInputGotKeyboardFocus(object sender, RoutedEventArgs e) =>
        UpdateCapsLockWarning();

    private void OnAuthenticationKeyStateChanged(object sender, KeyEventArgs e) =>
        UpdateCapsLockWarning();

    private void UpdateCapsLockWarning() =>
        CapsLockWarning.Visibility = Keyboard.IsKeyToggled(Key.CapsLock)
            ? Visibility.Visible
            : Visibility.Hidden;

    private void OnSetupPasswordChanged(object sender, RoutedEventArgs e) =>
        _viewModel.Password = SetupPassword.Password;

    private void OnSetupPasswordConfirmationChanged(object sender, RoutedEventArgs e) =>
        _viewModel.PasswordConfirmation = SetupPasswordConfirmation.Password;

    private void OnLoginPasswordChanged(object sender, RoutedEventArgs e) =>
        _viewModel.Password = LoginPassword.Password;

    private void OnToggleLoginPasswordVisibility(object sender, RoutedEventArgs e)
    {
        _isLoginPasswordVisible = !_isLoginPasswordVisible;
        if (_isLoginPasswordVisible)
        {
            LoginPasswordVisible.Text = LoginPassword.Password;
            LoginPassword.Visibility = Visibility.Collapsed;
            LoginPasswordVisible.Visibility = Visibility.Visible;
            LoginPasswordVisible.CaretIndex = LoginPasswordVisible.Text.Length;
            LoginPasswordVisible.Focus();
            ToggleLoginPasswordVisibility.Content = "\uE8A7";
            ToggleLoginPasswordVisibility.ToolTip = Strings.HidePassword;
            ToggleLoginPasswordVisibility.SetCurrentValue(
                AutomationProperties.NameProperty,
                Strings.HidePassword);
        }
        else
        {
            LoginPassword.Password = LoginPasswordVisible.Text;
            LoginPasswordVisible.Visibility = Visibility.Collapsed;
            LoginPassword.Visibility = Visibility.Visible;
            LoginPassword.Focus();
            ToggleLoginPasswordVisibility.Content = "\uE890";
            ToggleLoginPasswordVisibility.ToolTip = Strings.ShowPassword;
            ToggleLoginPasswordVisibility.SetCurrentValue(
                AutomationProperties.NameProperty,
                Strings.ShowPassword);
        }
    }

    private void OnNewAccountPasswordChanged(object sender, RoutedEventArgs e) =>
        _viewModel.NewUserPassword = NewAccountPassword.Password;

    private void OnTemporaryPasswordChanged(object sender, RoutedEventArgs e) =>
        _viewModel.TemporaryPassword = TemporaryPassword.Password;

    private void OnNewPasswordChanged(object sender, RoutedEventArgs e) =>
        _viewModel.NewPassword = NewPassword.Password;

    private void OnNewPasswordConfirmationChanged(object sender, RoutedEventArgs e) =>
        _viewModel.NewPasswordConfirmation = NewPasswordConfirmation.Password;

    private void OnChooseProductImage(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Strings.ProductImageDialogTitle,
            Filter = Strings.ProductImageFileFilter,
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) == true)
        {
            _viewModel.CatalogProduct.SelectImage(dialog.FileName);
        }
    }

    private void OnClearProductImage(object sender, RoutedEventArgs e) =>
        _viewModel.CatalogProduct.ClearImage();

    private async void OnChooseShopLogoClick(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Title = Strings.ShopLogoDialogTitle,
            Filter = Strings.ShopLogoFileFilter,
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        var shopLogo = _viewModel.ShopLogo
            ?? throw new InvalidOperationException("Shop logo settings are not registered.");
        try
        {
            if (new FileInfo(dialog.FileName).Length > 2 * 1024 * 1024)
            {
                shopLogo.ErrorMessage = Strings.ShopLogoTooLarge;
                return;
            }

            var logoBytes = await File.ReadAllBytesAsync(dialog.FileName);
            using var stream = new MemoryStream(logoBytes, writable: false);
            _ = BitmapDecoder.Create(
                stream,
                BitmapCreateOptions.PreservePixelFormat,
                BitmapCacheOption.OnLoad);
            await shopLogo.SaveLogoAsync(logoBytes);
        }
        catch (IOException)
        {
            shopLogo.ErrorMessage = Strings.ShopLogoReadFailed;
        }
        catch (UnauthorizedAccessException)
        {
            shopLogo.ErrorMessage = Strings.ShopLogoReadFailed;
        }
        catch (NotSupportedException)
        {
            shopLogo.ErrorMessage = Strings.ShopLogoReadFailed;
        }
    }

    private async void OnCheckoutClick(object sender, RoutedEventArgs e)
    {
        await CheckoutAsync();
    }

    public async Task CheckoutAsync()
    {
        var operations = _viewModel.SalesOperations
            ?? throw new InvalidOperationException("Sales operations are not registered.");
        if (!operations.CanCheckout)
        {
            return;
        }

        var methods = await operations.GetPaymentMethodsAsync(CancellationToken.None);
        if (!methods.IsSuccess)
        {
            operations.ErrorMessage = methods.Error.Message;
            return;
        }

        var paymentViewModel = new PaymentDialogViewModel(_viewModel.PosCart.TotalAriary, methods.Value);
        var dialog = new PaymentWindow(paymentViewModel) { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            UTech.Application.Features.Invoices.InvoiceCustomerDetails? invoiceCustomer = null;
            if (paymentViewModel.IssueInvoice)
            {
                var customerDialog = new InvoiceCustomerWindow { Owner = this };
                if (customerDialog.ShowDialog() != true)
                {
                    return;
                }

                invoiceCustomer = customerDialog.Customer;
            }

            await operations.CompleteSaleAsync(
                paymentViewModel.Payments,
                CancellationToken.None,
                invoiceCustomer);
        }
    }

    private async void OnIssueSelectedInvoiceClick(object sender, RoutedEventArgs e)
    {
        var operations = _viewModel.SalesOperations
            ?? throw new InvalidOperationException("Sales operations are not registered.");
        if (operations.SelectedSale is not { } sale)
        {
            return;
        }

        await IssueInvoiceAsync(operations, sale.Id);
    }

    private async void OnIssueJournalInvoiceClick(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { DataContext: UTech.Domain.Cash.CashJournalSale sale }
            || sale.SaleId <= 0)
        {
            return;
        }

        var operations = _viewModel.SalesOperations
            ?? throw new InvalidOperationException("Sales operations are not registered.");
        await IssueInvoiceAsync(operations, sale.SaleId);
    }

    private async Task IssueInvoiceAsync(SalesOperationsViewModel operations, long saleId)
    {
        var dialog = new InvoiceCustomerWindow { Owner = this };
        if (dialog.ShowDialog() == true)
        {
            await operations.IssueInvoiceAsync(saleId, dialog.Customer);
        }
    }

    private void OnCancelSaleClick(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(
                this,
                Strings.ConfirmSaleCancellation,
                Strings.HistoryCancelSale,
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        var operations = _viewModel.SalesOperations
            ?? throw new InvalidOperationException("Sales operations are not registered.");
        operations.CancelSelectedSaleCommand.Execute(null);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if ((e.PropertyName == nameof(MainWindowViewModel.IsSetupRequired)
                && !_viewModel.IsSetupRequired)
            || (e.PropertyName == nameof(MainWindowViewModel.IsAuthenticated)
                && !_viewModel.IsAuthenticated))
        {
            Dispatcher.BeginInvoke(new Action(() => Keyboard.Focus(LoginUsername)));
        }

        if (e.PropertyName == nameof(MainWindowViewModel.Password) && _viewModel.Password.Length == 0)
        {
            SetupPassword.Clear();
            LoginPassword.Clear();
            LoginPasswordVisible.Clear();
            LoginPasswordVisible.Visibility = Visibility.Collapsed;
            LoginPassword.Visibility = Visibility.Visible;
            _isLoginPasswordVisible = false;
            ToggleLoginPasswordVisibility.Content = "\uE890";
            ToggleLoginPasswordVisibility.ToolTip = Strings.ShowPassword;
            ToggleLoginPasswordVisibility.SetCurrentValue(
                AutomationProperties.NameProperty,
                Strings.ShowPassword);
        }

        if (e.PropertyName == nameof(MainWindowViewModel.PasswordConfirmation)
            && _viewModel.PasswordConfirmation.Length == 0)
        {
            SetupPasswordConfirmation.Clear();
        }

        if (e.PropertyName == nameof(MainWindowViewModel.NewUserPassword)
            && _viewModel.NewUserPassword.Length == 0)
        {
            NewAccountPassword.Clear();
        }

        if (e.PropertyName == nameof(MainWindowViewModel.TemporaryPassword)
            && _viewModel.TemporaryPassword.Length == 0)
        {
            TemporaryPassword.Clear();
        }

        if (e.PropertyName == nameof(MainWindowViewModel.NewPassword)
            && _viewModel.NewPassword.Length == 0)
        {
            NewPassword.Clear();
        }

        if (e.PropertyName == nameof(MainWindowViewModel.NewPasswordConfirmation)
            && _viewModel.NewPasswordConfirmation.Length == 0)
        {
            NewPasswordConfirmation.Clear();
        }
    }
}
