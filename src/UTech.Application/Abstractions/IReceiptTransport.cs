namespace UTech.Application.Abstractions;

public interface IReceiptTransport
{
    public Task SendAsync(
        string printerName,
        ReadOnlyMemory<byte> data,
        CancellationToken cancellationToken);
}
