using UTech.Domain.Common;

namespace UTech.Domain.Sales;

public sealed record CartDiscountLine(
    Money UnitPrice,
    int Quantity,
    int DiscountBasisPoints,
    long DiscountAmountAriary);

public sealed record CartDiscountSummary(
    Money Subtotal,
    Money LineDiscount,
    Money GlobalDiscount,
    Money TotalDiscount,
    Money Total);

public static class CartDiscountCalculator
{
    public static Result<CartDiscountSummary> Calculate(
        IReadOnlyList<CartDiscountLine> lines,
        int globalDiscountBasisPoints,
        long globalDiscountAmountAriary,
        int maximumDiscountBasisPoints)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (globalDiscountBasisPoints is < 0 or > 10_000)
        {
            return Failure("Sales.Discount.InvalidPercentage", "Le pourcentage de remise est invalide.");
        }

        if (globalDiscountAmountAriary < 0)
        {
            return Failure("Sales.Discount.InvalidAmount", "Le montant de remise ne peut pas être négatif.");
        }

        if (maximumDiscountBasisPoints is < 0 or > 10_000)
        {
            return Failure("Sales.Discount.InvalidLimit", "Le plafond de remise est invalide.");
        }

        var subtotal = Money.Zero;
        var lineDiscount = Money.Zero;
        foreach (var line in lines)
        {
            if (line.UnitPrice.Ariary < 0
                || line.Quantity <= 0
                || line.DiscountBasisPoints is < 0 or > 10_000
                || line.DiscountAmountAriary < 0)
            {
                return Failure("Sales.Cart.InvalidLine", "Une ligne du panier est invalide.");
            }

            var lineTotalValue = (Int128)line.UnitPrice.Ariary * line.Quantity;
            if (lineTotalValue > long.MaxValue)
            {
                return Failure("Sales.Cart.TotalOverflow", "Le total du panier dépasse la limite autorisée.");
            }

            var lineTotal = Money.FromAriary((long)lineTotalValue);
            var percentageDiscount = lineTotal.ApplyPercent(line.DiscountBasisPoints);
            if (percentageDiscount.Ariary > lineTotal.Ariary
                || line.DiscountAmountAriary > lineTotal.Ariary - percentageDiscount.Ariary)
            {
                return Failure("Sales.Discount.ExceedsSubtotal", "La remise ne peut pas dépasser le montant de la ligne.");
            }

            var nextSubtotal = (Int128)subtotal.Ariary + lineTotal.Ariary;
            var nextLineDiscount = (Int128)lineDiscount.Ariary
                + percentageDiscount.Ariary
                + line.DiscountAmountAriary;
            if (nextSubtotal > long.MaxValue)
            {
                return Failure("Sales.Cart.TotalOverflow", "Le total du panier dépasse la limite autorisée.");
            }

            subtotal = Money.FromAriary((long)nextSubtotal);
            lineDiscount = Money.FromAriary((long)nextLineDiscount);
        }

        if (lineDiscount.Ariary > subtotal.Ariary)
        {
            return Failure("Sales.Discount.ExceedsSubtotal", "La remise ne peut pas dépasser le sous-total.");
        }

        var afterLineDiscount = subtotal - lineDiscount;
        var percentageGlobalDiscount = afterLineDiscount.ApplyPercent(globalDiscountBasisPoints);
        if (percentageGlobalDiscount.Ariary > afterLineDiscount.Ariary
            || globalDiscountAmountAriary > afterLineDiscount.Ariary - percentageGlobalDiscount.Ariary)
        {
            return Failure("Sales.Discount.ExceedsSubtotal", "La remise ne peut pas dépasser le sous-total.");
        }

        var globalDiscount = percentageGlobalDiscount + Money.FromAriary(globalDiscountAmountAriary);
        var totalDiscount = lineDiscount + globalDiscount;
        var total = subtotal - totalDiscount;
        if ((Int128)totalDiscount.Ariary * 10_000
            > (Int128)subtotal.Ariary * maximumDiscountBasisPoints)
        {
            return Failure(
                "Sales.Discount.ExceedsSellerLimit",
                "La remise dépasse le plafond autorisé pour le Vendeur.");
        }

        return Result<CartDiscountSummary>.Success(new CartDiscountSummary(
            subtotal,
            lineDiscount,
            globalDiscount,
            totalDiscount,
            total));
    }

    private static Result<CartDiscountSummary> Failure(string code, string message) =>
        Result<CartDiscountSummary>.Failure(new Error(code, message));
}
