using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;
using UTech.Domain.Inventory;

namespace UTech.Application.Features.Inventory;

public sealed class InventoryHandler(
    IInventoryStore inventoryStore,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    private const int MaximumPageSize = 100;

    public async Task<Result<PagedInventory>> ListAsync(
        InventoryQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageInventory);
        if (!authorization.IsSuccess)
        {
            return Result<PagedInventory>.Failure(authorization.Error);
        }

        if (!ValidPage(query.PageIndex, query.PageSize))
        {
            return Result<PagedInventory>.Failure(InvalidQuery());
        }

        return Result<PagedInventory>.Success(
            await inventoryStore.GetInventoryAsync(query, cancellationToken));
    }

    public async Task<Result<StockValuation>> GetValuationAsync(
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageInventory);
        if (!authorization.IsSuccess)
        {
            return Result<StockValuation>.Failure(authorization.Error);
        }

        return Result<StockValuation>.Success(
            await inventoryStore.GetValuationAsync(cancellationToken));
    }

    public async Task<Result<PagedStockMovements>> GetHistoryAsync(
        StockMovementQuery query,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageInventory);
        if (!authorization.IsSuccess)
        {
            return Result<PagedStockMovements>.Failure(authorization.Error);
        }

        if (query.VariantId <= 0 || !ValidPage(query.PageIndex, query.PageSize))
        {
            return Result<PagedStockMovements>.Failure(InvalidQuery());
        }

        return Result<PagedStockMovements>.Success(
            await inventoryStore.GetMovementHistoryAsync(query, cancellationToken));
    }

    public async Task<Result> ReceiveAsync(
        long variantId,
        int quantity,
        long? unitCostAr,
        string? reason,
        CancellationToken cancellationToken) =>
        await RecordAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Receipt,
                quantity,
                unitCostAr,
                reason),
            cancellationToken);

    public async Task<Result> AdjustAsync(
        long variantId,
        int quantityDelta,
        string? reason,
        CancellationToken cancellationToken) =>
        await RecordAsync(
            new RecordStockMovementCommand(
                variantId,
                StockMovementType.Adjustment,
                quantityDelta,
                null,
                reason),
            cancellationToken);

    private async Task<Result> RecordAsync(
        RecordStockMovementCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageInventory);
        if (!authorization.IsSuccess)
        {
            return authorization;
        }

        var reason = string.IsNullOrWhiteSpace(command.Reason) ? null : command.Reason.Trim();
        if (command.VariantId <= 0
            || command.QuantityDelta <= 0 && command.Type == StockMovementType.Receipt
            || command.QuantityDelta == 0
            || command.UnitCostAr is < 0
            || reason?.Length > 250
            || command.Type == StockMovementType.Adjustment
                && (reason is null || reason.Length is < 5 or > 250))
        {
            return Result.Failure(new Error(
                "Inventory.StockMovement.Invalid",
                "La quantité doit être valide et le motif d'ajustement doit contenir au moins 5 caractères."));
        }

        var movement = await inventoryStore.RecordMovementAsync(
            command with { Reason = reason },
            currentUser.Id,
            businessClock.UtcNow,
            businessClock.Today,
            cancellationToken);
        return movement switch
        {
            StockMovementSaveOutcome.Succeeded => Result.Success(),
            StockMovementSaveOutcome.VariantNotFound => Result.Failure(new Error(
                "Inventory.Variant.NotFound",
                "La variante sélectionnée n'existe pas ou est inactive.")),
            StockMovementSaveOutcome.InsufficientStock => Result.Failure(new Error(
                "Inventory.Stock.Insufficient",
                "La quantité disponible ne permet pas cet ajustement.")),
            _ => throw new ArgumentOutOfRangeException(
                nameof(command),
                movement,
                "Unknown stock movement outcome.")
        };
    }

    private static bool ValidPage(int pageIndex, int pageSize) =>
        pageIndex >= 0
        && pageSize is >= 1 and <= MaximumPageSize
        && pageIndex <= int.MaxValue / pageSize;

    private static Error InvalidQuery() => new(
        "Inventory.Query.Invalid",
        "Les critères de consultation du stock sont invalides.");
}
