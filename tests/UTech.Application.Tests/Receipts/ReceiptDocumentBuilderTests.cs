using Shouldly;
using UTech.Application.Features.Sales;

namespace UTech.Application.Tests.Receipts;

public sealed class ReceiptDocumentBuilderTests
{
    [Theory]
    [InlineData(42, "ticket-standard-42.txt")]
    [InlineData(48, "ticket-standard-48.txt")]
    public void Build_StandardSale_MatchesGoldenPreview(int columns, string goldenFile)
    {
        var document = ReceiptDocumentBuilder.Build(CreateInput(), CreateLabels(), columns);
        var preview = TextPreviewRenderer.Render(document);
        var expected = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "Golden",
            goldenFile));

        NormalizeNewLines(preview).ShouldBe(NormalizeNewLines(expected));
        preview.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries)
            .ShouldAllBe(line => line.Length <= columns);
    }

    [Fact]
    public void Build_LongItemDescription_WrapsAtWordsAndKeepsAtMostTwoLines()
    {
        var input = CreateInput() with
        {
            Lines =
            [
                new ReceiptLineData(
                    "T-shirt coton premium coupe longue - Noir profond Taille M en coton bio et confection durable",
                    1,
                    25_000,
                    25_000)
            ]
        };

        var preview = TextPreviewRenderer.Render(
            ReceiptDocumentBuilder.Build(input, CreateLabels(), 42));

        preview.ShouldContain("T-shirt coton premium coupe longue - Noir");
        preview.ShouldContain("…");
    }

    [Fact]
    public void Build_NonCashPaymentAndOptionalShopFields_RendersOnlyAvailableValues()
    {
        var sale = CreateInput() with
        {
            Shop = new ReceiptShopData("BOUTIQUE", null, null, null, null),
            DiscountAr = 0,
            Lines = [],
            Payments = [new ReceiptPaymentData("MVola", 25_000, false, null, 0, "REF-123")],
            Footer = null,
            DiscountDescription = null
        };

        var preview = TextPreviewRenderer.Render(
            ReceiptDocumentBuilder.Build(sale, CreateLabels()));

        preview.ShouldContain("MVola");
        preview.ShouldContain("Réf : REF-123");
        preview.ShouldNotContain("Remise");
        preview.ShouldNotContain("Rendu");
        preview.ShouldNotContain("NIF");
        preview.ShouldNotContain("STAT");
        preview.ShouldNotContain("Tel");
        preview.ShouldNotContain("Merci");
    }

    [Theory]
    [InlineData(42, "ticket-duplicate-42.txt")]
    [InlineData(48, "ticket-duplicate-48.txt")]
    public void Build_DuplicateTicket_MatchesGoldenPreview(int columns, string goldenFile)
    {
        var sale = SetProperty(CreateInput(), "IsDuplicate", true);
        AssertGolden(sale, columns, goldenFile);
    }

    [Theory]
    [InlineData(42, "ticket-cancelled-42.txt")]
    [InlineData(48, "ticket-cancelled-48.txt")]
    public void Build_CancelledTicket_MatchesGoldenPreview(int columns, string goldenFile)
    {
        var sale = SetProperty(CreateInput(), "IsCancelled", true);
        AssertGolden(sale, columns, goldenFile);
    }

    [Theory]
    [InlineData(42, "ticket-wholesale-42.txt")]
    [InlineData(48, "ticket-wholesale-48.txt")]
    public void Build_WholesaleLine_MatchesGoldenPreview(int columns, string goldenFile)
    {
        var line = SetProperty(
            CreateInput().Lines[0],
            "PriceTier",
            Enum.Parse(
                typeof(ReceiptSaleData).Assembly.GetType(
                    "UTech.Application.Features.Sales.SalePriceTier",
                    throwOnError: true)!,
                "Wholesale"));
        var sale = CreateInput() with { Lines = [line] };

        AssertGolden(sale, columns, goldenFile);
    }

    [Theory]
    [InlineData(19)]
    [InlineData(65)]
    public void Build_UnsupportedColumnCount_Throws(int columns)
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => ReceiptDocumentBuilder.Build(CreateInput(), CreateLabels(), columns));
    }

    [Fact]
    public void Render_UnsupportedColumnCount_Throws()
    {
        Should.Throw<ArgumentOutOfRangeException>(
            () => TextPreviewRenderer.Render(new ReceiptDocument(65, [])));
    }

    private static ReceiptSaleData CreateInput() => new(
        new ReceiptShopData(
            "BOUTIQUE EXEMPLE",
            "Lot 12 Analakely, Antananarivo",
            "034 00 000 00",
            "0000000000",
            "00000000000"),
        "T-2026-000123",
        new DateOnly(2026, 11, 2),
        new TimeOnly(14, 35),
        "Rivo",
        115_000,
        5_750,
        109_250,
        [
            new ReceiptLineData("T-shirt coton - Noir - M", 2, 25_000, 50_000),
            new ReceiptLineData("Jean slim - Bleu - 42", 1, 65_000, 65_000)
        ],
        [new ReceiptPaymentData("Especes", 109_250, true, 110_000, 750, null)],
        "Merci de votre visite !\nEchange sous 7 jours avec ticket",
        "Remise 5 %");

    private static ReceiptLabels CreateLabels() => new(
        "Tel",
        "NIF",
        "STAT",
        "Ticket",
        "Vendeur",
        "Sous-total",
        "Remise",
        "TOTAL",
        "Rendu",
        "Réf");

    private static void AssertGolden(ReceiptSaleData sale, int columns, string goldenFile)
    {
        var preview = TextPreviewRenderer.Render(
            ReceiptDocumentBuilder.Build(sale, CreateLabels(), columns));
        var expected = File.ReadAllText(Path.Combine(
            AppContext.BaseDirectory,
            "Golden",
            goldenFile));

        NormalizeNewLines(preview).ShouldBe(NormalizeNewLines(expected));
    }

    private static T SetProperty<T>(T instance, string name, object value)
    {
        var property = typeof(T).GetProperty(name);
        property.ShouldNotBeNull();
        property!.SetValue(instance, value);
        return instance;
    }

    private static string NormalizeNewLines(string value) =>
        value.Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n');
}
