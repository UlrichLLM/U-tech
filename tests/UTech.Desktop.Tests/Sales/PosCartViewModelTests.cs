using System.Windows.Input;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Application.Features.Sales;
using UTech.Desktop.Features.Catalog;
using UTech.Desktop.Features.Sales;
using UTech.Domain.Catalog;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Sales;

public sealed class PosCartViewModelTests
{
    [Theory]
    [InlineData(0, true)]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(6, false)]
    public void Cashier_HeldCartLimitIsFive(int heldCartCount, bool expected)
    {
        Assert.Equal(expected, CashierViewModel.CanHoldAnotherCart(heldCartCount));
    }

    [Theory]
    [InlineData(Role.Owner, true, false)]
    [InlineData(Role.Seller, false, true)]
    public void Cashier_DiscountActionsMatchRole(
        Role role,
        bool ownerCanEdit,
        bool sellerMustRequestAuthorization)
    {
        Assert.Equal(ownerCanEdit, CashierViewModel.CanOwnerEditDiscount(role));
        Assert.Equal(
            sellerMustRequestAuthorization,
            CashierViewModel.ShouldRequestOwnerDiscountAuthorization(role));
    }

    [Theory]
    [InlineData(Role.Owner, false, true)]
    [InlineData(Role.Owner, true, false)]
    [InlineData(Role.Seller, false, false)]
    public void Cashier_DiscountAuthorizationRequiresOwnerWithoutForcedPasswordChange(
        Role role,
        bool mustChangePassword,
        bool expected)
    {
        Assert.Equal(expected, CashierViewModel.IsValidDiscountOwner(role, mustChangePassword));
    }

    [Theory]
    [InlineData(Key.F2, ModifierKeys.None, CashierShortcut.FocusSearch)]
    [InlineData(Key.F3, ModifierKeys.None, CashierShortcut.RequestDiscount)]
    [InlineData(Key.F4, ModifierKeys.None, CashierShortcut.HoldCart)]
    [InlineData(Key.F6, ModifierKeys.None, CashierShortcut.OpenJournal)]
    [InlineData(Key.F9, ModifierKeys.None, CashierShortcut.OpenCashMovement)]
    [InlineData(Key.F12, ModifierKeys.None, CashierShortcut.Checkout)]
    [InlineData(Key.P, ModifierKeys.Control, CashierShortcut.Reprint)]
    [InlineData(Key.L, ModifierKeys.Control, CashierShortcut.Lock)]
    public void Cashier_ShortcutsResolve(
        Key key,
        ModifierKeys modifiers,
        CashierShortcut expected)
    {
        Assert.Equal(expected, CashierShortcutResolver.Resolve(key, modifiers));
    }

    [Theory]
    [InlineData(false, CashierShortcut.RequestDiscount, false)]
    [InlineData(false, CashierShortcut.Checkout, false)]
    [InlineData(false, CashierShortcut.Lock, true)]
    [InlineData(true, CashierShortcut.Checkout, true)]
    public void Cashier_ClosedSessionBlocksSalesShortcuts(
        bool hasOpenCashSession,
        CashierShortcut shortcut,
        bool expected)
    {
        Assert.Equal(expected, CashierShortcutResolver.IsAllowed(hasOpenCashSession, shortcut));
    }

    [Theory]
    [InlineData(1, 1, 2)]
    [InlineData(2, 1, 3)]
    [InlineData(3, 1, 3)]
    [InlineData(2, -1, 1)]
    [InlineData(1, -1, 1)]
    public void Cashier_CloseAssistantMovesAcrossThreeSteps(
        int currentStep,
        int direction,
        int expectedStep)
    {
        Assert.Equal(expectedStep, CashierViewModel.MoveCashCloseStep(currentStep, direction));
    }

    [Fact]
    public async Task Cart_BR04_AddsVariantUsesOverridePriceAndEnforcesSellerDiscountLimit()
    {
        var productList = CreateProductList();
        await productList.InitializeAsync(TestContext.Current.CancellationToken);
        var user = new TestCurrentUser(Role.Seller);
        var cart = new PosCartViewModel(
            productList,
            new GetCartDiscountPolicyHandler(
                new MemoryCartDiscountPolicyStore(500),
                new AuthorizationService(user),
                user));
        await cart.InitializeAsync(TestContext.Current.CancellationToken);
        cart.AddSelectedVariantCommand.Execute(null);

        Assert.False(cart.IsEmpty);
        Assert.Equal(30_000, cart.SubtotalAriary);
        Assert.Equal(30_000, cart.TotalAriary);

        var line = Assert.Single(cart.Lines);
        Assert.Equal(30_000, line.UnitPriceAriary);
        cart.IncreaseLineCommand.Execute(line);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(60_000, cart.SubtotalAriary);

        cart.GlobalDiscountBasisPoints = 500;
        Assert.Equal(3_000, cart.TotalDiscountAriary);
        Assert.Equal(57_000, cart.TotalAriary);

        line.DiscountBasisPoints = 1;
        Assert.Equal("La remise dépasse le plafond autorisé pour le Vendeur.", cart.ErrorMessage);

        cart.ClearCartCommand.Execute(null);
        Assert.True(cart.IsEmpty);
        Assert.False(cart.ClearCartCommand.CanExecute(null));
        Assert.Equal(0, cart.TotalAriary);
    }

    [Fact]
    public async Task Cart_AddingVariantCannotExceedAvailableStock()
    {
        var productList = CreateProductList();
        await productList.InitializeAsync(TestContext.Current.CancellationToken);
        var user = new TestCurrentUser(Role.Owner);
        var cart = new PosCartViewModel(
            productList,
            new GetCartDiscountPolicyHandler(
                new MemoryCartDiscountPolicyStore(0),
                new AuthorizationService(user),
                user));
        await cart.InitializeAsync(TestContext.Current.CancellationToken);

        cart.AddSelectedVariantCommand.Execute(null);
        var line = Assert.Single(cart.Lines);
        Assert.Equal(1, line.Quantity);
        cart.IncreaseLineCommand.Execute(line);
        cart.IncreaseLineCommand.Execute(line);
        Assert.Equal(3, line.Quantity);
        cart.IncreaseLineCommand.Execute(line);

        Assert.Equal(3, line.Quantity);
        Assert.Equal("La quantité demandée dépasse le stock disponible.", cart.ErrorMessage);
    }

    [Fact]
    public async Task Cart_BR03_ThreeUnitsAcrossVariantsUseWholesalePriceForEachLine()
    {
        var productList = CreateProductList();
        await productList.InitializeAsync(TestContext.Current.CancellationToken);
        var user = new TestCurrentUser(Role.Seller);
        var cart = new PosCartViewModel(
            productList,
            new GetCartDiscountPolicyHandler(
                new MemoryCartDiscountPolicyStore(0),
                new AuthorizationService(user),
                user));
        await cart.InitializeAsync(TestContext.Current.CancellationToken);
        cart.AddSelectedVariantCommand.Execute(null);

        Assert.Equal(30_000, Assert.Single(cart.Lines).UnitPriceAriary);
        productList.SelectedVariant = productList.Variants[1];
        cart.AddSelectedVariantCommand.Execute(null);
        Assert.All(cart.Lines, line => Assert.Equal(30_000, line.UnitPriceAriary));
        productList.SelectedVariant = productList.Variants[2];
        cart.AddSelectedVariantCommand.Execute(null);

        Assert.All(cart.Lines, line => Assert.Equal(20_000, line.UnitPriceAriary));
        Assert.All(cart.Lines, line => Assert.True(line.IsWholesalePriceApplied));
        Assert.All(cart.Lines, line => Assert.Equal(20_000, line.LineSubtotalAriary));
        Assert.Equal(60_000, cart.TotalAriary);
    }

    private static ProductListViewModel CreateProductList()
    {
        var user = new TestCurrentUser(Role.Seller);
        var authorization = new AuthorizationService(user);
        var store = new MemoryCatalogStore();
        return new ProductListViewModel(
            new ListProductsHandler(store, authorization),
            new ProductLifecycleHandler(store, authorization, user, new TestClock()),
            new MemoryImageStorage());
    }

    private sealed class MemoryCatalogStore : ICatalogStore, IProductLifecycleStore
    {
        public Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogOptions(
                [new CatalogCategoryOption(1, "TSH", "T-shirts", 1)],
                [new CatalogColorOption(1, "NOI", "Noir")],
                [new CatalogSizeOption(1, 1, "S", "S", 0)]));

        public Task<CatalogCreationResult> CreateProductAsync(
            CreateProductCommand command,
            long actorUserId,
            DateTime createdAtUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CatalogCreationResult(CatalogSaveOutcome.SequenceExhausted, null));

        public Task<PagedCatalogProducts> GetProductsAsync(
            ProductListQuery query,
            CancellationToken cancellationToken) =>
            Task.FromResult(new PagedCatalogProducts(
                [
                    new CatalogProductListItem(
                        1,
                        "TSH-0001",
                        "T-shirt coton",
                        "T-shirts",
                        ProductGender.Unisex,
                        25_000,
                        null,
                        null,
                        null,
                        1,
                        3,
                        false,
                        20_000)
                ],
                1,
                query.PageIndex,
                query.PageSize));

        public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
            long productId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogVariantItem>>(
            [
                new CatalogVariantItem(2, "Noir", "M", "TSH-0001-NOI-M", "2000000000000", 3, true, 30_000, 20_000),
                new CatalogVariantItem(3, "Bleu", "L", "TSH-0001-BLE-L", "2000000000001", 3, true, 30_000, 20_000),
                new CatalogVariantItem(4, "Noir", "L", "TSH-0001-NOI-L", "2000000000002", 3, true, 30_000, 20_000)
            ]);

        public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
            long productId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);

        public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
            long variantId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken) =>
            Task.FromResult(CatalogLifecycleOutcome.Succeeded);
    }

    private sealed class MemoryCartDiscountPolicyStore(int maximumDiscount)
        : ICartDiscountPolicyStore
    {
        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken) =>
            Task.FromResult(maximumDiscount);
    }

    private sealed class MemoryImageStorage : IProductImageStorage
    {
        public Result<ProductImageFiles> Store(string sourcePath) =>
            Result<ProductImageFiles>.Failure(new Error("not-used", "Not used."));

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
        public DateTime UtcNow { get; } = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 3);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
