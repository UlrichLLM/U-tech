using UTech.Application.Features.Sales;
using UTech.Desktop.Features.Sales;

namespace UTech.Desktop.Tests.Sales;

public sealed class PaymentDialogViewModelTests
{
    [Fact]
    public void TryConfirm_BR06_07AcceptsExactMixedPaymentsAndShowsCashChange()
    {
        var viewModel = CreateViewModel();
        viewModel.Entries[0].AmountAr = 20_000;
        viewModel.Entries[0].TenderedAr = 25_000;
        viewModel.AddPaymentCommand.Execute(null);
        viewModel.Entries[1].SelectedMethodId = 2;
        viewModel.Entries[1].AmountAr = 10_000;
        viewModel.Entries[1].Reference = "MV-1";

        Assert.True(viewModel.TryConfirm());
        Assert.Equal(5_000, viewModel.Entries[0].ChangeAr);
        Assert.Equal(30_000, viewModel.Payments.Sum(payment => payment.AmountAr));
    }

    [Fact]
    public void TryConfirm_BR08RejectsMobileMoneyWithoutReference()
    {
        var viewModel = CreateViewModel();
        viewModel.Entries[0].SelectedMethodId = 2;
        viewModel.Entries[0].AmountAr = 30_000;

        Assert.False(viewModel.TryConfirm());
        Assert.False(string.IsNullOrWhiteSpace(viewModel.ErrorMessage));
    }

    private static PaymentDialogViewModel CreateViewModel() =>
        new(
            30_000,
            [
                new PaymentMethodOption(1, "CASH", "Espèces", true, false, true),
                new PaymentMethodOption(2, "MVOLA", "MVola", false, true, true)
            ]);
}
