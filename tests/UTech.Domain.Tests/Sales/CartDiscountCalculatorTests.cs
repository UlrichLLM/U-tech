using Shouldly;
using UTech.Domain.Common;
using UTech.Domain.Sales;

namespace UTech.Domain.Tests.Sales;

public sealed class CartDiscountCalculatorTests
{
    [Fact]
    public void Calculate_BR04_AppliesLineAndGlobalDiscountsWithoutExceedingSubtotal()
    {
        var result = CartDiscountCalculator.Calculate(
            [
                new CartDiscountLine(Money.FromAriary(25_000), 2, 500, 0),
                new CartDiscountLine(Money.FromAriary(10_000), 1, 0, 1_000)
            ],
            globalDiscountBasisPoints: 1_000,
            globalDiscountAmountAriary: 0,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Subtotal.Ariary.ShouldBe(60_000);
        result.Value.LineDiscount.Ariary.ShouldBe(3_500);
        result.Value.GlobalDiscount.Ariary.ShouldBe(5_650);
        result.Value.TotalDiscount.Ariary.ShouldBe(9_150);
        result.Value.Total.Ariary.ShouldBe(50_850);
    }

    [Theory]
    [InlineData(250, 2_469, true)]
    [InlineData(260, 0, false)]
    [InlineData(0, 1_250, true)]
    public void Calculate_BR04_EnforcesSellerDiscountLimitOnCombinedDiscounts(
        int globalDiscountBasisPoints,
        long expectedTotalDiscount,
        bool expectedSuccess)
    {
        var result = CartDiscountCalculator.Calculate(
            [new CartDiscountLine(Money.FromAriary(50_000), 1, 250, 0)],
            globalDiscountBasisPoints,
            globalDiscountAmountAriary: 0,
            maximumDiscountBasisPoints: 500);

        result.IsSuccess.ShouldBe(expectedSuccess);
        if (expectedSuccess)
        {
            result.Value.TotalDiscount.Ariary.ShouldBe(expectedTotalDiscount);
        }
        else
        {
            result.Error.Code.ShouldBe("Sales.Discount.ExceedsSellerLimit");
        }
    }

    [Fact]
    public void Calculate_BR04_AllowsOwnerAmountDiscountUpToTheRemainingSubtotal()
    {
        var result = CartDiscountCalculator.Calculate(
            [new CartDiscountLine(Money.FromAriary(10_000), 1, 0, 2_000)],
            globalDiscountBasisPoints: 0,
            globalDiscountAmountAriary: 8_000,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Total.Ariary.ShouldBe(0);
    }

    [Theory]
    [InlineData(0, -1, "Sales.Discount.InvalidAmount")]
    [InlineData(10_001, 0, "Sales.Discount.InvalidPercentage")]
    [InlineData(5_000, 6_000, "Sales.Discount.ExceedsSubtotal")]
    public void Calculate_BR04_RejectsInvalidOrExcessiveDiscount(
        int globalDiscountBasisPoints,
        long globalDiscountAmountAriary,
        string expectedError)
    {
        var result = CartDiscountCalculator.Calculate(
            [new CartDiscountLine(Money.FromAriary(10_000), 1, 0, 0)],
            globalDiscountBasisPoints,
            globalDiscountAmountAriary,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe(expectedError);
    }

    [Fact]
    public void Calculate_BR05_UsesHalfUpRoundingForPercentageDiscounts()
    {
        var result = CartDiscountCalculator.Calculate(
            [new CartDiscountLine(Money.FromAriary(1), 1, 5_000, 0)],
            globalDiscountBasisPoints: 0,
            globalDiscountAmountAriary: 0,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeTrue();
        result.Value.TotalDiscount.Ariary.ShouldBe(1);
        result.Value.Total.Ariary.ShouldBe(0);
    }

    [Theory]
    [InlineData(-1, 1, 0, 0)]
    [InlineData(1, 0, 0, 0)]
    [InlineData(1, 1, -1, 0)]
    [InlineData(1, 1, 0, -1)]
    public void Calculate_BR04_RejectsInvalidCartLine(
        long unitPrice,
        int quantity,
        int discountBasisPoints,
        long discountAmount)
    {
        var result = CartDiscountCalculator.Calculate(
            [new CartDiscountLine(Money.FromAriary(unitPrice), quantity, discountBasisPoints, discountAmount)],
            globalDiscountBasisPoints: 0,
            globalDiscountAmountAriary: 0,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Cart.InvalidLine");
    }

    [Fact]
    public void Calculate_WhenLineAmountExceedsLongRange_ReturnsOverflowError()
    {
        var result = CartDiscountCalculator.Calculate(
            [new CartDiscountLine(Money.FromAriary(long.MaxValue), 2, 0, 0)],
            globalDiscountBasisPoints: 0,
            globalDiscountAmountAriary: 0,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Cart.TotalOverflow");
    }

    [Fact]
    public void Calculate_WhenSubtotalExceedsLongRange_ReturnsOverflowError()
    {
        var result = CartDiscountCalculator.Calculate(
            [
                new CartDiscountLine(Money.FromAriary(long.MaxValue), 1, 0, 0),
                new CartDiscountLine(Money.FromAriary(1), 1, 0, 0)
            ],
            globalDiscountBasisPoints: 0,
            globalDiscountAmountAriary: 0,
            maximumDiscountBasisPoints: 10_000);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Cart.TotalOverflow");
    }
}
