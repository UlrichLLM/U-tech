using UTech.Domain.Cash;

namespace UTech.Application.Features.Cash;

public sealed record CashRemittanceSlip(
    long CashSessionId,
    DateOnly BusinessDate,
    string SellerDisplayName,
    long OpeningFloatAr,
    long ExpectedCashAr,
    long CountedCashAr,
    long VarianceAr,
    string? VarianceReason,
    long FloatLeftAr,
    long RemittanceAr,
    IReadOnlyList<string> TicketNumbers);

public static class CashRemittanceSlipBuilder
{
    public static CashRemittanceSlip Build(CashDueSummary summary, string? varianceReason)
    {
        ArgumentNullException.ThrowIfNull(summary);
        if (summary.CashSessionId is null
            || summary.BusinessDate is null
            || string.IsNullOrWhiteSpace(summary.SellerDisplayName))
        {
            throw new ArgumentException("The closed cash-session details are required.", nameof(summary));
        }

        return new CashRemittanceSlip(
            summary.CashSessionId.Value,
            summary.BusinessDate.Value,
            summary.SellerDisplayName,
            summary.OpeningFloatAr,
            summary.ExpectedCashAr,
            summary.CountedCashAr,
            summary.VarianceAr,
            summary.VarianceAr == 0 ? null : varianceReason?.Trim(),
            summary.FloatLeftAr,
            summary.RemittanceAr,
            summary.TicketNumbers ?? []);
    }
}
