using System.Collections.ObjectModel;
using System.Collections.Specialized;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Sales;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Resources;
using UTech.Domain.Common;
using UTech.Domain.Sales;

namespace UTech.Desktop.Features.Sales;

public sealed partial class PosCartViewModel : ObservableObject
{
    private readonly ProductListViewModel _productList;
    private readonly GetCartDiscountPolicyHandler _discountPolicyHandler;

    public PosCartViewModel(
        ProductListViewModel productList,
        GetCartDiscountPolicyHandler discountPolicyHandler)
    {
        _productList = productList;
        _discountPolicyHandler = discountPolicyHandler;
        productList.PropertyChanged += OnProductListPropertyChanged;
        Lines.CollectionChanged += OnLinesChanged;
    }

    private void OnLinesChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        OnPropertyChanged(nameof(IsEmpty));
        NotifyCartCommands();
    }

    public ObservableCollection<PosCartLineViewModel> Lines { get; } = [];

    public bool IsEmpty => Lines.Count == 0;

    [ObservableProperty]
    private int _maximumDiscountBasisPoints;

    [ObservableProperty]
    private int _globalDiscountBasisPoints;

    [ObservableProperty]
    private long _globalDiscountAmountAriary;

    [ObservableProperty]
    private long _subtotalAriary;

    [ObservableProperty]
    private long _lineDiscountAriary;

    [ObservableProperty]
    private long _globalDiscountAriary;

    [ObservableProperty]
    private long _totalDiscountAriary;

    [ObservableProperty]
    private long _totalAriary;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    public bool CanAddSelectedVariant =>
        _productList.SelectedProduct is not null
        && _productList.SelectedVariant is { IsActive: true, QuantityOnHand: > 0 };

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var result = await _discountPolicyHandler.ExecuteAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        MaximumDiscountBasisPoints = result.Value;
        Recalculate();
    }

    public void Clear()
    {
        Lines.Clear();
        MaximumDiscountBasisPoints = 0;
        GlobalDiscountBasisPoints = 0;
        GlobalDiscountAmountAriary = 0;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        Recalculate();
    }

    public void ResetCart()
    {
        ClearCart();
    }

    public void LoadHeldCart(HeldCart cart)
    {
        Lines.Clear();
        foreach (var line in cart.Lines)
        {
            var cartLine = new PosCartLineViewModel(
                line.VariantId,
                string.Empty,
                line.ProductName,
                line.VariantName,
                line.RetailUnitPriceAr,
                line.WholesaleUnitPriceAr,
                line.QuantityOnHand,
                Recalculate,
                line.Quantity,
                line.ProductId)
            {
                DiscountBasisPoints = line.DiscountBasisPoints,
                DiscountAmountAriary = line.DiscountAmountAr
            };
            Lines.Add(cartLine);
        }

        GlobalDiscountBasisPoints = cart.GlobalDiscountBasisPoints;
        GlobalDiscountAmountAriary = cart.GlobalDiscountAmountAr;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        Recalculate();
    }

    [RelayCommand(CanExecute = nameof(CanAddSelectedVariant))]
    private void AddSelectedVariant()
    {
        if (!CanAddSelectedVariant
            || _productList.SelectedProduct is not { } product
            || _productList.SelectedVariant is not { } variant)
        {
            return;
        }

        var existing = Lines.FirstOrDefault(line => line.VariantId == variant.Id);
        if (existing is not null)
        {
            if (!existing.IncreaseQuantity())
            {
                ErrorMessage = Strings.PosCartStockLimit;
            }

            return;
        }

        Lines.Add(new PosCartLineViewModel(
            variant.Id,
            product.Code,
            product.Name,
            variant.DisplayName,
            variant.UnitPriceAr,
            variant.WholesaleUnitPriceAr,
            variant.QuantityOnHand,
            Recalculate,
            productId: product.Id));
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        Recalculate();
        NotifyCartCommands();
    }

    [RelayCommand]
    private void IncreaseLine(PosCartLineViewModel? line)
    {
        if (line is null || !Lines.Contains(line))
        {
            return;
        }

        if (!line.IncreaseQuantity())
        {
            ErrorMessage = Strings.PosCartStockLimit;
        }
    }

    [RelayCommand]
    private void DecreaseLine(PosCartLineViewModel? line)
    {
        if (line is null || !Lines.Contains(line))
        {
            return;
        }

        if (!line.DecreaseQuantity())
        {
            ErrorMessage = Strings.PosCartMinimumQuantity;
        }
    }

    [RelayCommand]
    private void RemoveLine(PosCartLineViewModel? line)
    {
        if (line is not null && Lines.Remove(line))
        {
            ErrorMessage = string.Empty;
            Recalculate();
            NotifyCartCommands();
        }
    }

    public bool CanClearCart => !IsEmpty;

    [RelayCommand(CanExecute = nameof(CanClearCart))]
    private void ClearCart()
    {
        Lines.Clear();
        GlobalDiscountBasisPoints = 0;
        GlobalDiscountAmountAriary = 0;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        Recalculate();
        NotifyCartCommands();
    }

    private void Recalculate()
    {
        var wholesaleProductIds = Lines
            .GroupBy(line => line.ProductId > 0 ? line.ProductId : -line.VariantId)
            .Where(group => group.Sum(line => line.Quantity) >= 3)
            .Select(group => group.Key)
            .ToHashSet();
        foreach (var line in Lines)
        {
            var productKey = line.ProductId > 0 ? line.ProductId : -line.VariantId;
            line.SetWholesalePrice(wholesaleProductIds.Contains(productKey));
        }

        var result = CartDiscountCalculator.Calculate(
            Lines.Select(line => new CartDiscountLine(
                Money.FromAriary(line.UnitPriceAriary),
                line.Quantity,
                line.DiscountBasisPoints,
                line.DiscountAmountAriary))
                .ToArray(),
            GlobalDiscountBasisPoints,
            GlobalDiscountAmountAriary,
            MaximumDiscountBasisPoints);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        ErrorMessage = string.Empty;
        SubtotalAriary = result.Value.Subtotal.Ariary;
        LineDiscountAriary = result.Value.LineDiscount.Ariary;
        GlobalDiscountAriary = result.Value.GlobalDiscount.Ariary;
        TotalDiscountAriary = result.Value.TotalDiscount.Ariary;
        TotalAriary = result.Value.Total.Ariary;
        OnPropertyChanged(nameof(CanAddSelectedVariant));
        AddSelectedVariantCommand.NotifyCanExecuteChanged();
    }

    private void NotifyCartCommands()
    {
        OnPropertyChanged(nameof(CanAddSelectedVariant));
        OnPropertyChanged(nameof(CanClearCart));
        AddSelectedVariantCommand.NotifyCanExecuteChanged();
        ClearCartCommand.NotifyCanExecuteChanged();
    }

    private void OnProductListPropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ProductListViewModel.SelectedProduct)
            or nameof(ProductListViewModel.SelectedVariant))
        {
            NotifyCartCommands();
        }
    }

    partial void OnGlobalDiscountBasisPointsChanged(int value) => Recalculate();

    partial void OnGlobalDiscountAmountAriaryChanged(long value) => Recalculate();

    partial void OnMaximumDiscountBasisPointsChanged(int value) => Recalculate();
}
