using Shouldly;
using UTech.Application.Features.Sales;

namespace UTech.Application.Tests.Sales;

public sealed class HeldCartStoreTests
{
    [Fact]
    public void Hold_BR13KeepsCartInMemoryAndReturnsIndependentSnapshot()
    {
        var store = new HeldCartStore();
        var held = new HeldCart(
            Guid.NewGuid(),
            [new HeldCartLine(5, 3, 0, 0)],
            0,
            0,
            new DateTime(2026, 11, 5, 8, 0, 0, DateTimeKind.Utc));

        store.Hold(held);
        var listed = store.List();
        store.Clear();

        listed.Count.ShouldBe(1);
        listed[0].Lines[0].VariantId.ShouldBe(5);
        store.List().ShouldBeEmpty();
    }
}
