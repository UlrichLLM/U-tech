using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using UTech.Desktop.Features.Identity;

namespace UTech.Desktop.Features.Sales;

public partial class CashierView : UserControl
{
    public CashierView()
    {
        InitializeComponent();
    }

    private void OnIsVisibleChanged(object sender, DependencyPropertyChangedEventArgs e)
    {
        if (e.NewValue is true)
        {
            if (DataContext is CashierViewModel cashier)
            {
                cashier.RefreshRole();
            }

            SearchBox.Focus();
        }
    }

    private async void OnCheckoutClick(object sender, RoutedEventArgs e)
    {
        if (Window.GetWindow(this) is MainWindow window)
        {
            await window.CheckoutAsync();
        }
    }

    private void OnDiscountOwnerPasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is CashierViewModel cashier
            && sender is PasswordBox passwordBox)
        {
            cashier.DiscountOwnerPassword = passwordBox.Password;
        }
    }

    private async void OnAuthorizeDiscountClick(object sender, RoutedEventArgs e)
    {
        if (DataContext is not CashierViewModel cashier)
        {
            return;
        }

        await cashier.AuthorizeDiscountCommand.ExecuteAsync(null);
        DiscountOwnerPassword.Clear();
    }

    private async void OnPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (DataContext is not CashierViewModel cashier)
        {
            return;
        }

        var shortcut = CashierShortcutResolver.Resolve(e.Key, Keyboard.Modifiers);
        if (shortcut == CashierShortcut.None)
        {
            return;
        }

        if (!CashierShortcutResolver.IsAllowed(
                cashier.SalesOperations.HasOpenCashSession,
                shortcut))
        {
            e.Handled = true;
            return;
        }

        switch (shortcut)
        {
            case CashierShortcut.FocusSearch:
                SearchBox.Focus();
                break;
            case CashierShortcut.RequestDiscount:
                if (cashier.IsSeller)
                {
                    cashier.RequestDiscountAuthorizationCommand.Execute(null);
                    DiscountOwnerUsernameBox.Focus();
                }
                else
                {
                    DiscountPercentBox.Focus();
                }
                break;
            case CashierShortcut.HoldCart:
                cashier.SalesOperations.HoldCurrentCartCommand.Execute(null);
                break;
            case CashierShortcut.OpenJournal:
                cashier.OpenCashJournalCommand.Execute(null);
                break;
            case CashierShortcut.OpenCashMovement:
                cashier.OpenCashMovementPanelCommand.Execute(null);
                break;
            case CashierShortcut.Checkout:
                if (Window.GetWindow(this) is MainWindow window)
                {
                    await window.CheckoutAsync();
                }

                break;
            case CashierShortcut.Reprint:
                cashier.SalesOperations.ReprintCurrentTicketCommand.Execute(null);
                break;
            case CashierShortcut.Lock:
                if (Window.GetWindow(this)?.DataContext is MainWindowViewModel main)
                {
                    main.LockScreenCommand.Execute(null);
                }

                break;
        }

        e.Handled = true;
    }
}
