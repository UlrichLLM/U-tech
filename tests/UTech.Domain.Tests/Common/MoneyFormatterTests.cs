using Shouldly;
using UTech.Domain.Common;

namespace UTech.Domain.Tests.Common;

public sealed class MoneyFormatterTests
{
    [Theory]
    [InlineData(0, "0")]
    [InlineData(25_000, "25\u00A0000")]
    [InlineData(-5_750, "-5\u00A0750")]
    public void FormatAriaryNumber_UsesSpaceSeparatedIntegerAmounts(long amount, string expected)
    {
        MoneyFormatter.FormatAriaryNumber(amount).ShouldBe(expected);
    }

    [Theory]
    [InlineData(0, "0 Ar")]
    [InlineData(25_000, "25\u00A0000 Ar")]
    [InlineData(-5_750, "-5\u00A0750 Ar")]
    [InlineData(long.MinValue, "-9\u00A0223\u00A0372\u00A0036\u00A0854\u00A0775\u00A0808 Ar")]
    public void FormatAriary_UsesSpaceSeparatedIntegerAmounts(long amount, string expected)
    {
        MoneyFormatter.FormatAriary(amount).ShouldBe(expected);
    }

    [Fact]
    public void Format_UsesMoneyAmount()
    {
        MoneyFormatter.Format(Money.FromAriary(109_250)).ShouldBe("109\u00A0250 Ar");
    }
}
