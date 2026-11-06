using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Abstractions;
using UTech.Application.Features.Catalog;
using UTech.Desktop.Resources;
using UTech.Domain.Catalog;

namespace UTech.Desktop.Features.Catalog;

public sealed partial class ProductListViewModel(
    ListProductsHandler handler,
    ProductLifecycleHandler lifecycleHandler,
    IProductImageStorage imageStorage) : ObservableObject, IDisposable
{
    private static readonly TimeSpan SearchDelay = TimeSpan.FromMilliseconds(200);
    private static readonly CompositeFormat PageStatusFormat = CompositeFormat.Parse(Strings.CatalogPageStatus);
    private CancellationTokenSource? _refreshCancellation;
    private CancellationTokenSource? _variantLoadCancellation;
    private IReadOnlyList<CatalogSizeOption> _allSizes = [];
    private bool _isClearing;
    private bool _isChangingPage;

    public ObservableCollection<CatalogCategoryOption> Categories { get; } = [];

    public ObservableCollection<CatalogColorOption> Colors { get; } = [];

    public ObservableCollection<CatalogSizeOption> Sizes { get; } = [];

    public ObservableCollection<CatalogProductListItem> Products { get; } = [];

    public ObservableCollection<CatalogVariantItem> Variants { get; } = [];

    [ObservableProperty]
    private string _searchText = string.Empty;

    [ObservableProperty]
    private CatalogCategoryOption? _selectedCategory;

    [ObservableProperty]
    private ProductGender? _selectedGender;

    [ObservableProperty]
    private CatalogColorOption? _selectedColor;

    [ObservableProperty]
    private CatalogSizeOption? _selectedSize;

    [ObservableProperty]
    private bool _lowStockOnly;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private int _pageIndex;

    [ObservableProperty]
    private int _totalCount;

    [ObservableProperty]
    private int _pageCount;

    [ObservableProperty]
    private CatalogProductListItem? _selectedProduct;

    [ObservableProperty]
    private CatalogVariantItem? _selectedVariant;

    [ObservableProperty]
    private bool _confirmDeactivation;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    public string PageStatus => string.Format(
        CultureInfo.CurrentCulture,
        PageStatusFormat,
        PageCount == 0 ? 0 : PageIndex + 1,
        PageCount,
        TotalCount);

    public bool CanGoToPreviousPage => PageIndex > 0 && !IsBusy;

    public bool CanGoToNextPage => PageIndex + 1 < PageCount && !IsBusy;

    public bool IsEmpty => !IsBusy && Products.Count == 0 && string.IsNullOrEmpty(ErrorMessage);

    public bool CanDeactivateProduct =>
        !IsBusy && SelectedProduct is not null && ConfirmDeactivation;

    public bool CanDeactivateVariant =>
        !IsBusy && SelectedVariant is { IsActive: true } && ConfirmDeactivation;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        var result = await handler.GetOptionsAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        Categories.Clear();
        foreach (var category in result.Value.Categories)
        {
            Categories.Add(category);
        }

        Colors.Clear();
        foreach (var color in result.Value.Colors)
        {
            Colors.Add(color);
        }

        _allSizes = result.Value.Sizes;
        UpdateSizes();
        ErrorMessage = string.Empty;
        await RefreshAsync(cancellationToken);
    }

    public void Clear()
    {
        _isClearing = true;
        _refreshCancellation?.Cancel();
        _refreshCancellation?.Dispose();
        _refreshCancellation = null;
        _variantLoadCancellation?.Cancel();
        _variantLoadCancellation?.Dispose();
        _variantLoadCancellation = null;
        Categories.Clear();
        Colors.Clear();
        Sizes.Clear();
        Products.Clear();
        Variants.Clear();
        _allSizes = [];
        SearchText = string.Empty;
        SelectedCategory = null;
        SelectedGender = null;
        SelectedColor = null;
        SelectedSize = null;
        LowStockOnly = false;
        PageIndex = 0;
        TotalCount = 0;
        PageCount = 0;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        SelectedProduct = null;
        SelectedVariant = null;
        ConfirmDeactivation = false;
        IsBusy = false;
        OnPropertyChanged(nameof(PageStatus));
        OnPropertyChanged(nameof(IsEmpty));
        NotifyNavigationChanged();
        _isClearing = false;
    }

    public void Dispose()
    {
        _refreshCancellation?.Cancel();
        _refreshCancellation?.Dispose();
        _refreshCancellation = null;
        _variantLoadCancellation?.Cancel();
        _variantLoadCancellation?.Dispose();
        _variantLoadCancellation = null;
    }

    [RelayCommand]
    private async Task RefreshAsync(CancellationToken cancellationToken)
    {
        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var selectedProductId = SelectedProduct?.Id;
            var result = await handler.ExecuteAsync(
                new ProductListQuery(
                    SearchText,
                    SelectedCategory?.Id,
                    SelectedGender,
                    SelectedColor?.Id,
                    SelectedSize?.Id,
                    LowStockOnly,
                    PageIndex),
                cancellationToken);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            cancellationToken.ThrowIfCancellationRequested();
            Products.Clear();
            foreach (var product in result.Value.Items)
            {
                Products.Add(product with
                {
                    ThumbnailPath = product.ThumbnailPath is null
                        ? null
                        : imageStorage.GetAbsolutePath(product.ThumbnailPath)
                });
            }

            SelectedProduct = Products.FirstOrDefault(product => product.Id == selectedProductId)
                ?? Products.FirstOrDefault();
            TotalCount = result.Value.TotalCount;
            PageCount = result.Value.PageCount;
            OnPropertyChanged(nameof(PageStatus));
            OnPropertyChanged(nameof(IsEmpty));
        }
        finally
        {
            IsBusy = false;
            NotifyNavigationChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeactivateProduct))]
    private async Task DeactivateSelectedProductAsync(CancellationToken cancellationToken)
    {
        if (!CanDeactivateProduct || SelectedProduct is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await lifecycleHandler.DeactivateProductAsync(
                SelectedProduct.Id,
                cancellationToken);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = Strings.CatalogProductDeactivated;
            ConfirmDeactivation = false;
            SelectedProduct = null;
            await RefreshAsync(cancellationToken);
        }
        finally
        {
            IsBusy = false;
            NotifyNavigationChanged();
        }
    }

    [RelayCommand(CanExecute = nameof(CanDeactivateVariant))]
    private async Task DeactivateSelectedVariantAsync(CancellationToken cancellationToken)
    {
        if (!CanDeactivateVariant || SelectedVariant is null)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        try
        {
            var result = await lifecycleHandler.DeactivateVariantAsync(
                SelectedVariant.Id,
                cancellationToken);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            SuccessMessage = Strings.CatalogVariantDeactivated;
            ConfirmDeactivation = false;
            if (SelectedProduct is { } product)
            {
                await LoadVariantsAsync(product.Id, cancellationToken);
            }

            await RefreshAsync(cancellationToken);
        }
        finally
        {
            IsBusy = false;
            NotifyNavigationChanged();
        }
    }

    private async Task LoadVariantsAsync(long productId, CancellationToken cancellationToken)
    {
        _variantLoadCancellation?.Cancel();
        _variantLoadCancellation?.Dispose();
        _variantLoadCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _variantLoadCancellation.Token;
        try
        {
            var result = await lifecycleHandler.GetVariantsAsync(productId, token);
            token.ThrowIfCancellationRequested();
            if (SelectedProduct?.Id != productId)
            {
                return;
            }

            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            Variants.Clear();
            foreach (var variant in result.Value)
            {
                Variants.Add(variant);
            }

            SelectedVariant = Variants.FirstOrDefault();
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
        finally
        {
            NotifyLifecycleCommands();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousPage))]
    private async Task PreviousPageAsync()
    {
        if (CanGoToPreviousPage)
        {
            await RefreshPageAsync(PageIndex - 1);
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextPage))]
    private async Task NextPageAsync()
    {
        if (CanGoToNextPage)
        {
            await RefreshPageAsync(PageIndex + 1);
        }
    }

    [RelayCommand]
    private void ClearFilters()
    {
        _isClearing = true;
        SearchText = string.Empty;
        SelectedCategory = null;
        SelectedGender = null;
        SelectedColor = null;
        SelectedSize = null;
        LowStockOnly = false;
        PageIndex = 0;
        _isClearing = false;
        _ = RefreshDebouncedAsync();
    }

    private async Task RefreshDebouncedAsync()
    {
        _refreshCancellation?.Cancel();
        _refreshCancellation?.Dispose();
        _refreshCancellation = new CancellationTokenSource();
        var token = _refreshCancellation.Token;
        try
        {
            await Task.Delay(SearchDelay, token);
            if (token.IsCancellationRequested)
            {
                return;
            }

            PageIndex = 0;
            await RefreshAsync(token);
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested)
        {
        }
    }

    private async Task RefreshPageAsync(int pageIndex)
    {
        _refreshCancellation?.Cancel();
        _refreshCancellation?.Dispose();
        _refreshCancellation = new CancellationTokenSource();
        _isChangingPage = true;
        PageIndex = pageIndex;
        _isChangingPage = false;
        await RefreshAsync(_refreshCancellation.Token);
    }

    private void UpdateSizes()
    {
        Sizes.Clear();
        foreach (var size in _allSizes.Where(item =>
            SelectedCategory is null || item.SizeScaleId == SelectedCategory.SizeScaleId))
        {
            Sizes.Add(size);
        }

        if (SelectedSize is not null && !Sizes.Contains(SelectedSize))
        {
            SelectedSize = null;
        }
    }

    private void NotifyNavigationChanged()
    {
        OnPropertyChanged(nameof(CanGoToPreviousPage));
        OnPropertyChanged(nameof(CanGoToNextPage));
        PreviousPageCommand.NotifyCanExecuteChanged();
        NextPageCommand.NotifyCanExecuteChanged();
        NotifyLifecycleCommands();
    }

    private void NotifyLifecycleCommands()
    {
        OnPropertyChanged(nameof(CanDeactivateProduct));
        OnPropertyChanged(nameof(CanDeactivateVariant));
        DeactivateSelectedProductCommand.NotifyCanExecuteChanged();
        DeactivateSelectedVariantCommand.NotifyCanExecuteChanged();
    }

    partial void OnSearchTextChanged(string value)
    {
        if (!_isClearing && !_isChangingPage)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnSelectedCategoryChanged(CatalogCategoryOption? value)
    {
        UpdateSizes();
        if (!_isClearing)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnSelectedGenderChanged(ProductGender? value)
    {
        if (!_isClearing)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnSelectedColorChanged(CatalogColorOption? value)
    {
        if (!_isClearing)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnSelectedSizeChanged(CatalogSizeOption? value)
    {
        if (!_isClearing)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnLowStockOnlyChanged(bool value)
    {
        if (!_isClearing)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnPageIndexChanged(int value)
    {
        OnPropertyChanged(nameof(PageStatus));
        if (!_isClearing)
        {
            _ = RefreshDebouncedAsync();
        }
    }

    partial void OnTotalCountChanged(int value) => OnPropertyChanged(nameof(PageStatus));

    partial void OnPageCountChanged(int value) => OnPropertyChanged(nameof(PageStatus));

    partial void OnSelectedProductChanged(CatalogProductListItem? value)
    {
        Variants.Clear();
        SelectedVariant = null;
        ConfirmDeactivation = false;
        if (value is not null)
        {
            _ = LoadVariantsAsync(value.Id, CancellationToken.None);
        }

        NotifyLifecycleCommands();
    }

    partial void OnSelectedVariantChanged(CatalogVariantItem? value)
    {
        ConfirmDeactivation = false;
        NotifyLifecycleCommands();
    }

    partial void OnConfirmDeactivationChanged(bool value) => NotifyLifecycleCommands();

    partial void OnErrorMessageChanged(string value) => OnPropertyChanged(nameof(IsEmpty));

    partial void OnIsBusyChanged(bool value)
    {
        OnPropertyChanged(nameof(IsEmpty));
        NotifyNavigationChanged();
    }
}
