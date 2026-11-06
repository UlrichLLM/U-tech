using Shouldly;
using UTech.Application.Features.Invoices;

namespace UTech.Application.Tests.Invoices;

public sealed class AmountToWordsFrTests
{
    [Theory]
    [InlineData(0, "zéro Ariary")]
    [InlineData(1, "un Ariary")]
    [InlineData(21, "vingt et un Ariary")]
    [InlineData(71, "soixante et onze Ariary")]
    [InlineData(80, "quatre-vingts Ariary")]
    [InlineData(91, "quatre-vingt-onze Ariary")]
    [InlineData(100, "cent Ariary")]
    [InlineData(1_000, "mille Ariary")]
    [InlineData(109_250, "cent neuf mille deux cent cinquante Ariary")]
    [InlineData(2_000_000, "deux millions Ariary")]
    public void ToWords_ReturnsFrenchAriaryText(long amountAr, string expected)
    {
        AmountToWordsFr.ToWords(amountAr).ShouldBe(expected);
    }

    [Fact]
    public void ToWords_RejectsNegativeAmounts()
    {
        Should.Throw<ArgumentOutOfRangeException>(() => AmountToWordsFr.ToWords(-1));
    }
}
