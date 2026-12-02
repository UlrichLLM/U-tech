using System.Text.RegularExpressions;
using UTech.Domain.Common;

namespace UTech.Domain.Catalog;

public sealed partial class Product : Entity
{
    private Product()
    {
    }

    public string Code { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public string? Description { get; private set; }

    public long CategoryId { get; private set; }

    public ProductGender Gender { get; private set; }

    public Money SalePrice { get; private set; }

    public Money WholesalePrice { get; private set; }

    public Money? CostPrice { get; private set; }

    public string? ImagePath { get; private set; }

    public string? ThumbnailPath { get; private set; }

    public bool IsActive { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public void Deactivate() => IsActive = false;

    public static Result<Product> Create(
        string code,
        string name,
        string? description,
        long categoryId,
        ProductGender gender,
        Money salePrice,
        Money? costPrice,
        DateTime createdAtUtc,
        string? imagePath = null,
        string? thumbnailPath = null,
        Money? wholesalePrice = null)
    {
        ArgumentNullException.ThrowIfNull(code);
        ArgumentNullException.ThrowIfNull(name);

        if (!ProductCodeRegex().IsMatch(code))
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidCode",
                "Le code produit est invalide."));
        }

        if (name.Length is 0 or > 120 || string.IsNullOrWhiteSpace(name))
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidName",
                "Le nom du produit doit contenir de 1 à 120 caractères."));
        }

        if (description?.Length > 500)
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidDescription",
                "La description ne peut pas dépasser 500 caractères."));
        }

        if (categoryId <= 0)
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidCategory",
                "La catégorie sélectionnée est invalide."));
        }

        if (!Enum.IsDefined(gender))
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidGender",
                "Le genre du produit est invalide."));
        }

        if (salePrice.Ariary < 0)
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidSalePrice",
                "Le prix de vente ne peut pas être négatif."));
        }

        if (wholesalePrice is { Ariary: < 0 })
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidWholesalePrice",
                "Le prix de gros ne peut pas être négatif."));
        }

        if (wholesalePrice is { } wholesale && wholesale.Ariary >= salePrice.Ariary)
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidWholesalePrice",
                "Le prix de gros doit être strictement inférieur au prix de détail."));
        }

        if (costPrice is { Ariary: < 0 })
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidCostPrice",
                "Le prix d'achat ne peut pas être négatif."));
        }

        if (createdAtUtc.Kind != DateTimeKind.Utc)
        {
            return Result<Product>.Failure(new Error(
                "Catalog.Product.InvalidCreatedAt",
                "La date de création doit être en UTC."));
        }

        return Result<Product>.Success(new Product
        {
            Code = code,
            Name = name,
            Description = string.IsNullOrWhiteSpace(description) ? null : description,
            CategoryId = categoryId,
            Gender = gender,
            SalePrice = salePrice,
            WholesalePrice = wholesalePrice ?? salePrice,
            CostPrice = costPrice,
            ImagePath = imagePath,
            ThumbnailPath = thumbnailPath,
            IsActive = true,
            CreatedAtUtc = createdAtUtc
        });
    }

    [GeneratedRegex("^[A-Z]{3}-[0-9]{4}$", RegexOptions.CultureInvariant)]
    private static partial Regex ProductCodeRegex();
}
