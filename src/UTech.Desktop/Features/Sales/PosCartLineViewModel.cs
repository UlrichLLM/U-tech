using CommunityToolkit.Mvvm.ComponentModel;

namespace UTech.Desktop.Features.Sales;

public sealed partial class PosCartLineViewModel : ObservableObject
{
    private int _quantity;
    private int _discountBasisPoints;
    private long _discountAmountAriary;

    internal PosCartLineViewModel(
        long variantId,
        string productCode,
        string productName,
        string variantName,
        long retailUnitPriceAriary,
        long wholesaleUnitPriceAriary,
        int quantityOnHand,
        Action changed,
        int quantity = 1,
        long productId = 0)
    {
        VariantId = variantId;
        ProductId = productId;
        ProductCode = productCode;
        ProductName = productName;
        VariantName = variantName;
        RetailUnitPriceAriary = retailUnitPriceAriary;
        WholesaleUnitPriceAriary = wholesaleUnitPriceAriary;
        QuantityOnHand = quantityOnHand;
        Changed = changed;
        _quantity = quantity;
    }

    public long VariantId { get; }

    public long ProductId { get; }

    public string ProductCode { get; }

    public string ProductName { get; }

    public string VariantName { get; }

    public long RetailUnitPriceAriary { get; }

    public long WholesaleUnitPriceAriary { get; }

    public long UnitPriceAriary => _usesWholesalePrice
        ? WholesaleUnitPriceAriary
        : RetailUnitPriceAriary;

    public bool IsWholesalePriceApplied => _usesWholesalePrice;

    public int QuantityOnHand { get; }

    public long LineSubtotalAriary => checked((long)((Int128)UnitPriceAriary * Quantity));

    internal Action Changed { get; }

    private bool _usesWholesalePrice;

    internal void SetWholesalePrice(bool usesWholesalePrice)
    {
        if (_usesWholesalePrice != usesWholesalePrice)
        {
            _usesWholesalePrice = usesWholesalePrice;
            OnPropertyChanged(nameof(UnitPriceAriary));
            OnPropertyChanged(nameof(IsWholesalePriceApplied));
            OnPropertyChanged(nameof(LineSubtotalAriary));
        }
    }

    public int Quantity
    {
        get => _quantity;
        private set
        {
            if (value is < 1 || value > QuantityOnHand || !SetProperty(ref _quantity, value))
            {
                return;
            }

            OnPropertyChanged(nameof(LineSubtotalAriary));
            OnPropertyChanged(nameof(UnitPriceAriary));
            Changed();
        }
    }

    public int DiscountBasisPoints
    {
        get => _discountBasisPoints;
        set
        {
            if (SetProperty(ref _discountBasisPoints, value))
            {
                Changed();
            }
        }
    }

    public long DiscountAmountAriary
    {
        get => _discountAmountAriary;
        set
        {
            if (SetProperty(ref _discountAmountAriary, value))
            {
                Changed();
            }
        }
    }

    internal bool IncreaseQuantity()
    {
        if (Quantity == QuantityOnHand)
        {
            return false;
        }

        Quantity++;
        return true;
    }

    internal bool DecreaseQuantity()
    {
        if (Quantity == 1)
        {
            return false;
        }

        Quantity--;
        return true;
    }
}
