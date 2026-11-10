using System.Text;
using UTech.Application.Features.Reports;
using UTech.Desktop.Features.Reports;
using UTech.Domain.Reporting;

namespace UTech.Desktop.Tests.Reports;

public sealed class ReportCsvBuilderTests
{
    [Fact]
    public void Build_IncludesAllAnalysisTablesWithSemicolonSeparatedUtf8Bom()
    {
        var report = new SalesAnalysisReport(
            [new SalesBreakdownItem("T-shirts; \"premium\"", 2, 3, 183_000)],
            [new SalesBreakdownItem("=1+1", 2, 3, 183_000)],
            [new PaymentMethodSales("Mobile Money", 2, 183_000)],
            new GrossMarginSummary(83_000, 2, 3, 1, 1),
            [new DeadStockVariant("Polo", "Hauts", "Noir · M", 5, null, null)]);

        var file = ReportCsvBuilder.Build(
            report,
            new ReportingDateRange(new DateOnly(2026, 11, 1), new DateOnly(2026, 11, 30)));

        Assert.EndsWith(".csv", file.FileName, StringComparison.OrdinalIgnoreCase);
        Assert.Equal([0xEF, 0xBB, 0xBF], file.Content[..3]);
        var csv = Encoding.UTF8.GetString(file.Content[3..]);
        Assert.Contains("01/11/2026", csv, StringComparison.Ordinal);
        Assert.Contains("30/11/2026", csv, StringComparison.Ordinal);
        Assert.Contains("\"T-shirts; \"\"premium\"\"\";2;3;183000", csv, StringComparison.Ordinal);
        Assert.Contains("'=1+1;2;3;183000", csv, StringComparison.Ordinal);
        Assert.Contains("Mobile Money;2;183000", csv, StringComparison.Ordinal);
        Assert.Contains("Marge brute (Ar);83000", csv, StringComparison.Ordinal);
        Assert.Contains("Polo;Hauts;Noir · M;5;Aucune vente;", csv, StringComparison.Ordinal);
    }
}
