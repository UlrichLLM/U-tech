using UTech.Domain.Common;

namespace UTech.Application.Features.Printing;

public sealed record ReceiptPrintOutcome(Result Result, string? TextPreview = null)
{
    public bool IsSuccess => Result.IsSuccess;

    public Error Error => Result.Error;
}
