using Shouldly;
using UTech.Application.Features.Cash;
using UTech.Domain.Cash;

namespace UTech.Application.Tests.Cash;

public sealed class CashRemittanceSlipBuilderTests
{
    [Fact]
    public void Build_UsesClosureSnapshotAndTickets()
    {
        var summary = new CashDueSummary(
            95_000,
            new Dictionary<string, long>(),
            0,
            -3_000,
            112_000,
            111_000,
            -1_000,
            20_000,
            91_000,
            CashSessionId: 12,
            BusinessDate: new DateOnly(2026, 11, 5),
            SellerDisplayName: "Rivo",
            TicketNumbers: ["T-2026-000001", "T-2026-000002"],
            OpeningFloatAr: 20_000);

        var slip = CashRemittanceSlipBuilder.Build(summary, "Écart constaté");

        slip.CashSessionId.ShouldBe(12);
        slip.BusinessDate.ShouldBe(new DateOnly(2026, 11, 5));
        slip.SellerDisplayName.ShouldBe("Rivo");
        slip.OpeningFloatAr.ShouldBe(20_000);
        slip.ExpectedCashAr.ShouldBe(112_000);
        slip.CountedCashAr.ShouldBe(111_000);
        slip.VarianceAr.ShouldBe(-1_000);
        slip.VarianceReason.ShouldBe("Écart constaté");
        slip.FloatLeftAr.ShouldBe(20_000);
        slip.RemittanceAr.ShouldBe(91_000);
        slip.TicketNumbers.ShouldBe(["T-2026-000001", "T-2026-000002"]);
    }

    [Fact]
    public void Build_RejectsMissingSessionDetails()
    {
        var summary = new CashDueSummary(0, new Dictionary<string, long>(), 0, 0, 0, 0, 0, 0, 0);

        Should.Throw<ArgumentException>(() => CashRemittanceSlipBuilder.Build(summary, null));
    }
}
