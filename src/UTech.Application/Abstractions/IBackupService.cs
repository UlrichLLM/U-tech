using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public enum BackupReason
{
    Daily,
    Manual,
    CashSessionClose
}

public sealed record BackupInfo(
    string LocalPath,
    DateTimeOffset CreatedAtUtc,
    int RemovableDrivesDetected,
    int RemovableCopiesCreated,
    int RemovableCopyFailures,
    bool RetentionWarning);

public interface IBackupService
{
    public Task<Result<BackupInfo>> CreateAsync(
        BackupReason reason,
        CancellationToken cancellationToken);

    public Task<Result<BackupInfo?>> CreateDailyIfDueAsync(CancellationToken cancellationToken);
}
