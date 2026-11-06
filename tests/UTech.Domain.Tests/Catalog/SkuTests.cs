using Shouldly;
using UTech.Domain.Catalog;

namespace UTech.Domain.Tests.Catalog;

public sealed class SkuTests
{
    [Fact]
    public void Create_WhenSkuUsesAllowedSegments_ReturnsSku()
    {
        var result = Sku.Create("TSH-0012-NOI-M");

        result.IsSuccess.ShouldBeTrue();
        result.Value.Value.ShouldBe("TSH-0012-NOI-M");
    }

    [Theory]
    [InlineData("")]
    [InlineData("TSH 0012 NOI M")]
    [InlineData("tsh-0012-noi-m")]
    [InlineData("TSH_0012_NOI_M")]
    public void Create_WhenSkuContainsInvalidCharacters_ReturnsFailure(string value)
    {
        Sku.Create(value).IsSuccess.ShouldBeFalse();
    }
}
