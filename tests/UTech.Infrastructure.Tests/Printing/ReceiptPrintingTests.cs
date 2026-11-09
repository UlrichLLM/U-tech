using System.IO;
using System.Text;
using Shouldly;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Printing;
using UTech.Application.Features.Sales;
using UTech.Infrastructure.Printing;

namespace UTech.Infrastructure.Tests.Printing;

public sealed class ReceiptPrintingTests
{
    [Fact]
    public void Sanitize_RemovesControlsNormalizesSpacesAndReplacesUnsupportedCharacters()
    {
        var sanitized = ReceiptTextSanitizer.Sanitize(
            "  Nom\t  produit\u001B[31m\u0085€\nFin  ",
            Encoding.Latin1,
            100);

        sanitized.ShouldBe("Nom produit[31m?\nFin");
    }

    [Fact]
    public void Sanitize_TruncatesTextToMaximumLength()
    {
        ReceiptTextSanitizer.Sanitize("abcdef", Encoding.ASCII, 4)
            .ShouldBe("abcd");
    }

    [Fact]
    public void CreateEncoding_RejectsMultibyteEncodings()
    {
        Should.Throw<ArgumentException>(
            () => new ReceiptCodePage(0, Encoding.UTF8.CodePage).CreateEncoding());
    }

    [Fact]
    public void Render_HostileText_DoesNotEmitEmbeddedPrinterCommands()
    {
        var document = new ReceiptDocument(20, [new ReceiptTextBlock("A\u001B@B")]);

        EscPosRenderer.Render(document, new ReceiptCodePage(19, 858))
            .ShouldBe(Convert.FromHexString("1B401B74134140420A"));
    }

    [Fact]
    public void Render_StandardBlocks_MatchesEscPosGoldenBytes()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var document = new ReceiptDocument(
            20,
            [
                new ReceiptTextBlock("Café", ReceiptTextAlignment.Center, ReceiptTextStyle.Emphasis),
                new ReceiptColumnsBlock("MVola", "25 000 Ar"),
                new ReceiptSeparatorBlock()
            ]);
        var golden = File.ReadAllText(Path.Combine(
                AppContext.BaseDirectory,
                "Golden",
                "receipt-standard.hex.txt"))
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal);
        var expected = Convert.FromHexString(golden);

        EscPosRenderer.Render(document, new ReceiptCodePage(19, 858))
            .ShouldBe(expected);
    }

    [Fact]
    public void Render_CashRemittanceSlip_MatchesEscPosGoldenBytes()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
        var slip = new CashRemittanceSlip(
            12,
            new DateOnly(2026, 11, 5),
            "Rivo",
            20_000,
            112_000,
            111_000,
            -1_000,
            "Écart constaté",
            20_000,
            91_000,
            ["T-2026-000001"]);
        var document = CashReportDocumentBuilder.BuildRemittanceSlip(
            slip,
            new CashReportLabels(
                "BORDEREAU DE VERSEMENT",
                "RECAPITULATIF DE FIN DE JOURNEE",
                "Date",
                "Session",
                "Vendeur",
                "Fond d'ouverture",
                "Espèces attendues",
                "Espèces comptées",
                "Écart",
                "Motif",
                "Fond laissé",
                "Montant du versement",
                "Tickets",
                "Aucun ticket",
                "Signature vendeur",
                "Signature propriétaire",
                "Ventes validées",
                "Ventes annulées",
                "CA du jour",
                "Espèces",
                "Mouvements de caisse",
                "Modes de paiement"),
            42);
        var actualHex = Convert.ToHexString(
            EscPosRenderer.Render(document, new ReceiptCodePage(19, 858)));
        var expectedHex = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "Golden",
            "cash-remittance.hex.txt"))
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace("\r", string.Empty, StringComparison.Ordinal)
            .Replace("\n", string.Empty, StringComparison.Ordinal);

        actualHex.ShouldBe(expectedHex);
    }

    [Fact]
    public async Task EscPosReceiptPrinter_SendsRenderedTestReceiptThroughMemoryTransport()
    {
        var transport = new MemoryReceiptPrinter();
        var printer = new EscPosReceiptPrinter(transport);
        var document = new ReceiptDocument(20, [new ReceiptTextBlock("Test")]);

        var result = await printer.PrintAsync(
            document,
            new PrinterSettings("Thermal-80", 42, 19, 858),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        transport.Jobs.Count.ShouldBe(1);
        transport.Jobs[0].PrinterName.ShouldBe("Thermal-80");
        transport.Jobs[0].Data.ShouldNotBeEmpty();
    }

    [Fact]
    public async Task EscPosReceiptPrinter_WithoutConfiguredPrinterDoesNotSend()
    {
        var transport = new MemoryReceiptPrinter();
        var printer = new EscPosReceiptPrinter(transport);

        var result = await printer.PrintAsync(
            new ReceiptDocument(42, []),
            new PrinterSettings(null, 42, 19, 858),
            TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Printing.PrinterNotConfigured");
        transport.Jobs.ShouldBeEmpty();
    }
}
