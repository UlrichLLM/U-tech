using System.Diagnostics;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using UTech.Application.Abstractions;
using UTech.Application.Features.Invoices;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Printing;

public sealed class QuestPdfInvoiceRenderer : IInvoicePdfRenderer
{
    static QuestPdfInvoiceRenderer()
    {
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public Result<byte[]> Render(InvoiceDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(document.Invoice);

        var invoice = document.Invoice;
        byte[] bytes;
        try
        {
            bytes = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4);
                    page.Margin(36);
                    page.DefaultTextStyle(style => style.FontSize(10));
                    page.Header().Column(column =>
                    {
                        if (invoice.IsCancelled)
                        {
                            column.Item()
                                .AlignCenter()
                                .Text("ANNULÉE")
                                .FontSize(24)
                                .Bold()
                                .FontColor(Colors.Red.Medium);
                        }

                        column.Item().Text(invoice.ShopName).FontSize(18).Bold();
                        if (invoice.ShopLogoBytes is { Length: > 0 })
                        {
                            column.Item().Height(72).Image(invoice.ShopLogoBytes).FitArea();
                        }

                        AddIfPresent(column, invoice.ShopAddress);
                        AddIfPresent(column, invoice.ShopPhone);
                        AddIfPresent(column, invoice.ShopNif is { Length: > 0 } ? $"NIF : {invoice.ShopNif}" : null);
                        AddIfPresent(column, invoice.ShopStat is { Length: > 0 } ? $"STAT : {invoice.ShopStat}" : null);
                    });
                    page.Content().PaddingVertical(18).Column(column =>
                    {
                        column.Spacing(10);
                        column.Item().Text($"FACTURE {invoice.Number}").FontSize(16).Bold();
                        column.Item().Text($"Date : {invoice.IssuedDate:dd/MM/yyyy}");
                        column.Item().Text($"Client : {invoice.CustomerName}").Bold();
                        AddIfPresent(column, invoice.CustomerNif is { Length: > 0 } ? $"NIF client : {invoice.CustomerNif}" : null);
                        AddIfPresent(column, invoice.CustomerAddress);

                        column.Item().Table(table =>
                        {
                            table.ColumnsDefinition(columns =>
                            {
                                columns.RelativeColumn(5);
                                columns.ConstantColumn(42);
                                columns.RelativeColumn(2);
                                columns.RelativeColumn(2);
                            });
                            table.Header(header =>
                            {
                                header.Cell().Element(HeaderCell).Text("Désignation");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Qté");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Prix unitaire");
                                header.Cell().Element(HeaderCell).AlignRight().Text("Total");
                            });
                            foreach (var line in invoice.Lines)
                            {
                                table.Cell().Element(BodyCell).Text(
                                    line.IsWholesale ? $"{line.Description} (gros)" : line.Description);
                                table.Cell().Element(BodyCell).AlignRight().Text(line.Quantity.ToString(
                                    System.Globalization.CultureInfo.InvariantCulture));
                                table.Cell().Element(BodyCell).AlignRight().Text(MoneyFormatter.FormatAriary(line.UnitPriceAr));
                                table.Cell().Element(BodyCell).AlignRight().Text(MoneyFormatter.FormatAriary(line.TotalAr));
                            }
                        });

                        column.Item().AlignRight().Text($"Sous-total : {MoneyFormatter.FormatAriary(invoice.SubtotalAr)}");
                        if (invoice.DiscountAr > 0)
                        {
                            column.Item().AlignRight().Text($"Remise : {MoneyFormatter.FormatAriary(invoice.DiscountAr)}");
                        }

                        column.Item().AlignRight().Text($"TOTAL : {MoneyFormatter.FormatAriary(invoice.TotalAr)}")
                            .FontSize(14)
                            .Bold();
                        column.Item().Text($"Arrêté à la somme de : {document.TotalInWords}").Bold();
                        column.Item().Text("Modes de paiement").Bold();
                        foreach (var payment in invoice.Payments)
                        {
                            column.Item().Text($"{payment.Method} : {MoneyFormatter.FormatAriary(payment.AmountAr)}");
                        }
                    });
                    page.Footer().AlignCenter().Text("U-tech");
                });
            }).GeneratePdf();
        }
        catch (Exception exception)
        {
            Trace.TraceError($"Invoice PDF generation failed: {exception.GetType().Name}");
            return Result<byte[]>.Failure(new Error(
                "Invoice.Pdf.GenerationFailed",
                "Le PDF de la facture n'a pas pu être généré. Réessayez."));
        }

        return Result<byte[]>.Success(bytes);
    }

    private static void AddIfPresent(ColumnDescriptor column, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            column.Item().Text(value);
        }
    }

    private static IContainer HeaderCell(IContainer container) =>
        container.BorderBottom(1).BorderColor(Colors.Grey.Medium).PaddingVertical(5).DefaultTextStyle(style => style.Bold());

    private static IContainer BodyCell(IContainer container) =>
        container.BorderBottom(0.5f).BorderColor(Colors.Grey.Lighten2).PaddingVertical(5);
}
