namespace UTech.Application.Features.Cash;

public sealed record CashSessionHistoryQuery(
    DateOnly? FromDate,
    DateOnly? ToDate,
    long? OpenedByUserId,
    int PageIndex,
    int PageSize);

public sealed record CashSessionHistoryItem(
    long SessionId,
    DateOnly BusinessDate,
    DateTime OpenedAtUtc,
    string SellerName,
    long OpeningFloatAr,
    bool IsOpen,
    DateTime? ClosedAtUtc,
    long? CashExpectedAr,
    long? CashCountedAr,
    long? VarianceAr,
    string? VarianceReason,
    long? FloatLeftAr,
    long? RemittanceAr,
    DateTime? RemittanceConfirmedAtUtc,
    string? RemittanceConfirmedByName)
{
    public string RemittanceStatus =>
        RemittanceAr is null
            ? "None"
            : RemittanceConfirmedAtUtc is null
                ? "Pending"
                : "Confirmed";
}

public sealed record PagedCashSessionHistory(
    IReadOnlyList<CashSessionHistoryItem> Items,
    int TotalCount,
    int PageIndex,
    int PageSize);
