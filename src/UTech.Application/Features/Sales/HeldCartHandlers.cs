using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Sales;

public sealed record HoldCartCommand(
    IReadOnlyList<HeldCartLine> Lines,
    int GlobalDiscountBasisPoints,
    long GlobalDiscountAmountAr);

public sealed class HoldCartHandler(
    HeldCartStore store,
    IAuthorizationService authorizationService,
    IBusinessClock businessClock)
{
    public Result<HeldCart> Execute(HoldCartCommand command)
    {
        var authorization = authorizationService.Ensure(Permission.Sell);
        if (!authorization.IsSuccess)
        {
            return Result<HeldCart>.Failure(authorization.Error);
        }

        if (command.Lines.Count == 0
            || command.Lines.Any(line => line.VariantId <= 0 || line.Quantity <= 0)
            || command.Lines.Select(line => line.VariantId).Distinct().Count() != command.Lines.Count
            || command.GlobalDiscountBasisPoints is < 0 or > 10_000
            || command.GlobalDiscountAmountAr < 0)
        {
            return Result<HeldCart>.Failure(new Error(
                "Sales.HoldCart.Invalid",
                "Le panier à mettre en attente est invalide."));
        }

        var cart = new HeldCart(
            Guid.NewGuid(),
            command.Lines.ToArray(),
            command.GlobalDiscountBasisPoints,
            command.GlobalDiscountAmountAr,
            businessClock.UtcNow);
        store.Hold(cart);
        return Result<HeldCart>.Success(cart);
    }
}

public sealed class ResumeHeldCartHandler(
    HeldCartStore heldCartStore,
    ISalesStore salesStore,
    IAuthorizationService authorizationService,
    IBusinessClock businessClock)
{
    public async Task<Result<HeldCart>> ExecuteAsync(Guid heldCartId, CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.Sell);
        if (!authorization.IsSuccess)
        {
            return Result<HeldCart>.Failure(authorization.Error);
        }

        var cart = heldCartStore.List().SingleOrDefault(item => item.Id == heldCartId);
        if (cart is null)
        {
            return Result<HeldCart>.Failure(new Error(
                "Sales.HoldCart.NotFound",
                "Le panier en attente est introuvable."));
        }

        var snapshot = await salesStore.GetCheckoutSnapshotAsync(
            cart.Lines.Select(line => line.VariantId).ToArray(),
            [],
            cancellationToken);
        if (snapshot.OpenCashSessionId is null
            || snapshot.OpenCashSessionBusinessDate != businessClock.Today)
        {
            return Result<HeldCart>.Failure(new Error(
                "Sales.CashSession.Required",
                "Ouvrez la caisse avant de reprendre un panier."));
        }

        var variants = snapshot.Variants.ToDictionary(variant => variant.Id);
        if (cart.Lines.Any(line =>
                !variants.TryGetValue(line.VariantId, out var variant)
                || !variant.IsActive
                || !variant.ProductIsActive
                || (!snapshot.AllowNegativeStock && line.Quantity > variant.QuantityOnHand)))
        {
            return Result<HeldCart>.Failure(new Error(
                "Sales.HoldCart.ReferenceUnavailable",
                "Un article du panier est désactivé ou son stock est insuffisant."));
        }

        var refreshed = cart with
        {
            Lines = cart.Lines.Select(line =>
            {
                var variant = variants[line.VariantId];
                return line with
                {
                    ProductId = variant.ProductId,
                    ProductName = variant.ProductName,
                    VariantName = variant.VariantName,
                    RetailUnitPriceAr = variant.PriceOverrideAr ?? variant.RetailPriceAr,
                    WholesaleUnitPriceAr = variant.WholesalePriceAr,
                    QuantityOnHand = variant.QuantityOnHand
                };
            }).ToArray()
        };
        heldCartStore.Take(heldCartId);
        return Result<HeldCart>.Success(refreshed);
    }
}
