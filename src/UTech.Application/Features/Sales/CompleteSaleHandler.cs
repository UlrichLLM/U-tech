using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;
using UTech.Domain.Sales;

namespace UTech.Application.Features.Sales;

public sealed class CompleteSaleHandler(
    ISalesStore store,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock,
    GetCartDiscountPolicyHandler discountPolicyHandler)
{
    public async Task<Result<CompletedSale>> ExecuteAsync(
        CompleteSaleCommand command,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.Sell);
        if (!authorization.IsSuccess)
        {
            return Result<CompletedSale>.Failure(authorization.Error);
        }

        if (command.Lines.Count == 0
            || command.Lines.Any(line => line.VariantId <= 0 || line.Quantity <= 0)
            || command.Lines.Select(line => line.VariantId).Distinct().Count() != command.Lines.Count
            || command.Payments.Count == 0)
        {
            return Failure("Sales.Cart.Invalid", "Le panier ou les paiements sont invalides.");
        }

        var snapshot = await store.GetCheckoutSnapshotAsync(
            command.Lines.Select(line => line.VariantId).ToArray(),
            command.Payments.Select(payment => payment.PaymentMethodId).Distinct().ToArray(),
            cancellationToken);
        if (snapshot.OpenCashSessionId is not { } cashSessionId
            || snapshot.OpenCashSessionBusinessDate != businessClock.Today)
        {
            return Failure("Sales.CashSession.Required", "Ouvrez la caisse avant de vendre.");
        }

        var variants = snapshot.Variants.ToDictionary(variant => variant.Id);
        if (variants.Count != command.Lines.Count
            || command.Lines.Any(line => !variants.TryGetValue(line.VariantId, out var item)
                || !item.IsActive || !item.ProductIsActive))
        {
            return Failure("Sales.Variant.Unavailable", "Un article du panier n'est plus disponible.");
        }

        foreach (var line in command.Lines)
        {
            var variant = variants[line.VariantId];
            if (!snapshot.AllowNegativeStock && line.Quantity > variant.QuantityOnHand)
            {
                return Failure("Sales.Stock.Insufficient", "Le stock disponible est insuffisant.");
            }
        }

        var discountLimit = await discountPolicyHandler.ExecuteAsync(cancellationToken);
        if (!discountLimit.IsSuccess)
        {
            return Result<CompletedSale>.Failure(discountLimit.Error);
        }

        var wholesaleProductIds = command.Lines
            .GroupBy(line => ProductGroupKey(variants[line.VariantId]))
            .Where(group => group.Sum(line => line.Quantity) >= 3)
            .Select(group => group.Key)
            .ToHashSet();
        var linePrices = command.Lines.Select(line =>
        {
            var variant = variants[line.VariantId];
            var unitPrice = wholesaleProductIds.Contains(ProductGroupKey(variant))
                ? variant.WholesalePriceAr
                : variant.PriceOverrideAr ?? variant.RetailPriceAr;
            return new CartDiscountLine(
                Money.FromAriary(unitPrice),
                line.Quantity,
                line.DiscountBasisPoints,
                line.DiscountAmountAr);
        }).ToArray();
        var totals = CartDiscountCalculator.Calculate(
            linePrices,
            command.GlobalDiscountBasisPoints,
            command.GlobalDiscountAmountAr,
            discountLimit.Value);
        if (!totals.IsSuccess)
        {
            return Result<CompletedSale>.Failure(totals.Error);
        }

        var methods = snapshot.PaymentMethods.ToDictionary(method => method.Id);
        var paymentInputs = command.Payments.Select(payment =>
        {
            var method = methods.GetValueOrDefault(payment.PaymentMethodId);
            return new PaymentAllocationInput(
                payment.PaymentMethodId,
                method?.IsCash ?? false,
                method?.RequiresReference ?? false,
                method?.IsActive ?? false,
                payment.AmountAr,
                payment.TenderedAr,
                payment.Reference);
        }).ToArray();
        var allocation = PaymentAllocationCalculator.Calculate(totals.Value.Total.Ariary, paymentInputs);
        if (!allocation.IsSuccess)
        {
            return Result<CompletedSale>.Failure(allocation.Error);
        }

        var saleLines = command.Lines.Select((line, index) =>
        {
            var variant = variants[line.VariantId];
            var unitPrice = linePrices[index].UnitPrice.Ariary;
            var lineSubtotal = checked(unitPrice * line.Quantity);
            var lineDiscount = checked(
                Money.FromAriary(lineSubtotal).ApplyPercent(line.DiscountBasisPoints).Ariary
                + line.DiscountAmountAr);
            return new SaleLineCommit(
                line.VariantId,
                line.Quantity,
                line.DiscountBasisPoints,
                line.DiscountAmountAr,
                variant.Sku,
                variant.Description,
                unitPrice,
                lineDiscount,
                checked(lineSubtotal - lineDiscount),
                variant.UnitCostSnapshotAr,
                wholesaleProductIds.Contains(ProductGroupKey(variant))
                    ? SalePriceTier.Wholesale
                    : SalePriceTier.Retail);
        }).ToArray();

        var commit = new CompleteSaleCommit(
            cashSessionId,
            currentUser.Id,
            businessClock.UtcNow,
            businessClock.Today,
            saleLines,
            allocation.Value.Payments,
            command.GlobalDiscountBasisPoints,
            command.GlobalDiscountAmountAr,
            totals.Value.Subtotal.Ariary,
            totals.Value.TotalDiscount.Ariary,
            totals.Value.Total.Ariary);
        var saved = await store.CompleteSaleAsync(commit, cancellationToken);
        return saved.Outcome switch
        {
            CompleteSaleSaveOutcome.Succeeded => Result<CompletedSale>.Success(saved.Sale!),
            CompleteSaleSaveOutcome.CashSessionClosed => Failure(
                "Sales.CashSession.Required", "Ouvrez la caisse avant de vendre."),
            CompleteSaleSaveOutcome.VariantUnavailable => Failure(
                "Sales.Variant.Unavailable", "Un article du panier n'est plus disponible."),
            CompleteSaleSaveOutcome.InsufficientStock => Failure(
                "Sales.Stock.Insufficient", "Le stock disponible est insuffisant."),
            CompleteSaleSaveOutcome.CatalogChanged => Failure(
                "Sales.Catalog.Changed", "Le catalogue a changé. Vérifiez le panier et réessayez."),
            CompleteSaleSaveOutcome.PaymentMethodUnavailable => Failure(
                "Sales.Payment.MethodInactive", "Un mode de paiement est désactivé."),
            _ => throw new InvalidOperationException("Unknown sale persistence outcome.")
        };
    }

    private static Result<CompletedSale> Failure(string code, string message) =>
        Result<CompletedSale>.Failure(new Error(code, message));

    private static long ProductGroupKey(SaleVariantSnapshot variant) =>
        variant.ProductId > 0 ? variant.ProductId : -variant.Id;
}
