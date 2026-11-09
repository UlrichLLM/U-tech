using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using UTech.Application.Features.Catalog;
using UTech.Desktop.Resources;
using UTech.Domain.Catalog;

namespace UTech.Desktop.Features.Catalog;

public sealed partial class CatalogProductViewModel(CreateProductHandler handler) : ObservableObject
{
    private static readonly CompositeFormat ProductCreatedFormat =
        CompositeFormat.Parse(Strings.ProductCreated);
    private static readonly CompositeFormat ProductCreationStepStatusFormat =
        CompositeFormat.Parse(Strings.ProductCreationStepStatus);

    private IReadOnlyList<CatalogSizeOption> _allSizes = [];

    public ObservableCollection<CatalogCategoryOption> Categories { get; } = [];

    public ObservableCollection<CatalogColorChoice> Colors { get; } = [];

    public ObservableCollection<CatalogSizeChoice> Sizes { get; } = [];

    [ObservableProperty]
    private CatalogCategoryOption? _selectedCategory;

    [ObservableProperty]
    private ProductGender _selectedGender = ProductGender.Unisex;

    [ObservableProperty]
    private string _productName = string.Empty;

    [ObservableProperty]
    private string _productDescription = string.Empty;

    [ObservableProperty]
    private string? _selectedImagePath;

    [ObservableProperty]
    private ImageSource? _imagePreview;

    [ObservableProperty]
    private long _salePriceAr;

    [ObservableProperty]
    private long _wholesalePriceAr;

    [ObservableProperty]
    private long? _costPriceAr;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isCreatingProduct;

    [ObservableProperty]
    private int _currentStep;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _successMessage = string.Empty;

    [ObservableProperty]
    private CreatedProductSummary? _createdProduct;

    public bool IsProductCreated => CreatedProduct is not null;

    public bool CanGoToPreviousStep =>
        IsCreatingProduct && !IsBusy && !IsProductCreated && CurrentStep > 0;

    public bool CanGoToNextStep =>
        IsCreatingProduct && !IsBusy && !IsProductCreated && CurrentStep < 3;

    public bool CanCreateProduct =>
        IsCreatingProduct && !IsBusy && !IsProductCreated && CurrentStep == 3;

    public bool IsPriceStep => CurrentStep == 1;

    public bool IsImageStep => CurrentStep == 2;

    public bool IsVariantsStep => CurrentStep == 3;

    public bool IsCreationFinalStep =>
        IsCreatingProduct && !IsProductCreated && CurrentStep == 3;

    public bool CanReturnToProductList => IsCreatingProduct && !IsBusy;

    public string CreationStepStatus => string.Format(
        CultureInfo.CurrentCulture,
        ProductCreationStepStatusFormat,
        CurrentStep + 1,
        CurrentStep switch
        {
            0 => Strings.ProductStepIdentity,
            1 => Strings.ProductStepPrices,
            2 => Strings.ProductStepImage,
            _ => Strings.ProductStepVariants
        });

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
            Colors.Add(new CatalogColorChoice(color));
        }

        _allSizes = result.Value.Sizes;
        SelectedCategory = Categories.FirstOrDefault();
        ErrorMessage = string.Empty;
    }

    [RelayCommand]
    private void StartNewProduct()
    {
        ClearDraft();
        CurrentStep = 0;
        CreatedProduct = null;
        SuccessMessage = string.Empty;
        ErrorMessage = string.Empty;
        IsCreatingProduct = true;
        NotifyNavigationCommands();
    }

    [RelayCommand(CanExecute = nameof(CanGoToPreviousStep))]
    private void PreviousStep()
    {
        if (CanGoToPreviousStep)
        {
            CurrentStep--;
        }
    }

    [RelayCommand(CanExecute = nameof(CanGoToNextStep))]
    private void NextStep()
    {
        if (CanGoToNextStep)
        {
            CurrentStep++;
        }
    }

    [RelayCommand(CanExecute = nameof(CanReturnToProductList))]
    private void ReturnToProductList()
    {
        ClearDraft();
        CurrentStep = 0;
        CreatedProduct = null;
        SuccessMessage = string.Empty;
        ErrorMessage = string.Empty;
        IsCreatingProduct = false;
        NotifyNavigationCommands();
    }

    public void SelectImage(string imagePath)
    {
        try
        {
            var preview = new BitmapImage();
            preview.BeginInit();
            preview.CacheOption = BitmapCacheOption.OnLoad;
            preview.DecodePixelWidth = 256;
            preview.UriSource = new Uri(imagePath, UriKind.Absolute);
            preview.EndInit();
            preview.Freeze();
            SelectedImagePath = imagePath;
            ImagePreview = preview;
            ErrorMessage = string.Empty;
        }
        catch (Exception exception) when (exception is IOException
            or UnauthorizedAccessException
            or NotSupportedException
            or ArgumentException
            or FileFormatException)
        {
            ClearImage();
            ErrorMessage = Strings.ProductImageInvalid;
        }
    }

    public void ClearImage()
    {
        SelectedImagePath = null;
        ImagePreview = null;
    }

    [RelayCommand(CanExecute = nameof(CanCreateProduct))]
    private async Task CreateProductAsync()
    {
        if (!CanCreateProduct)
        {
            return;
        }

        IsBusy = true;
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        CreatedProduct = null;
        try
        {
            var variants = Colors
                .Where(color => color.IsSelected)
                .SelectMany(color => Sizes
                    .Where(size => size.IsSelected)
                    .Select(size => new ProductVariantRequest(color.Id, size.Id, null)))
                .ToArray();
            var result = await handler.ExecuteAsync(
                new CreateProductCommand(
                    ProductName,
                    ProductDescription,
                    SelectedCategory?.Id ?? 0,
                    SelectedGender,
                    SalePriceAr,
                    CostPriceAr,
                    variants,
                    WholesalePriceAr: WholesalePriceAr),
                CancellationToken.None,
                SelectedImagePath);
            if (!result.IsSuccess)
            {
                ErrorMessage = result.Error.Code switch
                {
                    "Catalog.Product.InvalidImage" => Strings.ProductImageInvalid,
                    "Catalog.Product.ImageStorageFailed" => Strings.ProductImageStorageFailed,
                    _ => result.Error.Message
                };
                return;
            }

            CreatedProduct = result.Value;
            SuccessMessage = string.Format(
                CultureInfo.CurrentCulture,
                ProductCreatedFormat,
                result.Value.Code,
                result.Value.Variants.Count);
            ProductName = string.Empty;
            ProductDescription = string.Empty;
            SalePriceAr = 0;
            WholesalePriceAr = 0;
            CostPriceAr = null;
            ClearImage();
            ClearVariantSelections();
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void Clear()
    {
        Categories.Clear();
        Colors.Clear();
        Sizes.Clear();
        _allSizes = [];
        SelectedCategory = null;
        ClearDraft();
        ErrorMessage = string.Empty;
        SuccessMessage = string.Empty;
        CreatedProduct = null;
        IsCreatingProduct = false;
        CurrentStep = 0;
        NotifyNavigationCommands();
    }

    private void ClearDraft()
    {
        ProductName = string.Empty;
        ProductDescription = string.Empty;
        SelectedGender = ProductGender.Unisex;
        SalePriceAr = 0;
        WholesalePriceAr = 0;
        CostPriceAr = null;
        ClearImage();
        ClearVariantSelections();
    }

    private void ClearVariantSelections()
    {
        foreach (var color in Colors)
        {
            color.IsSelected = false;
        }

        foreach (var size in Sizes)
        {
            size.IsSelected = false;
        }
    }

    private void NotifyNavigationCommands()
    {
        OnPropertyChanged(nameof(IsProductCreated));
        OnPropertyChanged(nameof(CreationStepStatus));
        OnPropertyChanged(nameof(CanGoToPreviousStep));
        OnPropertyChanged(nameof(CanGoToNextStep));
        OnPropertyChanged(nameof(CanCreateProduct));
        OnPropertyChanged(nameof(IsPriceStep));
        OnPropertyChanged(nameof(IsImageStep));
        OnPropertyChanged(nameof(IsVariantsStep));
        OnPropertyChanged(nameof(IsCreationFinalStep));
        OnPropertyChanged(nameof(CanReturnToProductList));
        PreviousStepCommand.NotifyCanExecuteChanged();
        NextStepCommand.NotifyCanExecuteChanged();
        CreateProductCommand.NotifyCanExecuteChanged();
        ReturnToProductListCommand.NotifyCanExecuteChanged();
    }

    partial void OnCurrentStepChanged(int value) => NotifyNavigationCommands();

    partial void OnIsCreatingProductChanged(bool value) => NotifyNavigationCommands();

    partial void OnIsBusyChanged(bool value) => NotifyNavigationCommands();

    partial void OnCreatedProductChanged(CreatedProductSummary? value) =>
        NotifyNavigationCommands();

    partial void OnSelectedCategoryChanged(CatalogCategoryOption? value)
    {
        Sizes.Clear();
        if (value is null)
        {
            return;
        }

        foreach (var size in _allSizes
            .Where(item => item.SizeScaleId == value.SizeScaleId)
            .OrderBy(item => item.SortOrder))
        {
            Sizes.Add(new CatalogSizeChoice(size));
        }
    }

    partial void OnSalePriceArChanged(long value)
    {
        if (WholesalePriceAr == 0 && value > 0)
        {
            WholesalePriceAr = value;
        }
    }

}
