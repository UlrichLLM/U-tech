using Shouldly;
using UTech.Domain.Common;

namespace UTech.Domain.Tests.Common;

public sealed class MoneyTests
{
    [Fact]
    public void Add_WhenGivenTwoAmounts_ReturnsTheirSum()
    {
        var total = Money.FromAriary(12_000) + Money.FromAriary(3_500);

        total.Ariary.ShouldBe(15_500);
    }

    [Theory]
    [InlineData(1, 4_999, 0)]
    [InlineData(1, 5_000, 1)]
    [InlineData(3, 5_000, 2)]
    [InlineData(10_000, 500, 500)]
    public void ApplyPercent_UsesHalfUpRounding(long amount, int basisPoints, long expected)
    {
        Money.FromAriary(amount).ApplyPercent(basisPoints).Ariary.ShouldBe(expected);
    }

    [Fact]
    public void ApplyPercent_WhenBasisPointsAreNegative_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Money.FromAriary(100).ApplyPercent(-1));
    }

    [Fact]
    public void ApplyPercent_WhenBasisPointsExceedOneHundredPercent_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => Money.FromAriary(100).ApplyPercent(10_001));
    }

    [Fact]
    public void ApplyPercent_WhenAmountIsNegative_RoundsHalfUpAwayFromZero()
    {
        Money.FromAriary(-1).ApplyPercent(5_000).Ariary.ShouldBe(-1);
    }
}
