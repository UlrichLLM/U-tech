using Shouldly;
using UTech.Domain.Catalog;
using UTech.Domain.Common;

namespace UTech.Domain.Tests.Catalog;

public sealed class ProductTests
{
    private static readonly DateTime CreatedAtUtc = new(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_WhenFieldsAreValid_ReturnsProduct()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            "Col rond",
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            Money.FromAriary(12_000),
            CreatedAtUtc);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Code.ShouldBe("TSH-0001");
        result.Value.Name.ShouldBe("T-shirt coton");
        result.Value.SalePrice.Ariary.ShouldBe(25_000);
    }

    [Fact]
    public void Create_WhenWholesalePriceIsProvided_PreservesOwnerPrice()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            null,
            CreatedAtUtc,
            wholesalePrice: Money.FromAriary(20_000));

        result.IsSuccess.ShouldBeTrue();
        result.Value.WholesalePrice.Ariary.ShouldBe(20_000);
    }

    [Theory]
    [InlineData(25_000)]
    [InlineData(30_000)]
    public void Create_WhenWholesalePriceIsNotStrictlyLowerThanRetail_ReturnsFailure(
        long wholesaleAr)
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            null,
            CreatedAtUtc,
            wholesalePrice: Money.FromAriary(wholesaleAr));

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidWholesalePrice");
    }

    [Fact]
    public void Create_WhenWholesalePriceIsNegative_ReturnsFailure()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            null,
            CreatedAtUtc,
            wholesalePrice: Money.FromAriary(-1));

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidWholesalePrice");
    }

    [Theory]
    [InlineData("", "T-shirt coton", 1, 25_000, "Catalog.Product.InvalidCode")]
    [InlineData("TSH-0001", "", 1, 25_000, "Catalog.Product.InvalidName")]
    [InlineData("TSH-0001", "T-shirt coton", 0, 25_000, "Catalog.Product.InvalidCategory")]
    [InlineData("TSH-0001", "T-shirt coton", 1, -1, "Catalog.Product.InvalidSalePrice")]
    public void Create_WhenRequiredFieldIsInvalid_ReturnsExpectedError(
        string code,
        string name,
        long categoryId,
        long salePriceAr,
        string expectedError)
    {
        var result = Product.Create(
            code,
            name,
            null,
            categoryId,
            ProductGender.Unisex,
            Money.FromAriary(salePriceAr),
            null,
            CreatedAtUtc);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe(expectedError);
    }

    [Fact]
    public void Create_WhenCostIsNegative_ReturnsFailure()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            Money.FromAriary(-1),
            CreatedAtUtc);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidCostPrice");
    }

    [Fact]
    public void Create_WhenDescriptionExceedsLimit_ReturnsFailure()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            new string('x', 501),
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            null,
            CreatedAtUtc);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidDescription");
    }

    [Fact]
    public void Create_WhenGenderIsUndefined_ReturnsFailure()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            (ProductGender)999,
            Money.FromAriary(25_000),
            null,
            CreatedAtUtc);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidGender");
    }

    [Fact]
    public void Create_WhenCreatedAtIsNotUtc_ReturnsFailure()
    {
        var result = Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            null,
            DateTime.SpecifyKind(CreatedAtUtc, DateTimeKind.Unspecified));

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.Product.InvalidCreatedAt");
    }
}
