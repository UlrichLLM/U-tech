using Shouldly;
using UTech.Domain.Cash;

namespace UTech.Domain.Tests.Cash;

public sealed class CashDenominationCalculatorTests
{
    [Fact]
    public void CalculateTotal_SumsDenominationsAndCounts()
    {
        var counts = new[]
        {
            new CashDenominationCount(20_000, 3),
            new CashDenominationCount(5_000, 2),
            new CashDenominationCount(1_000, 1)
        };

        CashDenominationCalculator.CalculateTotal(counts).ShouldBe(71_000);
    }

    [Fact]
    public void CalculateTotal_RejectsNegativeCounts()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            CashDenominationCalculator.CalculateTotal([new CashDenominationCount(5_000, -1)]));
    }

    [Fact]
    public void BanknoteDenominations_UsesConfiguredAriaryNotes()
    {
        CashDenominationCalculator.BanknoteDenominationsAr.ShouldBe(
            [20_000, 10_000, 5_000, 2_000, 1_000, 500, 200, 100]);
    }

    [Fact]
    public void CalculateTotal_RejectsDuplicateDenominations()
    {
        Should.Throw<ArgumentException>(() =>
            CashDenominationCalculator.CalculateTotal([
                new CashDenominationCount(5_000, 1),
                new CashDenominationCount(5_000, 2)
            ]));
    }

    [Fact]
    public void CalculateTotal_RejectsUnsupportedDenomination()
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            CashDenominationCalculator.CalculateTotal([new CashDenominationCount(50, 1)]));
    }
}
