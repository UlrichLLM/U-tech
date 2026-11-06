using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using Shouldly;
using UglyToad.PdfPig;
using UTech.Application.Features.Invoices;
using UTech.Infrastructure.Printing;

namespace UTech.Infrastructure.Tests.Invoices;

public sealed class InvoicePdfGoldenTests
{
    [Fact]
    public void Render_ExtractedInvoiceTextMatchesGoldenWithoutTaxOrUnsetShopIdentifiers()
    {
        var renderer = new QuestPdfInvoiceRenderer();
        var invoice = CreateInvoice(isCancelled: false);

        var result = renderer.Render(new InvoiceDocument(invoice, AmountToWordsFr.ToWords(invoice.TotalAr)));

        result.IsSuccess.ShouldBeTrue();
        using var pdf = PdfDocument.Open(result.Value);
        var extractedText = Normalize(pdf.GetPages().SelectMany(page => page.GetWords()).Select(word => word.Text));
        var expectedText = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Golden", "invoice-standard.txt"));
        extractedText.ShouldBe(Normalize([expectedText]));
        extractedText.ShouldNotContain("TVA", Case.Sensitive);
        extractedText.ShouldNotContain("STAT :");
        extractedText.ShouldNotContain("NIF :");
    }

    [Fact]
    public void Render_ReprintOfCancelledInvoiceMatchesGolden()
    {
        var invoice = CreateInvoice(isCancelled: true);
        var result = new QuestPdfInvoiceRenderer().Render(
            new InvoiceDocument(invoice, AmountToWordsFr.ToWords(invoice.TotalAr)));

        result.IsSuccess.ShouldBeTrue();
        using var pdf = PdfDocument.Open(result.Value);
        var extractedText = Normalize(pdf.GetPages().SelectMany(page => page.GetWords()).Select(word => word.Text));
        var expectedText = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Golden", "invoice-cancelled.txt"));
        extractedText.ShouldBe(Normalize([expectedText]));
        extractedText.ShouldContain("ANNULÉE");
    }

    [Fact]
    public void Render_IncludesShopNifAndStatOnlyWhenConfigured()
    {
        var invoice = CreateInvoice(
            isCancelled: false,
            shopNif: "NIF-123",
            shopStat: "STAT-456");
        var result = new QuestPdfInvoiceRenderer().Render(
            new InvoiceDocument(invoice, AmountToWordsFr.ToWords(invoice.TotalAr)));

        result.IsSuccess.ShouldBeTrue();
        using var pdf = PdfDocument.Open(result.Value);
        var extractedText = Normalize(pdf.GetPages().SelectMany(page => page.GetWords()).Select(word => word.Text));
        var expectedText = File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "Golden", "invoice-shop-identifiers.txt"));
        extractedText.ShouldBe(Normalize([expectedText]));
    }

    [Fact]
    public void Render_WhenShopLogoIsConfigured_EmbedsLogoImage()
    {
        var logo = Convert.FromBase64String(
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAIAAACQd1PeAAAADUlEQVR4nGP4z8AAAAMBAQDJ/pLvAAAAAElFTkSuQmCC");
        var invoice = CreateInvoice(isCancelled: false) with { ShopLogoBytes = logo };

        var result = new QuestPdfInvoiceRenderer().Render(
            new InvoiceDocument(invoice, AmountToWordsFr.ToWords(invoice.TotalAr)));

        result.IsSuccess.ShouldBeTrue();
        Encoding.Latin1.GetString(result.Value).ShouldContain("/Subtype /Image");
    }

    private static InvoiceData CreateInvoice(
        bool isCancelled,
        string? shopNif = null,
        string? shopStat = null) =>
        new(
            1,
            42,
            "F-2026-00001",
            new DateOnly(2026, 11, 5),
            "Alice Dupont",
            null,
            null,
            "Boutique U-tech",
            "Lot 1, Antananarivo",
            "034 000 00 00",
            shopNif,
            shopStat,
            40_000,
            1_000,
            39_000,
            isCancelled,
            [new InvoiceLine("T-shirt coton", 2, 20_000, 1_000, 39_000, true)],
            [new InvoicePayment("Espèces", 39_000)]);

    private static string Normalize(IEnumerable<string> text) =>
        string.Join(' ', Regex.Split(string.Join(' ', text), @"\s+")
            .Where(part => part.Length > 0));
}
