using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.ReferenceData;

namespace UTech.Desktop.Features.ReferenceData;

public sealed partial class ReferenceDataViewModel(ReferenceDataHandler handler) : ObservableObject
{
    public ObservableCollection<SizeScaleReference> SizeScales { get; } = [];

    public ObservableCollection<CategoryReference> Categories { get; } = [];

    public ObservableCollection<SizeReference> Sizes { get; } = [];

    public ObservableCollection<ColorReference> Colors { get; } = [];

    public ObservableCollection<PaymentMethodReference> PaymentMethods { get; } = [];

    [ObservableProperty]
    private CategoryReference? _selectedCategory;

    [ObservableProperty]
    private SizeReference? _selectedSize;

    [ObservableProperty]
    private ColorReference? _selectedColor;

    [ObservableProperty]
    private PaymentMethodReference? _selectedPaymentMethod;

    [ObservableProperty]
    private long _categorySizeScaleId = 1;

    [ObservableProperty]
    private long _sizeSizeScaleId = 1;

    [ObservableProperty]
    private string _categoryCode = string.Empty;

    [ObservableProperty]
    private string _categoryName = string.Empty;

    [ObservableProperty]
    private int _categorySortOrder;

    [ObservableProperty]
    private bool _categoryIsActive = true;

    [ObservableProperty]
    private string _sizeCode = string.Empty;

    [ObservableProperty]
    private string _sizeLabel = string.Empty;

    [ObservableProperty]
    private int _sizeSortOrder;

    [ObservableProperty]
    private bool _sizeIsActive = true;

    [ObservableProperty]
    private string _colorCode = string.Empty;

    [ObservableProperty]
    private string _colorName = string.Empty;

    [ObservableProperty]
    private string _colorHex = string.Empty;

    [ObservableProperty]
    private bool _colorIsActive = true;

    [ObservableProperty]
    private string _paymentMethodCode = string.Empty;

    [ObservableProperty]
    private string _paymentMethodName = string.Empty;

    [ObservableProperty]
    private bool _paymentMethodIsCash;

    [ObservableProperty]
    private bool _paymentMethodRequiresReference;

    [ObservableProperty]
    private bool _paymentMethodIsActive = true;

    [ObservableProperty]
    private int _paymentMethodSortOrder;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await LoadAsync(cancellationToken);
    }

    [RelayCommand]
    private void NewCategory()
    {
        SelectedCategory = null;
    }

    [RelayCommand]
    private void NewSize()
    {
        SelectedSize = null;
    }

    [RelayCommand]
    private void NewColor()
    {
        SelectedColor = null;
    }

    [RelayCommand]
    private void NewPaymentMethod()
    {
        SelectedPaymentMethod = null;
    }

    [RelayCommand]
    private async Task SaveCategoryAsync()
    {
        await SaveAsync(token => handler.SaveCategoryAsync(
            new CategoryReference(
                SelectedCategory?.Id ?? 0,
                CategoryCode,
                CategoryName,
                CategorySizeScaleId,
                CategorySortOrder,
                CategoryIsActive),
            token));
    }

    [RelayCommand]
    private async Task SaveSizeAsync()
    {
        await SaveAsync(token => handler.SaveSizeAsync(
            new SizeReference(
                SelectedSize?.Id ?? 0,
                SizeSizeScaleId,
                SizeCode,
                SizeLabel,
                SizeSortOrder,
                SizeIsActive),
            token));
    }

    [RelayCommand]
    private async Task SaveColorAsync()
    {
        await SaveAsync(token => handler.SaveColorAsync(
            new ColorReference(
                SelectedColor?.Id ?? 0,
                ColorCode,
                ColorName,
                ColorHex,
                ColorIsActive),
            token));
    }

    [RelayCommand]
    private async Task SavePaymentMethodAsync()
    {
        await SaveAsync(token => handler.SavePaymentMethodAsync(
            new PaymentMethodReference(
                SelectedPaymentMethod?.Id ?? 0,
                PaymentMethodCode,
                PaymentMethodName,
                PaymentMethodIsCash,
                PaymentMethodRequiresReference,
                PaymentMethodIsActive,
                PaymentMethodSortOrder),
            token));
    }

    public void Clear()
    {
        SizeScales.Clear();
        Categories.Clear();
        Sizes.Clear();
        Colors.Clear();
        PaymentMethods.Clear();
        SelectedCategory = null;
        SelectedSize = null;
        SelectedColor = null;
        SelectedPaymentMethod = null;
        ErrorMessage = string.Empty;
    }

    private async Task SaveAsync(Func<CancellationToken, Task<UTech.Domain.Common.Result>> save)
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        try
        {
            var result = await save(CancellationToken.None);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Message;
                return;
            }

            await LoadAsync(CancellationToken.None);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadAsync(CancellationToken cancellationToken)
    {
        var result = await handler.ListAsync(cancellationToken);
        if (!result.IsSuccess)
        {
            ErrorMessage = result.Error.Message;
            return;
        }

        var snapshot = result.Value;
        Replace(SizeScales, snapshot.SizeScales);
        Replace(Categories, snapshot.Categories);
        Replace(Sizes, snapshot.Sizes);
        Replace(Colors, snapshot.Colors);
        Replace(PaymentMethods, snapshot.PaymentMethods);
        SelectedCategory = null;
        SelectedSize = null;
        SelectedColor = null;
        SelectedPaymentMethod = null;
        ErrorMessage = string.Empty;
    }

    private static void Replace<T>(ObservableCollection<T> target, IReadOnlyList<T> items)
    {
        target.Clear();
        foreach (var item in items)
        {
            target.Add(item);
        }
    }

    partial void OnSelectedCategoryChanged(CategoryReference? value)
    {
        CategoryCode = value?.Code ?? string.Empty;
        CategoryName = value?.Name ?? string.Empty;
        CategorySizeScaleId = value?.SizeScaleId ?? SizeScales.FirstOrDefault()?.Id ?? 0;
        CategorySortOrder = value?.SortOrder ?? (Categories.Count == 0 ? 0 : Categories.Max(item => item.SortOrder) + 1);
        CategoryIsActive = value?.IsActive ?? true;
    }

    partial void OnSelectedSizeChanged(SizeReference? value)
    {
        SizeCode = value?.Code ?? string.Empty;
        SizeLabel = value?.Label ?? string.Empty;
        SizeSizeScaleId = value?.SizeScaleId ?? SizeScales.FirstOrDefault()?.Id ?? 0;
        SizeSortOrder = value?.SortOrder ?? (Sizes.Count == 0 ? 0 : Sizes.Max(item => item.SortOrder) + 1);
        SizeIsActive = value?.IsActive ?? true;
    }

    partial void OnSelectedColorChanged(ColorReference? value)
    {
        ColorCode = value?.Code ?? string.Empty;
        ColorName = value?.Name ?? string.Empty;
        ColorHex = value?.Hex ?? string.Empty;
        ColorIsActive = value?.IsActive ?? true;
    }

    partial void OnSelectedPaymentMethodChanged(PaymentMethodReference? value)
    {
        PaymentMethodCode = value?.Code ?? string.Empty;
        PaymentMethodName = value?.Name ?? string.Empty;
        PaymentMethodIsCash = value?.IsCash ?? false;
        PaymentMethodRequiresReference = value?.RequiresReference ?? false;
        PaymentMethodIsActive = value?.IsActive ?? true;
        PaymentMethodSortOrder = value?.SortOrder
            ?? (PaymentMethods.Count == 0 ? 0 : PaymentMethods.Max(item => item.SortOrder) + 1);
    }
}
