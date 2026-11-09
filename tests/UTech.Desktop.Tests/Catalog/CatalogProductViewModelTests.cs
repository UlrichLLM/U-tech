using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Desktop.Features.Catalog;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Catalog;

public sealed class CatalogProductViewModelTests
{
    [Fact]
    public async Task Initialize_WhenCategoryChanges_FiltersSizesToItsScale()
    {
        var viewModel = CreateViewModel(new MemoryCatalogStore(), Role.Owner);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, viewModel.Sizes.Count);
        viewModel.SelectedCategory = viewModel.Categories[1];
        Assert.Single(viewModel.Sizes);
        Assert.Equal("35", viewModel.Sizes[0].Code);
    }

    [Fact]
    public async Task ProductCreationNavigation_StartsAndMovesBetweenSteps()
    {
        var viewModel = CreateViewModel(new MemoryCatalogStore(), Role.Owner);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        viewModel.StartNewProductCommand.Execute(null);

        Assert.True(viewModel.IsCreatingProduct);
        Assert.Equal(0, viewModel.CurrentStep);
        Assert.True(viewModel.NextStepCommand.CanExecute(null));
        for (var step = 0; step < 3; step++)
        {
            viewModel.NextStepCommand.Execute(null);
            if (step == 0)
            {
                Assert.True(viewModel.IsPriceStep);
            }
        }

        Assert.Equal(3, viewModel.CurrentStep);
        Assert.True(viewModel.IsVariantsStep);
        Assert.True(viewModel.IsCreationFinalStep);
        Assert.True(viewModel.CanCreateProduct);
        viewModel.PreviousStepCommand.Execute(null);
        Assert.Equal(2, viewModel.CurrentStep);
        Assert.True(viewModel.IsImageStep);
        viewModel.ReturnToProductListCommand.Execute(null);
        Assert.False(viewModel.IsCreatingProduct);
    }

    [Fact]
    public async Task SelectImage_WhenPngIsValid_ShowsPreviewAndCanClearSelection()
    {
        var viewModel = CreateViewModel(new MemoryCatalogStore(), Role.Owner);
        var imagePath = Path.Combine(Path.GetTempPath(), $"utech-preview-{Guid.NewGuid():N}.png");
        CreatePng(imagePath);

        try
        {
            viewModel.SelectImage(imagePath);

            Assert.Equal(imagePath, viewModel.SelectedImagePath);
            Assert.NotNull(viewModel.ImagePreview);
            viewModel.ClearImage();
            Assert.Null(viewModel.SelectedImagePath);
            Assert.Null(viewModel.ImagePreview);
        }
        finally
        {
            File.Delete(imagePath);
        }
    }

    [Fact]
    public async Task CreateProduct_WhenColorAndSizesSelected_CreatesTheirCrossProduct()
    {
        var store = new MemoryCatalogStore();
        var viewModel = CreateViewModel(store, Role.Owner);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.StartNewProductCommand.Execute(null);
        viewModel.NextStepCommand.Execute(null);
        viewModel.NextStepCommand.Execute(null);
        viewModel.NextStepCommand.Execute(null);
        viewModel.ProductName = "T-shirt coton";
        viewModel.SalePriceAr = 25_000;
        Assert.Equal(25_000, viewModel.WholesalePriceAr);
        viewModel.WholesalePriceAr = 20_000;
        viewModel.SelectedImagePath = "source.jpg";
        viewModel.Colors[0].IsSelected = true;
        viewModel.Colors[1].IsSelected = true;
        viewModel.Sizes[0].IsSelected = true;
        viewModel.Sizes[1].IsSelected = true;

        await viewModel.CreateProductCommand.ExecuteAsync(null);

        Assert.True(viewModel.IsProductCreated);
        Assert.False(viewModel.CanCreateProduct);
        Assert.Equal(4, store.SavedCommand!.Variants.Count);
        Assert.Equal(20_000, store.SavedCommand.WholesalePriceAr);
        Assert.Equal(
            4,
            store.SavedCommand.Variants
                .Select(variant => (variant.ColorId, variant.SizeId))
                .Distinct()
                .Count());
        Assert.Equal("TSH-0001", viewModel.CreatedProduct!.Code);
        Assert.Equal("source.jpg", store.ImageStorage.StoredSourcePath);
        Assert.Equal("images/products/product.jpg", store.SavedCommand.Images!.ImagePath);
        Assert.Null(viewModel.SelectedImagePath);
        Assert.Contains("TSH-0001", viewModel.SuccessMessage, StringComparison.Ordinal);
        Assert.Empty(viewModel.ErrorMessage);
        Assert.All(viewModel.Colors, color => Assert.False(color.IsSelected));
        Assert.All(viewModel.Sizes, size => Assert.False(size.IsSelected));
    }

    [Fact]
    public async Task Initialize_WhenSellerIsUnauthorized_ShowsErrorAndNoOptions()
    {
        var viewModel = CreateViewModel(new MemoryCatalogStore(), Role.Seller);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Vous n'êtes pas autorisé à effectuer cette action.", viewModel.ErrorMessage);
        Assert.Empty(viewModel.Categories);
        Assert.Empty(viewModel.Colors);
        Assert.Empty(viewModel.Sizes);
    }

    private static CatalogProductViewModel CreateViewModel(MemoryCatalogStore store, Role role)
    {
        var currentUser = new TestCurrentUser(role);
        var handler = new CreateProductHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            store.ImageStorage,
            new TestClock());
        return new CatalogProductViewModel(handler);
    }

    private static void CreatePng(string path)
    {
        var pixels = new byte[4];
        pixels[3] = byte.MaxValue;
        var source = BitmapSource.Create(1, 1, 96, 96, PixelFormats.Bgra32, null, pixels, 4);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(source));
        using var output = File.Create(path);
        encoder.Save(output);
    }

    private sealed class MemoryCatalogStore : ICatalogStore
    {
        public CreateProductCommand? SavedCommand { get; private set; }

        public MemoryProductImageStorage ImageStorage { get; } = new();

        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogOptions(
                [
                    new CatalogCategoryOption(1, "TSH", "T-shirts", 1),
                    new CatalogCategoryOption(11, "CHS", "Chaussures", 5)
                ],
                [
                    new CatalogColorOption(1, "NOI", "Noir"),
                    new CatalogColorOption(2, "BLA", "Blanc")
                ],
                [
                    new CatalogSizeOption(1, 1, "S", "S", 0),
                    new CatalogSizeOption(2, 1, "M", "M", 1),
                    new CatalogSizeOption(34, 5, "35", "35", 0)
                ]));

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken)
        {
            SavedCommand = command;
            return Task.FromResult(new CatalogCreationResult(
                CatalogSaveOutcome.Succeeded,
                new CreatedProductSummary(1, "TSH-0001", command.Name, [])));
        }

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedCatalogProducts([], 0, query.PageIndex, query.PageSize));
    }

    private sealed class MemoryProductImageStorage : IProductImageStorage
    {
        public string? StoredSourcePath { get; private set; }

        public Result<ProductImageFiles> Store(string sourcePath)
        {
            StoredSourcePath = sourcePath;
            return Result<ProductImageFiles>.Success(new ProductImageFiles(
                "images/products/product.jpg",
                "images/products/product-thumb.jpg"));
        }

        public void Delete(ProductImageFiles image)
        {
        }

        public string GetAbsolutePath(string relativePath) => relativePath;
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow => new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => DateOnly.FromDateTime(UtcNow);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
