using System.Windows;
using System.Windows.Controls;
using UTech.Desktop.Resources;

namespace UTech.Desktop.Controls;

public partial class StockBadge : UserControl
{
    public static readonly DependencyProperty QuantityOnHandProperty = DependencyProperty.Register(
        nameof(QuantityOnHand),
        typeof(int),
        typeof(StockBadge),
        new PropertyMetadata(0, OnStockStateChanged));

    public static readonly DependencyProperty HasLowStockProperty = DependencyProperty.Register(
        nameof(HasLowStock),
        typeof(bool),
        typeof(StockBadge),
        new PropertyMetadata(false, OnStockStateChanged));

    private static readonly DependencyPropertyKey StatusTextPropertyKey = DependencyProperty.RegisterReadOnly(
        nameof(StatusText),
        typeof(string),
        typeof(StockBadge),
        new PropertyMetadata(string.Empty));

    public static readonly DependencyProperty StatusTextProperty = StatusTextPropertyKey.DependencyProperty;

    public StockBadge()
    {
        InitializeComponent();
        UpdateStatusText();
    }

    public int QuantityOnHand
    {
        get => (int)GetValue(QuantityOnHandProperty);
        set => SetValue(QuantityOnHandProperty, value);
    }

    public bool HasLowStock
    {
        get => (bool)GetValue(HasLowStockProperty);
        set => SetValue(HasLowStockProperty, value);
    }

    public string StatusText => (string)GetValue(StatusTextProperty);

    private static void OnStockStateChanged(DependencyObject target, DependencyPropertyChangedEventArgs e) =>
        ((StockBadge)target).UpdateStatusText();

    private void UpdateStatusText() =>
        SetValue(
            StatusTextPropertyKey,
            QuantityOnHand == 0
                ? Strings.CashierOutOfStock
                : HasLowStock
                    ? Strings.CashierStockLow
                    : Strings.CashierStockAvailable);
}
