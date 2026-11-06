using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.ReferenceData;
using UTech.Desktop.Features.ReferenceData;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.ReferenceData;

public sealed class ReferenceDataViewModelTests
{
    private static readonly DateTime NowUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public async Task InitializeAndSaveCommands_LoadListsAndSaveAllReferenceTypes()
    {
        var store = new MemoryReferenceDataStore();
        var viewModel = CreateViewModel(store, Role.Owner);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Single(viewModel.SizeScales);
        Assert.Single(viewModel.Categories);
        Assert.Single(viewModel.Sizes);
        Assert.Single(viewModel.Colors);
        Assert.Single(viewModel.PaymentMethods);

        viewModel.SelectedCategory = viewModel.Categories[0];
        Assert.Equal("TSH", viewModel.CategoryCode);
        viewModel.CategoryCode = "HAT";
        viewModel.CategoryName = "Chapeaux";
        await viewModel.SaveCategoryCommand.ExecuteAsync(null);

        viewModel.SelectedSize = viewModel.Sizes[0];
        Assert.Equal("S", viewModel.SizeCode);
        viewModel.SizeCode = "4XL";
        viewModel.SizeLabel = "4XL";
        await viewModel.SaveSizeCommand.ExecuteAsync(null);

        viewModel.SelectedColor = viewModel.Colors[0];
        Assert.Equal("NOI", viewModel.ColorCode);
        viewModel.ColorCode = "PUR";
        viewModel.ColorName = "Pourpre";
        viewModel.ColorHex = "#800080";
        await viewModel.SaveColorCommand.ExecuteAsync(null);

        viewModel.SelectedPaymentMethod = viewModel.PaymentMethods[0];
        Assert.Equal("CASH", viewModel.PaymentMethodCode);
        viewModel.PaymentMethodCode = "BANK";
        viewModel.PaymentMethodName = "Virement";
        await viewModel.SavePaymentMethodCommand.ExecuteAsync(null);

        Assert.Equal(1, store.CategorySaves);
        Assert.Equal(1, store.SizeSaves);
        Assert.Equal(1, store.ColorSaves);
        Assert.Equal(1, store.PaymentMethodSaves);
        Assert.Empty(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task NewCommands_ClearSelectionsAndClearRemovesLoadedData()
    {
        var viewModel = CreateViewModel(new MemoryReferenceDataStore(), Role.Owner);
        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);
        viewModel.SelectedCategory = viewModel.Categories[0];
        viewModel.SelectedSize = viewModel.Sizes[0];
        viewModel.SelectedColor = viewModel.Colors[0];
        viewModel.SelectedPaymentMethod = viewModel.PaymentMethods[0];

        viewModel.NewCategoryCommand.Execute(null);
        viewModel.NewSizeCommand.Execute(null);
        viewModel.NewColorCommand.Execute(null);
        viewModel.NewPaymentMethodCommand.Execute(null);

        Assert.Null(viewModel.SelectedCategory);
        Assert.Null(viewModel.SelectedSize);
        Assert.Null(viewModel.SelectedColor);
        Assert.Null(viewModel.SelectedPaymentMethod);

        viewModel.Clear();

        Assert.Empty(viewModel.SizeScales);
        Assert.Empty(viewModel.Categories);
        Assert.Empty(viewModel.Sizes);
        Assert.Empty(viewModel.Colors);
        Assert.Empty(viewModel.PaymentMethods);
    }

    [Fact]
    public async Task Initialize_WhenSellerIsUnauthorized_ShowsError()
    {
        var viewModel = CreateViewModel(new MemoryReferenceDataStore(), Role.Seller);

        await viewModel.InitializeAsync(TestContext.Current.CancellationToken);

        Assert.Equal("Vous n'êtes pas autorisé à effectuer cette action.", viewModel.ErrorMessage);
        Assert.Empty(viewModel.Categories);
    }

    private static ReferenceDataViewModel CreateViewModel(
        IReferenceDataStore store,
        Role role)
    {
        var currentUser = new TestCurrentUser(role);
        return new ReferenceDataViewModel(new ReferenceDataHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new TestClock()));
    }

    private sealed class MemoryReferenceDataStore : IReferenceDataStore
    {
        public int CategorySaves { get; private set; }

        public int SizeSaves { get; private set; }

        public int ColorSaves { get; private set; }

        public int PaymentMethodSaves { get; private set; }

        public Task<ReferenceDataSnapshot> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new ReferenceDataSnapshot(
                [new SizeScaleReference(1, "LETTERS", "Tailles alphabétiques")],
                [new CategoryReference(1, "TSH", "T-shirts", 1, 0, true)],
                [new SizeReference(1, 1, "S", "S", 0, true)],
                [new ColorReference(1, "NOI", "Noir", "#000000", true)],
                [new PaymentMethodReference(1, "CASH", "Espèces", true, false, true, 0)]));

        public Task<ReferenceDataSaveOutcome> SaveCategoryAsync(
            CategoryReference category,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            CategorySaves++;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }

        public Task<ReferenceDataSaveOutcome> SaveSizeAsync(
            SizeReference size,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            SizeSaves++;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }

        public Task<ReferenceDataSaveOutcome> SaveColorAsync(
            ColorReference color,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            ColorSaves++;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }

        public Task<ReferenceDataSaveOutcome> SavePaymentMethodAsync(
            PaymentMethodReference paymentMethod,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            PaymentMethodSaves++;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }
    }

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock : IBusinessClock
    {
        public DateTime UtcNow => NowUtc;

        public DateOnly Today => DateOnly.FromDateTime(NowUtc);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
