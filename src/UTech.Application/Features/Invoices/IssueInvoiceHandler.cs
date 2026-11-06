using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Invoices;

public sealed class IssueInvoiceHandler(
    IInvoiceStore store,
    IInvoicePdfRenderer renderer,
    IAuthorizationService authorizationService,
    ICurrentUser currentUser,
    IBusinessClock businessClock)
{
    public async Task<Result<InvoicePdfFile>> ExecuteAsync(
        long saleId,
        InvoiceCustomerDetails customer,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(customer);
        var authorization = authorizationService.Ensure(Permission.IssueInvoice);
        if (!authorization.IsSuccess)
        {
            return Result<InvoicePdfFile>.Failure(authorization.Error);
        }

        if (saleId <= 0)
        {
            return Failure("Invoice.InvalidSale", "La vente sélectionnée est invalide.");
        }

        var sanitizedCustomer = SanitizeCustomer(customer);
        if (!sanitizedCustomer.IsSuccess)
        {
            return Result<InvoicePdfFile>.Failure(sanitizedCustomer.Error);
        }

        var storedInvoice = await store.CreateOrGetAsync(
            saleId,
            sanitizedCustomer.Value,
            currentUser.Id,
            currentUser.Role == Role.Owner,
            businessClock.Today,
            businessClock.UtcNow,
            cancellationToken);
        if (!storedInvoice.IsSuccess)
        {
            return Result<InvoicePdfFile>.Failure(storedInvoice.Error);
        }

        var document = new InvoiceDocument(
            storedInvoice.Value,
            AmountToWordsFr.ToWords(storedInvoice.Value.TotalAr));
        var pdf = renderer.Render(document);
        return pdf.IsSuccess
            ? Result<InvoicePdfFile>.Success(new InvoicePdfFile(storedInvoice.Value, pdf.Value))
            : Result<InvoicePdfFile>.Failure(pdf.Error);
    }

    private static Result<InvoiceCustomerDetails> SanitizeCustomer(InvoiceCustomerDetails customer)
    {
        var name = InvoiceTextSanitizer.Clean(customer.Name);
        var nif = Optional(InvoiceTextSanitizer.Clean(customer.Nif));
        var address = Optional(InvoiceTextSanitizer.Clean(customer.Address));
        if (name.Length is 0 or > 120 || nif?.Length > 40 || address?.Length > 240)
        {
            return Result<InvoiceCustomerDetails>.Failure(new Error(
                "Invoice.Customer.Invalid",
                "Le nom du client est obligatoire; le nom, le NIF ou l'adresse dépasse la longueur autorisée."));
        }

        return Result<InvoiceCustomerDetails>.Success(new InvoiceCustomerDetails(name, nif, address));
    }

    private static string? Optional(string value) => value.Length == 0 ? null : value;

    private static Result<InvoicePdfFile> Failure(string code, string message) =>
        Result<InvoicePdfFile>.Failure(new Error(code, message));
}
