using Shouldly;
using UTech.Domain.Catalog;
using UTech.Domain.Common;

namespace UTech.Domain.Tests.Catalog;

public sealed class ProductVariantTests
{
    [Fact]
    public void Create_WhenSizeBelongsToProductCategoryScale_ReturnsVariant()
    {
        var product = CreateProduct();
        var sku = Sku.Create("TSH-0001-NOI-M").Value;
        var barcode = InternalBarcode.FromPayload("200000000001").Value;

        var result = ProductVariant.Create(product, 1, 1, 3, 1, sku, barcode, null, 2);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Sku.ShouldBe(sku);
        result.Value.Barcode.ShouldBe(barcode);
        result.Value.QuantityOnHand.ShouldBe(0);
    }

    [Fact]
    public void Create_WhenSizeBelongsToAnotherScale_ReturnsFailure()
    {
        var product = CreateProduct();
        var sku = Sku.Create("TSH-0001-NOI-42").Value;
        var barcode = InternalBarcode.FromPayload("200000000001").Value;

        var result = ProductVariant.Create(product, 1, 1, 16, 5, sku, barcode, null, 2);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.ProductVariant.SizeNotInCategoryScale");
    }

    [Theory]
    [InlineData(1, 0, "Catalog.ProductVariant.InvalidSizeScale")]
    [InlineData(0, 1, "Catalog.ProductVariant.SizeNotInCategoryScale")]
    public void Create_WhenSizeScaleIsInvalid_ReturnsExpectedFailure(
        long productSizeScaleId,
        long sizeSizeScaleId,
        string expectedError)
    {
        var result = ProductVariant.Create(
            CreateProduct(),
            productSizeScaleId,
            1,
            3,
            sizeSizeScaleId,
            Sku.Create("TSH-0001-NOI-M").Value,
            InternalBarcode.FromPayload("200000000001").Value,
            null,
            2);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe(expectedError);
    }

    [Fact]
    public void Create_WhenReorderLevelIsNegative_ReturnsFailure()
    {
        var product = CreateProduct();

        var result = ProductVariant.Create(
            product,
            1,
            1,
            3,
            1,
            Sku.Create("TSH-0001-NOI-M").Value,
            InternalBarcode.FromPayload("200000000001").Value,
            null,
            -1);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.ProductVariant.InvalidReorderLevel");
    }

    [Fact]
    public void Create_WhenPriceOverrideIsNegative_ReturnsFailure()
    {
        var product = CreateProduct();

        var result = ProductVariant.Create(
            product,
            1,
            1,
            3,
            1,
            Sku.Create("TSH-0001-NOI-M").Value,
            InternalBarcode.FromPayload("200000000001").Value,
            -1,
            2);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Catalog.ProductVariant.InvalidPriceOverride");
    }

    private static Product CreateProduct() =>
        Product.Create(
            "TSH-0001",
            "T-shirt coton",
            null,
            1,
            ProductGender.Unisex,
            Money.FromAriary(25_000),
            null,
            new DateTime(2026, 11, 3, 8, 0, 0, DateTimeKind.Utc)).Value;
}
