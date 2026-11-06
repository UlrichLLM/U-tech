using System.Data;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using UTech.Application.Abstractions;
using UTech.Application.Features.Catalog;
using UTech.Domain.Catalog;
using UTech.Domain.Common;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfCatalogStore(UTechDbContext context) : ICatalogStore, IProductLifecycleStore
{
    public async Task<CatalogOptions> GetOptionsAsync(CancellationToken cancellationToken) =>
        new(
            await context.Categories.AsNoTracking()
                .Where(category => category.IsActive)
                .OrderBy(category => category.SortOrder)
                .ThenBy(category => category.Name)
                .Select(category => new CatalogCategoryOption(
                    category.Id,
                    category.Code,
                    category.Name,
                    category.SizeScaleId))
                .ToListAsync(cancellationToken),
            await context.Colors.AsNoTracking()
                .Where(color => color.IsActive)
                .OrderBy(color => color.Name)
                .Select(color => new CatalogColorOption(color.Id, color.Code, color.Name))
                .ToListAsync(cancellationToken),
            await context.Sizes.AsNoTracking()
                .Where(size => size.IsActive)
                .OrderBy(size => size.SizeScaleId)
                .ThenBy(size => size.SortOrder)
                .Select(size => new CatalogSizeOption(
                    size.Id,
                    size.SizeScaleId,
                    size.Code,
                    size.Label,
                    size.SortOrder))
                .ToListAsync(cancellationToken));

    public async Task<CatalogCreationResult> CreateProductAsync(
        CreateProductCommand command,
        long actorUserId,
        DateTime createdAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        var category = await context.Categories.AsNoTracking()
            .SingleOrDefaultAsync(
                item => item.Id == command.CategoryId && item.IsActive,
                cancellationToken);
        if (category is null)
        {
            return Failure(CatalogSaveOutcome.InvalidCategory);
        }

        if (command.Variants
            .Select(variant => (variant.ColorId, variant.SizeId))
            .Distinct()
            .Count() != command.Variants.Count)
        {
            return Failure(CatalogSaveOutcome.DuplicateVariant);
        }

        var colorIds = command.Variants.Select(variant => variant.ColorId).Distinct().ToArray();
        var colors = await context.Colors.AsNoTracking()
            .Where(color => colorIds.Contains(color.Id) && color.IsActive)
            .ToDictionaryAsync(color => color.Id, cancellationToken);
        if (colors.Count != colorIds.Length)
        {
            return Failure(CatalogSaveOutcome.InvalidColor);
        }

        var sizeIds = command.Variants.Select(variant => variant.SizeId).Distinct().ToArray();
        var sizes = await context.Sizes.AsNoTracking()
            .Where(size => sizeIds.Contains(size.Id) && size.IsActive)
            .ToDictionaryAsync(size => size.Id, cancellationToken);
        if (sizes.Count != sizeIds.Length
            || sizes.Values.Any(size => size.SizeScaleId != category.SizeScaleId))
        {
            return Failure(CatalogSaveOutcome.InvalidSize);
        }

        var productSequence = await NextCounterAsync(
            $"product:{category.Code}",
            cancellationToken);
        if (productSequence > 9_999)
        {
            return Failure(CatalogSaveOutcome.SequenceExhausted);
        }

        var productCode = string.Create(
            CultureInfo.InvariantCulture,
            $"{category.Code}-{productSequence:D4}");
        var productResult = Product.Create(
            productCode,
            command.Name,
            command.Description,
            category.Id,
            command.Gender,
            Money.FromAriary(command.SalePriceAr),
            command.CostPriceAr is { } costPrice
                ? Money.FromAriary(costPrice)
                : null,
            createdAtUtc,
            command.Images?.ImagePath,
            command.Images?.ThumbnailPath,
            command.WholesalePriceAr is { } wholesalePrice
                ? Money.FromAriary(wholesalePrice)
                : Money.FromAriary(command.SalePriceAr));
        if (!productResult.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Validated product draft failed domain creation: {productResult.Error.Code}.");
        }

        var product = productResult.Value;
        var settings = await context.ShopSettings.AsNoTracking()
            .SingleAsync(item => item.Id == 1, cancellationToken);
        var createdVariants = new List<CreatedVariantSummary>(command.Variants.Count);
        foreach (var requestedVariant in command.Variants)
        {
            var color = colors[requestedVariant.ColorId];
            var size = sizes[requestedVariant.SizeId];
            var skuResult = Sku.Create($"{productCode}-{color.Code}-{size.Code}");
            if (!skuResult.IsSuccess)
            {
                throw new InvalidOperationException(
                    $"A seeded catalog code generated an invalid SKU: {skuResult.Error.Code}.");
            }

            var barcodeSequence = await NextCounterAsync("barcode", cancellationToken);
            if (barcodeSequence > 9_999_999_999)
            {
                return Failure(CatalogSaveOutcome.SequenceExhausted);
            }

            var payload = string.Create(
                CultureInfo.InvariantCulture,
                $"20{barcodeSequence:D10}");
            var barcodeResult = InternalBarcode.FromPayload(payload);
            if (!barcodeResult.IsSuccess)
            {
                throw new InvalidOperationException(
                    $"A generated barcode payload was rejected: {barcodeResult.Error.Code}.");
            }

            var variantResult = ProductVariant.Create(
                product,
                category.SizeScaleId,
                color.Id,
                size.Id,
                size.SizeScaleId,
                skuResult.Value,
                barcodeResult.Value,
                requestedVariant.PriceOverrideAr,
                settings.LowStockDefault);
            if (!variantResult.IsSuccess)
            {
                throw new InvalidOperationException(
                    $"Validated product variant failed domain creation: {variantResult.Error.Code}.");
            }

            context.ProductVariants.Add(variantResult.Value);
            createdVariants.Add(new CreatedVariantSummary(
                skuResult.Value.Value,
                barcodeResult.Value.Value,
                color.Id,
                size.Id));
        }

        await context.SaveChangesAsync(cancellationToken);
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = createdAtUtc,
            UserId = actorUserId,
            Action = "ProductCreated",
            EntityType = "Product",
            EntityId = product.Id
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new CatalogCreationResult(
            CatalogSaveOutcome.Succeeded,
            new CreatedProductSummary(product.Id, product.Code, product.Name, createdVariants));
    }

    public async Task<PagedCatalogProducts> GetProductsAsync(
        ProductListQuery query,
        CancellationToken cancellationToken)
    {
        IQueryable<Product> products;
        if (string.IsNullOrEmpty(query.SearchText))
        {
            products = context.Products.AsNoTracking()
                .Where(product => product.IsActive);
        }
        else
        {
            var searchText = query.SearchText;
            products = context.Products.FromSqlInterpolated($"""
                SELECT p.*
                FROM "Products" AS p
                WHERE p."IsActive" = 1
                    AND (
                        instr(lower(p."Name"), lower({searchText})) > 0
                        OR instr(lower(p."Code"), lower({searchText})) > 0
                        OR EXISTS (
                            SELECT 1
                            FROM "ProductVariants" AS v
                            WHERE v."ProductId" = p."Id"
                                AND v."IsActive" = 1
                                AND (
                                    instr(lower(v."Sku"), lower({searchText})) > 0
                                    OR instr(lower(v."Barcode"), lower({searchText})) > 0
                                )
                        )
                    )
                """).AsNoTracking();
        }

        if (query.CategoryId is { } categoryId)
        {
            products = products.Where(product => product.CategoryId == categoryId);
        }

        if (query.Gender is { } gender)
        {
            products = products.Where(product => product.Gender == gender);
        }

        if (query.ColorId is not null || query.SizeId is not null || query.LowStockOnly)
        {
            products = products.Where(product => context.ProductVariants.Any(variant =>
                variant.ProductId == product.Id
                && variant.IsActive
                && (query.ColorId == null || variant.ColorId == query.ColorId)
                && (query.SizeId == null || variant.SizeId == query.SizeId)
                && (!query.LowStockOnly || variant.QuantityOnHand <= variant.ReorderLevel)));
        }

        var totalCount = await products.CountAsync(cancellationToken);
        var rows = await products
            .OrderBy(product => product.Name)
            .ThenBy(product => product.Code)
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .Select(product => new
            {
                Product = product,
                CategoryName = context.Categories
                    .Where(category => category.Id == product.CategoryId)
                    .Select(category => category.Name)
                    .Single(),
                VariantCount = context.ProductVariants.Count(variant =>
                    variant.ProductId == product.Id && variant.IsActive),
                QuantityOnHand = context.ProductVariants
                    .Where(variant => variant.ProductId == product.Id && variant.IsActive)
                    .Sum(variant => (int?)variant.QuantityOnHand) ?? 0,
                HasLowStockVariant = context.ProductVariants.Any(variant =>
                    variant.ProductId == product.Id && variant.IsActive
                    && variant.QuantityOnHand <= variant.ReorderLevel)
            })
            .ToListAsync(cancellationToken);

        return new PagedCatalogProducts(
            rows.Select(row => new CatalogProductListItem(
                row.Product.Id,
                row.Product.Code,
                row.Product.Name,
                row.CategoryName,
                row.Product.Gender,
                row.Product.SalePrice.Ariary,
                row.Product.CostPrice?.Ariary,
                row.Product.ImagePath,
                row.Product.ThumbnailPath,
                row.VariantCount,
                row.QuantityOnHand,
                row.HasLowStockVariant,
                row.Product.WholesalePrice.Ariary))
                .ToArray(),
            totalCount,
            query.PageIndex,
            query.PageSize);
    }

    public async Task<IReadOnlyList<CatalogVariantItem>> GetVariantsAsync(
        long productId,
        CancellationToken cancellationToken) =>
        await (
            from variant in context.ProductVariants.AsNoTracking()
            join color in context.Colors.AsNoTracking() on variant.ColorId equals color.Id
            join size in context.Sizes.AsNoTracking() on variant.SizeId equals size.Id
            where variant.ProductId == productId
                && variant.IsActive
                && context.Products.Any(product => product.Id == productId && product.IsActive)
            orderby color.Name, size.SortOrder, size.Label
            select new CatalogVariantItem(
                variant.Id,
                color.Name,
                size.Label,
                variant.Sku.Value,
                variant.Barcode.Value,
                variant.QuantityOnHand,
                variant.IsActive,
                variant.PriceOverride == null
                    ? variant.Product.SalePrice.Ariary
                    : variant.PriceOverride.Value.Ariary,
                variant.Product.WholesalePrice.Ariary))
            .ToListAsync(cancellationToken);

    public async Task<CatalogLifecycleOutcome> DeactivateProductAsync(
        long productId,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var product = await context.Products
            .SingleOrDefaultAsync(item => item.Id == productId, cancellationToken);
        if (product is null)
        {
            return CatalogLifecycleOutcome.NotFound;
        }

        if (!product.IsActive)
        {
            return CatalogLifecycleOutcome.AlreadyInactive;
        }

        var variants = await context.ProductVariants
            .Where(variant => variant.ProductId == productId && variant.IsActive)
            .ToListAsync(cancellationToken);
        product.Deactivate();
        foreach (var variant in variants)
        {
            variant.Deactivate();
        }

        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = atUtc,
            UserId = actorUserId,
            Action = "ProductDeactivated",
            EntityType = "Product",
            EntityId = product.Id
        });
        foreach (var variant in variants)
        {
            context.AuditLogs.Add(new AuditLog
            {
                AtUtc = atUtc,
                UserId = actorUserId,
                Action = "ProductVariantDeactivated",
                EntityType = "ProductVariant",
                EntityId = variant.Id
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CatalogLifecycleOutcome.Succeeded;
    }

    public async Task<CatalogLifecycleOutcome> DeactivateVariantAsync(
        long variantId,
        long actorUserId,
        DateTime atUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var variant = await context.ProductVariants
            .Include(item => item.Product)
            .SingleOrDefaultAsync(item => item.Id == variantId, cancellationToken);
        if (variant is null)
        {
            return CatalogLifecycleOutcome.NotFound;
        }

        if (!variant.IsActive || !variant.Product.IsActive)
        {
            return CatalogLifecycleOutcome.AlreadyInactive;
        }

        variant.Deactivate();
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = atUtc,
            UserId = actorUserId,
            Action = "ProductVariantDeactivated",
            EntityType = "ProductVariant",
            EntityId = variant.Id
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return CatalogLifecycleOutcome.Succeeded;
    }

    private async Task<long> NextCounterAsync(string name, CancellationToken cancellationToken)
    {
        var connection = context.Database.GetDbConnection();
        await using var command = connection.CreateCommand();
        command.Transaction = context.Database.CurrentTransaction?.GetDbTransaction()
            ?? throw new InvalidOperationException("Catalog counters require an active transaction.");
        command.CommandType = CommandType.Text;
        command.CommandText = """
            INSERT INTO "Counters" ("Name", "Value")
            VALUES ($name, 1)
            ON CONFLICT("Name") DO UPDATE SET "Value" = "Value" + 1
            RETURNING "Value";
            """;
        var parameter = command.CreateParameter();
        parameter.ParameterName = "$name";
        parameter.Value = name;
        command.Parameters.Add(parameter);
        var value = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt64(value, CultureInfo.InvariantCulture);
    }

    private static CatalogCreationResult Failure(CatalogSaveOutcome outcome) =>
        new(outcome, null);
}
