using Shouldly;
using UTech.Domain.Sales;

namespace UTech.Domain.Tests.Sales;

public sealed class PaymentAllocationCalculatorTests
{
    [Fact]
    public void Calculate_BR06_07_AcceptsExactMixedAllocationAndCashChange()
    {
        var result = PaymentAllocationCalculator.Calculate(
            30_000,
            [
                new PaymentAllocationInput(1, true, false, true, 20_000, 25_000, null),
                new PaymentAllocationInput(2, false, true, true, 10_000, null, "MV-123")
            ]);

        result.IsSuccess.ShouldBeTrue();
        result.Value.SumAllocatedAriary.ShouldBe(30_000);
        result.Value.Payments[0].ChangeAr.ShouldBe(5_000);
    }

    [Fact]
    public void Calculate_BR06_RejectsInsufficientAllocation()
    {
        var result = PaymentAllocationCalculator.Calculate(
            30_000,
            [new PaymentAllocationInput(1, true, false, true, 29_999, 29_999, null)]);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Payment.TotalMismatch");
    }

    [Fact]
    public void Calculate_BR06_RejectsExcessiveAllocatedAmount()
    {
        var result = PaymentAllocationCalculator.Calculate(
            30_000,
            [new PaymentAllocationInput(1, true, false, true, 30_001, 31_000, null)]);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Payment.TotalMismatch");
    }

    [Fact]
    public void Calculate_BR07_UsesTenderedCashOnlyToComputeChange()
    {
        var result = PaymentAllocationCalculator.Calculate(
            30_000,
            [new PaymentAllocationInput(1, true, false, true, 30_000, 40_000, null)]);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Payments[0].AmountAr.ShouldBe(30_000);
        result.Value.Payments[0].ChangeAr.ShouldBe(10_000);
    }

    [Fact]
    public void Calculate_BR08_RejectsMissingMobileMoneyReference()
    {
        var result = PaymentAllocationCalculator.Calculate(
            30_000,
            [new PaymentAllocationInput(2, false, true, true, 30_000, null, "  ")]);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Sales.Payment.ReferenceRequired");
    }

    [Fact]
    public void Calculate_RejectsInactiveMethodAndCashTenderBelowAllocation()
    {
        var inactive = PaymentAllocationCalculator.Calculate(
            10_000,
            [new PaymentAllocationInput(1, true, false, false, 10_000, 10_000, null)]);
        var underTendered = PaymentAllocationCalculator.Calculate(
            10_000,
            [new PaymentAllocationInput(1, true, false, true, 10_000, 9_999, null)]);

        inactive.Error.Code.ShouldBe("Sales.Payment.MethodInactive");
        underTendered.Error.Code.ShouldBe("Sales.Payment.TenderedInsufficient");
    }
}
