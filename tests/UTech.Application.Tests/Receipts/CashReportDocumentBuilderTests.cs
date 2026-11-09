using Shouldly;
using UTech.Application.Features.Cash;
using UTech.Application.Features.Sales;
using UTech.Domain.Cash;

namespace UTech.Application.Tests.Receipts;

public sealed class CashReportDocumentBuilderTests
{
    [Theory]
    [InlineData(42, "cash-remittance-42.txt")]
    [InlineData(48, "cash-remittance-48.txt")]
    public void BuildRemittanceSlip_MatchesGoldenPreview(int columns, string goldenFile)
    {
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
            ["T-2026-000001", "T-2026-000002"]);

        AssertGolden(
            CashReportDocumentBuilder.BuildRemittanceSlip(slip, CreateLabels(), columns),
            goldenFile);
    }

    [Theory]
    [InlineData(42, "cash-daily-summary-42.txt")]
    [InlineData(48, "cash-daily-summary-48.txt")]
    public void BuildDailySummary_MatchesGoldenPreview(int columns, string goldenFile)
    {
        var summary = new CashJournalSummary(
            [],
            20_000,
            95_000,
            new Dictionary<string, long>(StringComparer.Ordinal)
            {
                ["MVola"] = 15_000,
                ["Orange Money"] = 5_000
            },
            20_000,
            -3_000,
            112_000,
            3,
            1,
            120_000);

        AssertGolden(
            CashReportDocumentBuilder.BuildDailySummary(
                summary,
                new DateOnly(2026, 11, 5),
                CreateLabels(),
                columns),
            goldenFile);
    }

    [Fact]
    public void BuildRemittanceSlip_WithoutTicketsShowsEmptyState()
    {
        var slip = new CashRemittanceSlip(
            12,
            new DateOnly(2026, 11, 5),
            "Rivo",
            20_000,
            20_000,
            20_000,
            0,
            null,
            20_000,
            0,
            []);

        var preview = TextPreviewRenderer.Render(
            CashReportDocumentBuilder.BuildRemittanceSlip(slip, CreateLabels(), 42));

        preview.ShouldContain("Aucun ticket");
    }

    [Theory]
    [InlineData(19)]
    [InlineData(65)]
    public void BuildDailySummary_InvalidColumnCountThrows(int columns)
    {
        Should.Throw<ArgumentOutOfRangeException>(() =>
            CashReportDocumentBuilder.BuildDailySummary(
                new CashJournalSummary([], 0, 0, new Dictionary<string, long>(), 0, 0, 0, 0, 0, 0),
                new DateOnly(2026, 11, 5),
                CreateLabels(),
                columns));
    }

    private static CashReportLabels CreateLabels() => new(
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
        "Modes de paiement");

    private static void AssertGolden(ReceiptDocument document, string goldenFile)
    {
        var preview = TextPreviewRenderer.Render(document);
        var expected = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "Golden",
            goldenFile));

        NormalizeNewLines(preview).ShouldBe(NormalizeNewLines(expected));
    }

    private static string NormalizeNewLines(string value) =>
        value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
}
