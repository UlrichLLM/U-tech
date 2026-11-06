namespace UTech.Infrastructure.Persistence;

internal static class SqliteWriteGate
{
    public static readonly SemaphoreSlim Semaphore = new(1, 1);
}
