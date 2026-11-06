using UTech.Application.Abstractions;

namespace UTech.Infrastructure.Printing;

public sealed class MemoryReceiptPrinter : IReceiptTransport
{
    private readonly List<MemoryReceiptPrintJob> _jobs = [];

    public IReadOnlyList<MemoryReceiptPrintJob> Jobs => _jobs;

    public Task SendAsync(
        string printerName,
        ReadOnlyMemory<byte> data,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _jobs.Add(new MemoryReceiptPrintJob(printerName, data.ToArray()));
        return Task.CompletedTask;
    }
}

public sealed record MemoryReceiptPrintJob(string PrinterName, byte[] Data);
