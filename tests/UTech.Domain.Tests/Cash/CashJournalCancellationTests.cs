using Shouldly;
using UTech.Domain.Cash;

namespace UTech.Domain.Tests.Cash;

public sealed class CashJournalCancellationTests
{
    [Fact]
    public void CalculateJournal_CancelledCashSaleAndRefund_KeepsExpectedCashAtZero()
    {
        var summary = CashDueCalculator.CalculateJournal(
            0,
            [
                new CashJournalSaleInput(
                    "T-2026-000001",
                    new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc),
                    15_000,
                    IsCancelled: true,
                    [new CashDuePayment("Espèces", true, 15_000)])
            ],
            [-15_000]);

        summary.CashSalesAr.ShouldBe(0);
        summary.CancelledCashSalesAr.ShouldBe(15_000);
        summary.CashMovementsAr.ShouldBe(-15_000);
        summary.ExpectedCashAr.ShouldBe(0);
    }
}
