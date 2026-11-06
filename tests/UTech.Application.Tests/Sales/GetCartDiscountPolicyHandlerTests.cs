using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Sales;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Sales;

public sealed class GetCartDiscountPolicyHandlerTests
{
    [Theory]
    [InlineData(Role.Owner, 10_000, 0)]
    [InlineData(Role.Seller, 500, 1)]
    public async Task Execute_WhenAuthorized_ReturnsRoleDiscountLimit(
        Role role,
        int configuredLimit,
        int expectedStoreReads)
    {
        var store = new MemoryCartDiscountPolicyStore(configuredLimit);
        var handler = CreateHandler(role, store);

        var result = await handler.ExecuteAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(role == Role.Owner ? 10_000 : configuredLimit);
        store.ReadCount.ShouldBe(expectedStoreReads);
    }

    [Fact]
    public async Task Execute_WhenSellerIsNotAuthenticated_IsForbiddenWithoutReadingPolicy()
    {
        var store = new MemoryCartDiscountPolicyStore(500);
        var handler = CreateHandler(Role.Seller, store, userId: 0);

        var result = await handler.ExecuteAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        store.ReadCount.ShouldBe(0);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10_001)]
    public async Task Execute_WhenConfiguredLimitIsInvalid_ReturnsFailure(int configuredLimit)
    {
        var handler = CreateHandler(Role.Seller, new MemoryCartDiscountPolicyStore(configuredLimit));

        var result = await handler.ExecuteAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Discount.InvalidLimit");
    }

    private static GetCartDiscountPolicyHandler CreateHandler(
        Role role,
        MemoryCartDiscountPolicyStore store,
        long userId = 42)
    {
        var user = new TestCurrentUser(role, userId);
        return new GetCartDiscountPolicyHandler(store, new AuthorizationService(user), user);
    }

    private sealed class MemoryCartDiscountPolicyStore(int maximumDiscount)
        : ICartDiscountPolicyStore
    {
        public int ReadCount { get; private set; }

        public Task<int> GetMaximumSellerDiscountBasisPointsAsync(CancellationToken cancellationToken)
        {
            ReadCount++;
            return Task.FromResult(maximumDiscount);
        }
    }

    private sealed class TestCurrentUser(Role role, long id) : ICurrentUser
    {
        public long Id { get; } = id;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }
}
