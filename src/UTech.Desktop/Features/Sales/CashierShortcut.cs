using System.Windows.Input;

namespace UTech.Desktop.Features.Sales;

public enum CashierShortcut
{
    None,
    FocusSearch,
    RequestDiscount,
    HoldCart,
    OpenJournal,
    OpenCashMovement,
    Checkout,
    Reprint,
    Lock
}

public static class CashierShortcutResolver
{
    public static bool IsAllowed(bool hasOpenCashSession, CashierShortcut shortcut) =>
        hasOpenCashSession || shortcut == CashierShortcut.Lock;

    public static CashierShortcut Resolve(Key key, ModifierKeys modifiers)
    {
        if (modifiers == ModifierKeys.Control)
        {
            return key switch
            {
                Key.P => CashierShortcut.Reprint,
                Key.L => CashierShortcut.Lock,
                _ => CashierShortcut.None
            };
        }

        if (modifiers != ModifierKeys.None)
        {
            return CashierShortcut.None;
        }

        return key switch
        {
            Key.F2 => CashierShortcut.FocusSearch,
            Key.F3 => CashierShortcut.RequestDiscount,
            Key.F4 => CashierShortcut.HoldCart,
            Key.F6 => CashierShortcut.OpenJournal,
            Key.F9 => CashierShortcut.OpenCashMovement,
            Key.F12 => CashierShortcut.Checkout,
            _ => CashierShortcut.None
        };
    }
}
