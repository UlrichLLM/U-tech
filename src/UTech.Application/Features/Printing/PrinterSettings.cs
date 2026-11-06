namespace UTech.Application.Features.Printing;

public sealed record PrinterSettings(
    string? PrinterName,
    int ReceiptColumns,
    int EscPosCodePageIndex,
    int DotNetCodePage);
