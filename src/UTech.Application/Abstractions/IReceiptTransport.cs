namespace UTech.Application.Abstractions;

public interface IReceiptTransport
{
    public Task<UTech.Domain.Common.Result> SendAsync(
        string printerName,
        ReadOnlyMemory<byte> data,
        CancellationToken cancellationToken);
}
