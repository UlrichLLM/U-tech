using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.ReferenceData;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.ReferenceData;

public sealed class ReferenceDataHandlerTests
{
    [Fact]
    public async Task List_WhenOwnerAuthorized_ReturnsReferenceData()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.ListAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.SizeScales.ShouldContain(scale => scale.Code == "LETTERS");
    }

    [Fact]
    public async Task List_WhenSellerAttemptsManagement_IsForbidden()
    {
        var handler = CreateHandler(new MemoryReferenceDataStore(), Role.Seller);

        var result = await handler.ListAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
    }

    [Fact]
    public async Task SaveCategory_WithInvalidCode_IsRejected()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveCategoryAsync(
            new CategoryReference(0, "TE1", "T-shirts", 1, 1, true),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("ReferenceData.InvalidCategory");
        store.SavedCategory.ShouldBeNull();
    }

    [Fact]
    public async Task SaveCategory_WhenSellerAttemptsManagement_IsForbidden()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Seller);

        var result = await handler.SaveCategoryAsync(
            new CategoryReference(0, "TEE", "T-shirts", 1, 1, true),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.SavedCategory.ShouldBeNull();
    }

    [Fact]
    public async Task SaveCategory_WhenValid_PersistsCategory()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveCategoryAsync(
            new CategoryReference(0, "ACC", "Accessoires", 7, 14, true),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.SavedCategory!.Code.ShouldBe("ACC");
    }

    [Fact]
    public async Task SaveSize_WithInvalidCode_IsRejected()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveSizeAsync(
            new SizeReference(0, 1, "X-L", "X-L", 7, true),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("ReferenceData.InvalidSize");
        store.SavedSize.ShouldBeNull();
    }

    [Fact]
    public async Task SaveColor_WithInvalidHex_IsRejected()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SaveColorAsync(
            new ColorReference(0, "PUR", "Pourpre", "red", true),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("ReferenceData.InvalidColor");
        store.SavedColor.ShouldBeNull();
    }

    [Fact]
    public async Task SavePaymentMethod_WithInvalidCode_IsRejected()
    {
        var store = new MemoryReferenceDataStore();
        var handler = CreateHandler(store, Role.Owner);

        var result = await handler.SavePaymentMethodAsync(
            new PaymentMethodReference(0, "MOBILE-MONEY", "Mobile money", false, true, true, 6),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("ReferenceData.InvalidPaymentMethod");
        store.SavedPaymentMethod.ShouldBeNull();
    }

    private static ReferenceDataHandler CreateHandler(MemoryReferenceDataStore store, Role role)
    {
        var currentUser = new TestCurrentUser(role == Role.Owner ? 1 : 2, role);
        return new ReferenceDataHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new TestClock(new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)));
    }

    private sealed class MemoryReferenceDataStore : IReferenceDataStore
    {
        public CategoryReference? SavedCategory { get; private set; }

        public SizeReference? SavedSize { get; private set; }

        public ColorReference? SavedColor { get; private set; }

        public PaymentMethodReference? SavedPaymentMethod { get; private set; }

        public Task<ReferenceDataSnapshot> ListAsync(CancellationToken cancellationToken) =>
            Task.FromResult(new ReferenceDataSnapshot(
                [new SizeScaleReference(1, "LETTERS", "Tailles alphabétiques")],
                [],
                [],
                [],
                []));

        public Task<ReferenceDataSaveOutcome> SaveCategoryAsync(
            CategoryReference category,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            SavedCategory = category;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }

        public Task<ReferenceDataSaveOutcome> SaveSizeAsync(
            SizeReference size,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            SavedSize = size;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }

        public Task<ReferenceDataSaveOutcome> SaveColorAsync(
            ColorReference color,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            SavedColor = color;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }

        public Task<ReferenceDataSaveOutcome> SavePaymentMethodAsync(
            PaymentMethodReference paymentMethod,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            SavedPaymentMethod = paymentMethod;
            return Task.FromResult(ReferenceDataSaveOutcome.Succeeded);
        }
    }

    private sealed class TestCurrentUser(long id, Role role) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestClock(DateTime utcNow) : IBusinessClock
    {
        public DateTime UtcNow { get; } = utcNow;

        public DateOnly Today => DateOnly.FromDateTime(UtcNow);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
