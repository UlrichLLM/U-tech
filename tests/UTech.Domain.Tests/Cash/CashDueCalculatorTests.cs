using Shouldly;
using UTech.Domain.Cash;

namespace UTech.Domain.Tests.Cash;

public sealed class CashDueCalculatorTests
{
    [Fact]
    public void Calculate_BR52To56MatchesDocumentedCashDueAndRemittanceExample()
    {
        var result = CashDueCalculator.Calculate(
            20_000,
            [
                new CashDuePayment("Espèces", true, 50_000),
                new CashDuePayment("Espèces", true, 30_000),
                new CashDuePayment("MVola", false, 25_000),
                new CashDuePayment("Espèces", true, 15_000),
                new CashDuePayment("Orange Money", false, 10_000)
            ],
            [-3_000],
            111_000,
            20_000);

        result.CashSalesAr.ShouldBe(95_000);
        result.OtherPaymentsAr["MVola"].ShouldBe(25_000);
        result.OtherPaymentsAr["Orange Money"].ShouldBe(10_000);
        result.OtherPaymentsTotalAr.ShouldBe(35_000);
        result.CashMovementsAr.ShouldBe(-3_000);
        result.OpeningFloatAr.ShouldBe(20_000);
        result.ExpectedCashAr.ShouldBe(112_000);
        result.VarianceAr.ShouldBe(-1_000);
        result.RemittanceAr.ShouldBe(91_000);
    }

    [Fact]
    public void Calculate_ExcludesTenderedCashChangeByAcceptingAllocatedPaymentsOnly()
    {
        var result = CashDueCalculator.Calculate(
            0,
            [new CashDuePayment("Espèces", true, 30_000)],
            [],
            30_000,
            0);

        result.CashSalesAr.ShouldBe(30_000);
        result.ExpectedCashAr.ShouldBe(30_000);
    }

    [Theory]
    [InlineData(-1, 0, 0)]
    [InlineData(0, -1, 0)]
    [InlineData(0, 0, -1)]
    public void Calculate_NegativeFloatOrCountIsRejected(
        long openingFloatAr,
        long countedCashAr,
        long floatLeftAr)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => CashDueCalculator.Calculate(
            openingFloatAr,
            [],
            [],
            countedCashAr,
            floatLeftAr));
    }

    [Fact]
    public void Calculate_FloatLeftGreaterThanCountedCashIsRejected()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => CashDueCalculator.Calculate(
            0,
            [],
            [],
            1_000,
            2_000));
    }
}
