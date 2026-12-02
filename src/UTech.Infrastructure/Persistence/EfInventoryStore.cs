using Microsoft.EntityFrameworkCore;
using UTech.Application.Abstractions;
using UTech.Application.Features.Inventory;
using UTech.Domain.Inventory;
using UTech.Infrastructure.Persistence.Entities;

namespace UTech.Infrastructure.Persistence;

public sealed class EfInventoryStore(UTechDbContext context) : IInventoryStore
{
    public async Task<PagedInventory> GetInventoryAsync(
        InventoryQuery query,
        CancellationToken cancellationToken)
    {
        var variants = context.ProductVariants.AsNoTracking()
            .Where(variant => variant.IsActive && variant.Product.IsActive);
        if (query.LowStockOnly)
        {
            variants = variants.Where(variant => variant.QuantityOnHand <= variant.ReorderLevel);
        }

        var totalCount = await variants.CountAsync(cancellationToken);
        var rows = await variants
            .OrderBy(variant => variant.Product.Name)
            .ThenBy(variant => variant.Sku)
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .Select(variant => new
            {
                Variant = variant,
                variant.Product.Code,
                variant.Product.Name,
                ColorName = context.Colors
                    .Where(color => color.Id == variant.ColorId)
                    .Select(color => color.Name)
                    .Single(),
                SizeLabel = context.Sizes
                    .Where(size => size.Id == variant.SizeId)
                    .Select(size => size.Label)
                    .Single()
            })
            .ToListAsync(cancellationToken);

        return new PagedInventory(
            rows.Select(row => new InventoryVariantItem(
                row.Variant.Id,
                row.Code,
                row.Name,
                row.ColorName,
                row.SizeLabel,
                row.Variant.Sku.Value,
                row.Variant.QuantityOnHand,
                row.Variant.ReorderLevel,
                row.Variant.QuantityOnHand <= row.Variant.ReorderLevel))
                .ToArray(),
            totalCount,
            query.PageIndex,
            query.PageSize);
    }

    public async Task<StockValuation> GetValuationAsync(CancellationToken cancellationToken)
    {
        var variants = await context.ProductVariants.AsNoTracking()
            .Where(variant => variant.IsActive && variant.Product.IsActive)
            .Select(variant => new
            {
                variant.ProductId,
                variant.QuantityOnHand
            })
            .ToListAsync(cancellationToken);
        var costs = await context.Products.AsNoTracking()
            .Where(product => product.IsActive)
            .Select(product => new
            {
                product.Id,
                CostAr = product.CostPrice == null ? null : (long?)product.CostPrice.Value.Ariary
            })
            .ToDictionaryAsync(product => product.Id, product => product.CostAr, cancellationToken);

        var totalQuantity = 0L;
        var totalCost = 0L;
        var costedVariants = 0;
        foreach (var variant in variants)
        {
            totalQuantity += variant.QuantityOnHand;
            if (costs.TryGetValue(variant.ProductId, out var cost) && cost is { } amount)
            {
                totalCost += variant.QuantityOnHand * amount;
                costedVariants++;
            }
        }

        return new StockValuation(
            totalQuantity,
            totalCost,
            costedVariants,
            variants.Count - costedVariants);
    }

    public async Task<PagedStockMovements> GetMovementHistoryAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken)
    {
        var movements = context.StockMovements.AsNoTracking()
            .Where(movement => movement.VariantId == query.VariantId);
        var totalCount = await movements.CountAsync(cancellationToken);
        var rows = await movements
            .OrderByDescending(movement => movement.CreatedAtUtc)
            .ThenByDescending(movement => movement.Id)
            .Skip(query.PageIndex * query.PageSize)
            .Take(query.PageSize)
            .Select(movement => new
            {
                Movement = movement,
                Username = context.Users
                    .Where(user => user.Id == movement.UserId)
                    .Select(user => user.Username)
                    .Single()
            })
            .ToListAsync(cancellationToken);

        return new PagedStockMovements(
            rows.Select(row => new StockMovementItem(
                row.Movement.Id,
                row.Movement.Type,
                row.Movement.QuantityDelta,
                row.Movement.UnitCostAr,
                row.Movement.Reason,
                row.Movement.UserId,
                row.Username,
                row.Movement.CreatedAtUtc,
                row.Movement.BusinessDate))
                .ToArray(),
            totalCount,
            query.PageIndex,
            query.PageSize);
    }

    public async Task<StockMovementSaveOutcome> RecordMovementAsync(
        RecordStockMovementCommand command,
        long actorUserId,
        DateTime createdAtUtc,
        DateOnly businessDate,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var variant = await context.ProductVariants
            .Include(item => item.Product)
            .SingleOrDefaultAsync(
                item => item.Id == command.VariantId
                    && item.IsActive
                    && item.Product.IsActive,
                cancellationToken);
        if (variant is null)
        {
            return StockMovementSaveOutcome.VariantNotFound;
        }

        var settings = await context.ShopSettings.AsNoTracking()
            .SingleAsync(item => item.Id == 1, cancellationToken);
        var movementResult = StockMovement.Create(
            variant.Id,
            command.Type,
            command.QuantityDelta,
            command.UnitCostAr,
            command.Reason,
            null,
            null,
            actorUserId,
            createdAtUtc,
            businessDate);
        if (!movementResult.IsSuccess)
        {
            throw new InvalidOperationException(
                $"Validated stock movement failed domain creation: {movementResult.Error.Code}.");
        }

        var movement = movementResult.Value;
        var applyResult = movement.ApplyTo(variant, settings.AllowNegativeStock);
        if (!applyResult.IsSuccess)
        {
            return StockMovementSaveOutcome.InsufficientStock;
        }

        context.StockMovements.Add(movement);
        await context.SaveChangesAsync(cancellationToken);
        context.AuditLogs.Add(new AuditLog
        {
            AtUtc = createdAtUtc,
            UserId = actorUserId,
            Action = command.Type == StockMovementType.Receipt
                ? "StockReceived"
                : "StockAdjusted",
            EntityType = "ProductVariant",
            EntityId = variant.Id,
            DetailsJson = System.Text.Json.JsonSerializer.Serialize(new
            {
                movement.QuantityDelta,
                movement.UnitCostAr,
                movement.Reason
            })
        });
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return StockMovementSaveOutcome.Succeeded;
    }
}
