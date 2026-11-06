using UTech.Application.Features.Sales;

namespace UTech.Application.Features.Printing;

public sealed record ReceiptPrintData(ReceiptSaleData Sale, PrinterSettings PrinterSettings);
