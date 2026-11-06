using UTech.Application.Abstractions;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Printing;

public sealed class MemoryReceiptPrinter : IReceiptTransport
{
    private readonly List<MemoryReceiptPrintJob> _jobs = [];

    public IReadOnlyList<MemoryReceiptPrintJob> Jobs => _jobs;

    public Task<Result> SendAsync(
        string printerName,
        ReadOnlyMemory<byte> data,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _jobs.Add(new MemoryReceiptPrintJob(printerName, data.ToArray()));
        return Task.FromResult(Result.Success());
    }
}

public sealed record MemoryReceiptPrintJob(string PrinterName, byte[] Data);
