using UTech.Domain.Common;

namespace UTech.Domain.Sales;

public static class PaymentAllocationCalculator
{
    public static Result<PaymentAllocationSummary> Calculate(
        long totalAr,
        IReadOnlyCollection<PaymentAllocationInput> payments)
    {
        ArgumentNullException.ThrowIfNull(payments);
        if (totalAr < 0)
        {
            return Failure("Sales.Payment.InvalidTotal", "Le total de la vente est invalide.");
        }

        if (payments.Count == 0)
        {
            return Failure("Sales.Payment.Required", "Ajoutez au moins un paiement.");
        }

        var amountTotal = (Int128)0;
        var allocatedPayments = new List<AllocatedPayment>(payments.Count);
        foreach (var payment in payments)
        {
            if (payment.PaymentMethodId <= 0 || payment.AmountAr <= 0)
            {
                return Failure("Sales.Payment.InvalidAmount", "Le montant du paiement est invalide.");
            }

            if (!payment.IsActive)
            {
                return Failure("Sales.Payment.MethodInactive", "Ce mode de paiement est désactivé.");
            }

            var reference = string.IsNullOrWhiteSpace(payment.Reference)
                ? null
                : payment.Reference.Trim();
            if (payment.RequiresReference && reference is null)
            {
                return Failure(
                    "Sales.Payment.ReferenceRequired",
                    "La référence du paiement mobile money est obligatoire.");
            }

            if (payment.IsCash)
            {
                if (payment.TenderedAr is null or < 0 || payment.TenderedAr < payment.AmountAr)
                {
                    return Failure(
                        "Sales.Payment.TenderedInsufficient",
                        "Le montant remis en espèces est inférieur au montant affecté.");
                }
            }
            else if (payment.TenderedAr is not null)
            {
                return Failure(
                    "Sales.Payment.InvalidTendered",
                    "Le montant remis ne s'applique qu'aux paiements en espèces.");
            }

            amountTotal += payment.AmountAr;
            if (amountTotal > long.MaxValue)
            {
                return Failure("Sales.Payment.TotalOverflow", "Le total des paiements est trop élevé.");
            }

            var change = payment.IsCash
                ? checked(payment.TenderedAr!.Value - payment.AmountAr)
                : 0;
            allocatedPayments.Add(new AllocatedPayment(
                payment.PaymentMethodId,
                payment.AmountAr,
                payment.TenderedAr,
                change,
                reference));
        }

        if (amountTotal != totalAr)
        {
            return Failure(
                "Sales.Payment.TotalMismatch",
                "La somme des paiements doit être exactement égale au total de la vente.");
        }

        return Result<PaymentAllocationSummary>.Success(
            new PaymentAllocationSummary(allocatedPayments, (long)amountTotal));
    }

    private static Result<PaymentAllocationSummary> Failure(string code, string message) =>
        Result<PaymentAllocationSummary>.Failure(new Error(code, message));
}
