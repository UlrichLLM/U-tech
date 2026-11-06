using Shouldly;
using UTech.Domain.Catalog;

namespace UTech.Domain.Tests.Catalog;

public sealed class InternalBarcodeTests
{
    [Theory]
    [InlineData("200000000012", "2000000000121")]
    [InlineData("400638133393", "4006381333931")]
    public void FromPayload_WhenGivenTwelveDigits_AppendsEan13CheckDigit(string payload, string expected)
    {
        var result = InternalBarcode.FromPayload(payload);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe(expected);
    }

    [Fact]
    public void FromPayload_WhenCheckDigitIsZero_ReturnsZeroAsFinalDigit()
    {
        InternalBarcode.FromPayload("200000000006").Value.Value.ShouldBe("2000000000060");
    }

    [Theory]
    [InlineData("20000000001")]
    [InlineData("2000000000123")]
    [InlineData("2000000000a2")]
    public void FromPayload_WhenPayloadIsNotTwelveDigits_ReturnsFailure(string payload)
    {
        InternalBarcode.FromPayload(payload).IsSuccess.ShouldBeFalse();
    }

    [Theory]
    [InlineData("2000000000121", true)]
    [InlineData("2000000000122", false)]
    [InlineData("20000000001a1", false)]
    public void Parse_WhenGivenEan13_ReturnsWhetherCheckDigitIsValid(string value, bool expected)
    {
        InternalBarcode.Parse(value).IsSuccess.ShouldBe(expected);
    }
}
