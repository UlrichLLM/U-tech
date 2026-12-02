using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Inventory;
using UTech.Desktop.Resources;
using UTech.Domain.Common;
using UTech.Domain.Inventory;

namespace UTech.Desktop.Features.Inventory;

public sealed partial class InventoryViewModel(InventoryHandler handler) : ObservableObject, IDisposable
{
    private const int PageSize = 100;
    private const int HistoryPageSize = 50;
    private static readonly CompositeFormat MovementSavedFormat =
        CompositeFormat.Parse(Strings.InventoryMovementSaved);
    private static readonly CompositeFormat PageStatusFormat =
        CompositeFormat.Parse(Strings.InventoryPageStatus);
    private static readonly CompositeFormat ValuationFormat =
        CompositeFormat.Parse(Strings.InventoryValuation);
    private CancellationTokenSource? _historyCancellation;
    private bool _isClearing;

    public ObservableCollection<InventoryVariantItem> Variants { get; } = [];

    public ObservableCollection<InventoryMovementRow> Movements { get; } = [];

    [ObservableProperty]
    private InventoryVariantItem? _selectedVariant;

    [ObservableProperty]
    private bool _lowStockOnly;

    [ObservableProperty]
    private int _quantity;

    [ObservableProperty]
    private long? _unitCostAr;

    [ObservableProperty]
    private string _reason = string.Empty;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    [ObservableProperty]
    private int _pageIndex;

    [ObservableProperty]
    private int _pageCount;

    [ObservableProperty]
    private int _historyPageIndex;

    [ObservableProperty]
    private int _historyPageCount;

    [ObservableProperty]
    private long _stockValuationAr;

    [ObservableProperty]
    private long _stockValuationQuantity;

    [ObservableProperty]
    private int _uncostedVariants;

    public string PageStatus => FormatPageStatus(PageIndex, PageCount);

    public string HistoryPageStatus => FormatPageStatus(HistoryPageIndex, HistoryPageCount);

    public string StockValuationText => string.Format(
        CultureInfo.CurrentCulture,
        ValuationFormat,
        MoneyFormatter.FormatAriary(StockValuationAr),
        StockValuationQuantity,
        UncostedVariants);

    public bool CanGoToPreviousPage => PageIndex > 0 && !IsBusy;

    public bool CanGoToNextPage => PageIndex + 1 < PageCount && !IsBusy;

    public bool CanGoToPreviousHistoryPage => HistoryPageIndex > 0 && !IsBusy;

    public bool CanGoToNextHistoryPage => HistoryPageIndex + 1 < HistoryPageCount && !IsBusy;

    public async Task InitializeAsync(CancellationToken cancellationToken) =>
        await RefreshInventoryAsync(cancellationToken);

    public void Clear()
    {
        _isClearing = true;
        _historyCancellation?.Cancel();
        _historyCancellation?.Dispose();
        _historyCancellation = null;
        Variants.Clear();
        Movements.Clear();
        SelectedVariant = null;
        LowStockOnly = false;
        Quantity = 0;
        UnitCostAr = null;
        Reason = string.Empty;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        PageIndex = 0;
        PageCount = 0;
        HistoryPageIndex = 0;
        HistoryPageCount = 0;
        StockValuationAr = 0;
        StockValuationQuantity = 0;
        UncostedVariants = 0;
        OnPropertyChanged(nameof(StockValuationText));
        NotifyPageStateChanged();
        _isClearing = false;
    }

    public void Dispose()
    {
        _historyCancellation?.Cancel();
        _historyCancellation?.Dispose();
        _historyCancellation = null;
    }

    [RelayCommand]
    private async Task RefreshInventoryAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        try
        {
            await LoadInventoryAsync(cancellationToken);
        }
        finally
        {
            IsBusy = false;
            NotifyPageStateChanged();
        }
    }

    private async Task LoadInventoryAsync(CancellationToken cancellationToken)
    {
        ErrorMessage = string.Empty;
        var selectedVariantId = SelectedVariant?.VariantId;
        var result = await handler.ListAsync(
            new InventoryQuery(LowStockOnly, PageIndex, PageSize),
            cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        Variants.Clear();
        foreach (var item in result.Value.Items)
        {
            Variants.Add(item);
        }

        PageCount = result.Value.PageCount;
        SelectedVariant = Variants.FirstOrDefault(item => item.VariantId == selectedVariantId)
            ?? Variants.FirstOrDefault();
        OnPropertyChanged(nameof(PageStatus));

        var valuation = await handler.GetValuationAsync(cancellationToken);
        if (!valuation.IsSuccess)
        {
            ErrorMessage = valuation.Error.Message;
            return;
        }

        StockValuationAr = valuation.Value.TotalCostAr;
        StockValuationQuantity = valuation.Value.TotalQuantity;
        UncostedVariants = valuation.Value.UncostedVariants;
        OnPropertyChanged(nameof(StockValuationText));
    }

    [RelayCommand(CanExecute = nameof(CanReceiveStock))]
    private async Task ReceiveStockAsync()
    {
        if (IsBusy || SelectedVariant is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await handler.ReceiveAsync(
                SelectedVariant.VariantId,
                Quantity,
                UnitCostAr,
                Reason,
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = string.Format(
                CultureInfo.CurrentCulture,
                MovementSavedFormat,
                Quantity);
            await LoadInventoryAsync(CancellationToken.None);
            await LoadHistoryAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
            NotifyPageStateChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanAdjustStock))]
    private async Task AdjustStockAsync()
    {
        if (IsBusy || SelectedVariant is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await handler.AdjustAsync(
                SelectedVariant.VariantId,
                Quantity,
                Reason,
                CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = string.Format(
                CultureInfo.CurrentCulture,
                MovementSavedFormat,
                Quantity);
            await LoadInventoryAsync(CancellationToken.None);
            await LoadHistoryAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
            NotifyPageStateChanged();
        }
    }

    [RelayCommand]
    private async Task PreviousPageAsync()
    {
        if (CanGoToPreviousPage)
        {
            PageIndex--;
            await RefreshInventoryAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private async Task NextPageAsync()
    {
        if (CanGoToNextPage)
        {
            PageIndex++;
            await RefreshInventoryAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private async Task PreviousHistoryPageAsync()
    {
        if (CanGoToPreviousHistoryPage)
        {
            HistoryPageIndex--;
            await LoadHistoryAsync(CancellationToken.None);
        }
    }

    [RelayCommand]
    private async Task NextHistoryPageAsync()
    {
        if (CanGoToNextHistoryPage)
        {
            HistoryPageIndex++;
            await LoadHistoryAsync(CancellationToken.None);
        }
    }

    private bool CanReceiveStock() => !IsBusy && SelectedVariant is not null && Quantity > 0;

    private bool CanAdjustStock() =>
        !IsBusy && SelectedVariant is not null && Quantity != 0 && Reason.Trim().Length >= 5;

    private async Task LoadHistoryAsync(CancellationToken cancellationToken)
    {
        _historyCancellation?.Cancel();
        _historyCancellation?.Dispose();
        _historyCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _historyCancellation.Token;
        var variantId = SelectedVariant?.VariantId;
        if (variantId is null)
        {
            Movements.Clear();
            HistoryPageIndex = 0;
            HistoryPageCount = 0;
            return;
        }

        try
        {
            var result = await handler.GetHistoryAsync(
                new StockMovementQuery(variantId.Value, HistoryPageIndex, HistoryPageSize),
                token);
            token.ThrowIfCancellationRequested();
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            Movements.Clear();
            foreach (var movement in result.Value.Items)
            {
                Movements.Add(new InventoryMovementRow(
                    movement.BusinessDate,
                    MovementTypeLabel(movement.Type),
                    movement.QuantityDelta,
                    movement.UnitCostAr,
                    movement.Reason,
                    movement.Username));
            }

            HistoryPageCount = result.Value.TotalCount == 0
                ? 0
                : (result.Value.TotalCount + HistoryPageSize - 1) / HistoryPageSize;
            OnPropertyChanged(nameof(HistoryPageStatus));
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            NotifyPageStateChanged();
        }
    }

    private static string FormatPageStatus(int pageIndex, int pageCount) =>
        string.Format(
            CultureInfo.CurrentCulture,
            PageStatusFormat,
            pageCount == 0 ? 0 : pageIndex + 1,
            pageCount);

    private static string MovementTypeLabel(StockMovementType type) => type switch
    {
        StockMovementType.Initial => Strings.InventoryTypeInitial,
        StockMovementType.Receipt => Strings.InventoryTypeReceipt,
        StockMovementType.Sale => Strings.InventoryTypeSale,
        StockMovementType.SaleCancellation => Strings.InventoryTypeSaleCancellation,
        StockMovementType.Adjustment => Strings.InventoryTypeAdjustment,
        StockMovementType.Return => Strings.InventoryTypeReturn,
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "Unknown stock movement type.")
    };

    private void NotifyPageStateChanged()
    {
        OnPropertyChanged(nameof(PageStatus));
        OnPropertyChanged(nameof(HistoryPageStatus));
        OnPropertyChanged(nameof(CanGoToPreviousPage));
        OnPropertyChanged(nameof(CanGoToNextPage));
        OnPropertyChanged(nameof(CanGoToPreviousHistoryPage));
        OnPropertyChanged(nameof(CanGoToNextHistoryPage));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        PreviousHistoryPageCommand.NotifyCanExecuteChanged();
        NextHistoryPageCommand.NotifyCanExecuteChanged();
        ReceiveStockCommand.NotifyCanExecuteChanged();
        AdjustStockCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedVariantChanged(InventoryVariantItem? value)
    {
        HistoryPageIndex = 0;
        _ = LoadHistoryAsync(CancellationToken.None);
    }

    partial void OnLowStockOnlyChanged(bool value)
    {
        if (!_isClearing)
        {
            PageIndex = 0;
            _ = RefreshInventoryAsync(CancellationToken.None);
        }
    }

    partial void OnQuantityChanged(int value) => NotifyPageStateChanged();

    partial void OnReasonChanged(string value) => NotifyPageStateChanged();

    partial void OnIsBusyChanged(bool value) => NotifyPageStateChanged();

    partial void OnPageIndexChanged(int value) => OnPropertyChanged(nameof(PageStatus));

    partial void OnHistoryPageIndexChanged(int value) =>
        OnPropertyChanged(nameof(HistoryPageStatus));

    partial void OnPageCountChanged(int value) => OnPropertyChanged(nameof(PageStatus));

    partial void OnHistoryPageCountChanged(int value) =>
        OnPropertyChanged(nameof(HistoryPageStatus));
}
