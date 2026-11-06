using Shouldly;
using UTech.Domain.Reporting;

namespace UTech.Domain.Tests.Reporting;

public sealed class SalesPerformanceCalculatorTests
{
    [Fact]
    public void Calculate_UsesCompletedSalesForRevenueComparisonAndRoundedAverageBasket()
    {
        var result = SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(110_000, 3),
            new SalesPeriodTotals(100_000, 2));

        result.RevenueAr.ShouldBe(110_000);
        result.SaleCount.ShouldBe(3);
        result.AverageBasketAr.ShouldBe(36_667);
        result.PreviousRevenueAr.ShouldBe(100_000);
        result.RevenueChangeAr.ShouldBe(10_000);
        result.RevenueChangePercent.ShouldBe(10m);
    }

    [Fact]
    public void Calculate_RoundsAverageBasketHalfUpToWholeAriary()
    {
        var result = SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(5, 2),
            new SalesPeriodTotals(0, 0));

        result.AverageBasketAr.ShouldBe(3);
        result.RevenueChangePercent.ShouldBeNull();
    }

    [Fact]
    public void Calculate_WhenRevenueFalls_ReturnsNegativeAmountAndPercent()
    {
        var result = SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(75, 1),
            new SalesPeriodTotals(100, 1));

        result.RevenueChangeAr.ShouldBe(-25);
        result.RevenueChangePercent.ShouldBe(-25m);
    }

    [Fact]
    public void Calculate_WhenNoCompletedSales_ReturnsZeroAverage()
    {
        var result = SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(0, 0),
            new SalesPeriodTotals(0, 0));

        result.AverageBasketAr.ShouldBe(0);
        result.RevenueChangeAr.ShouldBe(0);
        result.RevenueChangePercent.ShouldBeNull();
    }

    [Fact]
    public void Calculate_WhenCurrentRevenueIsZeroAndPreviousIsNot_ReturnsMinusOneHundredPercent()
    {
        var result = SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(0, 0),
            new SalesPeriodTotals(100, 2));

        result.RevenueChangePercent.ShouldBe(-100m);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -1)]
    public void Calculate_InvalidCurrentTotals_Throws(long revenueAr, long saleCount)
    {
        Should.Throw<ArgumentOutOfRangeException>(() => SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(revenueAr, saleCount),
            new SalesPeriodTotals(0, 0)));
    }

    [Fact]
    public void Calculate_InconsistentEmptyPeriodTotals_Throws()
    {
        Should.Throw<ArgumentException>(() => SalesPerformanceCalculator.Calculate(
            new SalesPeriodTotals(1, 0),
            new SalesPeriodTotals(0, 0)));
    }
}
