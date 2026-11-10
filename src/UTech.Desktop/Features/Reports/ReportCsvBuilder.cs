using System.Globalization;
using System.Text;
using UTech.Application.Features.Reports;
using UTech.Desktop.Resources;
using UTech.Domain.Reporting;

namespace UTech.Desktop.Features.Reports;

public static class ReportCsvBuilder
{
    private static readonly CultureInfo InvariantCulture = CultureInfo.InvariantCulture;
    private static readonly UTF8Encoding Utf8WithBom = new(true);

    public static ReportCsvFile Build(SalesAnalysisReport report, ReportingDateRange period)
    {
        ArgumentNullException.ThrowIfNull(report);
        var rows = new List<string[]>();
        rows.Add([Strings.ReportPeriod, Strings.ReportFromDate, Strings.ReportToDate]);
        rows.Add(
        [
            Strings.ReportsPageTitle,
            period.StartDate.ToString("dd/MM/yyyy", InvariantCulture),
            period.EndDate.ToString("dd/MM/yyyy", InvariantCulture)
        ]);
        rows.Add([]);
        rows.Add([Strings.ReportTabCategories]);
        rows.Add(
        [
            Strings.ReportTopProductsCategory,
            Strings.ReportSalesCount,
            Strings.ReportQuantity,
            Strings.ReportCsvRevenue
        ]);
        rows.AddRange(report.ByCategory.Select(item => new[]
        {
            EscapeSpreadsheetFormula(item.Name),
            item.SaleCount.ToString(InvariantCulture),
            item.Quantity.ToString(InvariantCulture),
            item.RevenueAr.ToString(InvariantCulture)
        }));
        rows.Add([]);
        rows.Add([Strings.ReportTabSellers]);
        rows.Add([Strings.HistorySeller, Strings.ReportSalesCount, Strings.ReportQuantity, Strings.ReportCsvRevenue]);
        rows.AddRange(report.BySeller.Select(item => new[]
        {
            EscapeSpreadsheetFormula(item.Name),
            item.SaleCount.ToString(InvariantCulture),
            item.Quantity.ToString(InvariantCulture),
            item.RevenueAr.ToString(InvariantCulture)
        }));
        rows.Add([]);
        rows.Add([Strings.ReportTabPaymentMethods]);
        rows.Add([Strings.PaymentMethod, Strings.ReportPaymentCount, Strings.ReportCsvAmount]);
        rows.AddRange(report.ByPaymentMethod.Select(item => new[]
        {
            EscapeSpreadsheetFormula(item.PaymentMethodName),
            item.PaymentCount.ToString(InvariantCulture),
            item.AmountAr.ToString(InvariantCulture)
        }));
        rows.Add([]);
        rows.Add([Strings.ReportTabMarginAndDeadStock]);
        rows.Add([Strings.ReportCsvMetric, Strings.ReportCsvValue]);
        rows.Add([Strings.ReportCsvGrossMargin, report.GrossMargin.MarginAr.ToString(InvariantCulture)]);
        rows.Add([Strings.ReportCostedLines, report.GrossMargin.CostedLineCount.ToString(InvariantCulture)]);
        rows.Add([Strings.ReportCostedQuantity, report.GrossMargin.CostedQuantity.ToString(InvariantCulture)]);
        rows.Add([Strings.ReportUncostedLines, report.GrossMargin.UncostedLineCount.ToString(InvariantCulture)]);
        rows.Add([Strings.ReportUncostedQuantity, report.GrossMargin.UncostedQuantity.ToString(InvariantCulture)]);
        rows.Add([]);
        rows.Add([Strings.ReportDeadStockTitle]);
        rows.Add(
        [
            Strings.ReportDeadStockProduct,
            Strings.ReportTopProductsCategory,
            Strings.ReportDeadStockVariant,
            Strings.ReportStockOnHand,
            Strings.ReportDeadStockLastSale,
            Strings.ReportDaysWithoutSale
        ]);
        rows.AddRange(report.DeadStock.Select(item => new[]
        {
            EscapeSpreadsheetFormula(item.ProductName),
            EscapeSpreadsheetFormula(item.CategoryName),
            EscapeSpreadsheetFormula(item.VariantName),
            item.QuantityOnHand.ToString(InvariantCulture),
            EscapeSpreadsheetFormula(
                item.LastSoldOn?.ToString("dd/MM/yyyy", InvariantCulture) ?? Strings.ReportNeverSold),
            item.DaysWithoutSale?.ToString(InvariantCulture) ?? string.Empty
        }));

        var csv = string.Join("\r\n", rows.Select(row => string.Join(";", row.Select(Escape))));
        var content = Utf8WithBom.GetPreamble().Concat(Utf8WithBom.GetBytes(csv)).ToArray();
        var fileName = string.Create(
            InvariantCulture,
            $"rapports-{period.StartDate:yyyy-MM-dd}-{period.EndDate:yyyy-MM-dd}.csv");
        return new ReportCsvFile(fileName, content);
    }

    private static string Escape(string value) =>
        value.Contains(';')
            || value.Contains('"')
            || value.Contains('\r')
            || value.Contains('\n')
                ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
                : value;

    private static string EscapeSpreadsheetFormula(string value)
    {
        var formula = value.TrimStart(' ', '\t', '\r', '\n');
        return formula.Length > 0 && formula[0] is '=' or '+' or '-' or '@'
            ? $"'{value}"
            : value;
    }
}
