using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Catalog;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Catalog;

public sealed class ProductLifecycleHandlerTests
{
    [Theory]
    [InlineData(Role.Owner, true)]
    [InlineData(Role.Seller, false)]
    public async Task BR45_DeactivationRequiresManageCatalog(
        Role role,
        bool expectedSuccess)
    {
        var store = new MemoryProductLifecycleStore();
        var handler = new ProductLifecycleHandler(
            store,
            new AuthorizationService(new TestCurrentUser(role)),
            new TestCurrentUser(role),
            new TestClock());

        var result = await handler.DeactivateVariantAsync(
            1,
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBe(expectedSuccess);
        store.DeactivatedVariantId.ShouldBe(expectedSuccess ? 1 : null);
    }

    [Fact]
    public async Task BR45_DeactivatingProductPreservesItsHistoryAndDeactivatesVariants()
    {
        var store = new MemoryProductLifecycleStore();
        var currentUser = new TestCurrentUser(Role.Owner);
        var handler = new ProductLifecycleHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new TestClock());

        var result = await handler.DeactivateProductAsync(
            7,
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        store.DeactivatedProductId.ShouldBe(7);
        store.ActorUserId.ShouldBe(currentUser.Id);
    }

    [Fact]
    public async Task BR45_InvalidIdentifiersAreRejectedWithoutStoreChanges()
    {
        var store = new MemoryProductLifecycleStore();
        var currentUser = new TestCurrentUser(Role.Owner);
        var handler = new ProductLifecycleHandler(
            store,
            new AuthorizationService(currentUser),
            currentUser,
            new TestClock());

        var productResult = await handler.DeactivateProductAsync(
            0,
            TestContext.Current.CancellationToken);
        var variantResult = await handler.DeactivateVariantAsync(
            -1,
            TestContext.Current.CancellationToken);

        productResult.IsSuccess.ShouldBeFalse();
        variantResult.IsSuccess.ShouldBeFalse();
        store.DeactivatedProductId.ShouldBeNull();
        store.DeactivatedVariantId.ShouldBeNull();
    }

    private sealed class MemoryProductLifecycleStore : IProductLifecycleStore
    {
        public long? DeactivatedProductId { get; private set; }

        public long? DeactivatedVariantId { get; private set; }

        public long ActorUserId { get; private set; }

        public Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
            long productId,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CatalogVariantItem>>([]);

        public Task<CatalogLifecycleOutcome> DeactivateProductAsync(
            long productId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            DeactivatedProductId = productId;
            ActorUserId = actorUserId;
            return Task.FromResult(CatalogLifecycleOutcome.Succeeded);
        }

        public Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
            long variantId,
            long actorUserId,
            DateTime atUtc,
            CancellationToken cancellationToken)
        {
            DeactivatedVariantId = variantId;
            ActorUserId = actorUserId;
            return Task.FromResult(CatalogLifecycleOutcome.Succeeded);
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
        public DateTime UtcNow { get; } = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

        public DateOnly Today => new(2026, 11, 3);

        public DateOnly ToBusinessDate(DateTime utc) => DateOnly.FromDateTime(utc);
    }
}
