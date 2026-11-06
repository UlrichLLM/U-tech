using Shouldly;
using UTech.Domain.Inventory;

namespace UTech.Domain.Tests.Inventory;

public sealed class StockMovementTests
{
    private static readonly DateTime AtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_Receipt_NormalizesReasonAndStoresAuditContext()
    {
        var result = StockMovement.Create(
            1,
            StockMovementType.Receipt,
            5,
            12_000,
            "  Réception fournisseur  ",
            null,
            null,
            42,
            AtUtc,
            new DateOnly(2026, 11, 3));

        result.IsSuccess.ShouldBeTrue();
        result.Value.QuantityDelta.ShouldBe(5);
        result.Value.Reason.ShouldBe("Réception fournisseur");
        result.Value.UnitCostAr.ShouldBe(12_000);
    }

    [Theory]
    [InlineData(StockMovementType.Receipt, -1, null)]
    [InlineData(StockMovementType.Adjustment, 0, "Correction")]
    [InlineData(StockMovementType.Adjustment, -1, "abc")]
    [InlineData(StockMovementType.Sale, 1, null)]
    public void Create_WhenMovementIsInvalid_ReturnsFailure(
        StockMovementType type,
        int quantityDelta,
        string? reason)
    {
        var result = StockMovement.Create(
            1,
            type,
            quantityDelta,
            null,
            reason,
            null,
            null,
            42,
            AtUtc,
            new DateOnly(2026, 11, 3));

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Inventory.StockMovement.Invalid");
    }
}
