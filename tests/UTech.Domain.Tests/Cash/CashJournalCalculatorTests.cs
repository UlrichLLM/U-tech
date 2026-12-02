using Shouldly;
using UTech.Domain.Cash;

namespace UTech.Domain.Tests.Cash;

public sealed class CashJournalCalculatorTests
{
    [Fact]
    public void CalculateJournal_GroupsCashAndOtherPaymentsAndTracksRunningCash()
    {
        var date = new DateTime(2026, 11, 5, 8, 15, 0, DateTimeKind.Utc);
        var sales = new[]
        {
            new CashJournalSaleInput(
                "T-1",
                date,
                50_000,
                false,
                [new CashDuePayment("Espèces", true, 50_000)]),
            new CashJournalSaleInput(
                "T-2",
                date.AddHours(1),
                25_000,
                false,
                [
                    new CashDuePayment("Espèces", true, 15_000),
                    new CashDuePayment("Orange Money", false, 10_000)
                ]),
            new CashJournalSaleInput(
                "T-3",
                date.AddHours(2),
                40_000,
                true,
                [new CashDuePayment("Espèces", true, 40_000)])
        };

        var result = CashDueCalculator.CalculateJournal(
            20_000,
            sales,
            [-43_000]);

        result.CashSalesAr.ShouldBe(65_000);
        result.OtherPaymentsTotalAr.ShouldBe(10_000);
        result.OtherPaymentsAr["Orange Money"].ShouldBe(10_000);
        result.CompletedSalesCount.ShouldBe(2);
        result.CancelledSalesCount.ShouldBe(1);
        result.CompletedSalesTotalAr.ShouldBe(75_000);
        result.CashMovementsAr.ShouldBe(-43_000);
        result.CancelledCashSalesAr.ShouldBe(40_000);
        result.ExpectedCashAr.ShouldBe(82_000);
        result.Sales[0].CumulativeCashSalesAr.ShouldBe(50_000);
        result.Sales[1].CumulativeCashSalesAr.ShouldBe(65_000);
        result.Sales[2].CashSalesAr.ShouldBe(0);
        result.Sales[2].CumulativeCashSalesAr.ShouldBe(65_000);
    }

    [Fact]
    public void CalculateJournal_OrdersRowsByCreationTime()
    {
        var later = new CashJournalSaleInput(
            "T-2",
            new DateTime(2026, 11, 5, 10, 0, 0, DateTimeKind.Utc),
            2_000,
            false,
            [new CashDuePayment("Espèces", true, 2_000)]);
        var earlier = later with
        {
            TicketNumber = "T-1",
            CreatedAtUtc = later.CreatedAtUtc.AddHours(-1)
        };

        var result = CashDueCalculator.CalculateJournal(0, [later, earlier], []);

        result.Sales.Select(sale => sale.TicketNumber).ShouldBe(["T-1", "T-2"]);
        result.Sales[1].CumulativeCashSalesAr.ShouldBe(4_000);
    }
}
