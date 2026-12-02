using System.Globalization;
using System.Text;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Backup;
using UTech.Desktop.Features.Backup;
using UTech.Desktop.Resources;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Desktop.Tests.Backup;

public sealed class BackupViewModelTests
{
    private static readonly CompositeFormat UsbCopiesCreatedFormat =
        CompositeFormat.Parse(Strings.BackupUsbCopiesCreated);
    private static readonly CompositeFormat UsbCopyFailuresFormat =
        CompositeFormat.Parse(Strings.BackupUsbCopyFailures);

    [Fact]
    public async Task CreateCommand_CreatesManualBackupAndShowsLocalAndUsbLocations()
    {
        var backupService = new MemoryBackupService();
        var viewModel = CreateViewModel(backupService);

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Equal(BackupReason.Manual, backupService.LastReason);
        Assert.Contains("C:\\U-tech\\backups\\snapshot.db", viewModel.SuccessMessage);
        Assert.Contains(string.Format(
            CultureInfo.CurrentCulture,
            UsbCopiesCreatedFormat,
            1), viewModel.SuccessMessage);
        Assert.Empty(viewModel.ErrorMessage);
    }

    [Fact]
    public async Task CreateCommand_WhenRemovableCopyFails_ShowsWarningAndKeepsLocalBackupSuccess()
    {
        var viewModel = CreateViewModel(new MemoryBackupService
        {
            Backup = new BackupInfo(
                "C:\\U-tech\\backups\\snapshot.db",
                new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero),
                1,
                0,
                1,
                true)
        });

        await viewModel.CreateCommand.ExecuteAsync(null);

        Assert.Contains("snapshot.db", viewModel.SuccessMessage);
        Assert.Contains(string.Format(
            CultureInfo.CurrentCulture,
            UsbCopyFailuresFormat,
            1), viewModel.ErrorMessage);
        Assert.Contains(Strings.BackupRetentionWarning, viewModel.ErrorMessage);
    }

    [Fact]
    public async Task RestoreAsync_RestoresAndShowsSafetyBackup()
    {
        var backupService = new MemoryBackupService();
        var currentUser = new TestCurrentUser();
        var authorization = new AuthorizationService(currentUser);
        var viewModel = new BackupViewModel(
            new CreateBackupHandler(backupService, authorization),
            new RestoreBackupHandler(backupService, authorization));

        var restored = await viewModel.RestoreAsync("C:\\backups\\snapshot.db");

        Assert.True(restored);
        Assert.Contains("snapshot.db", viewModel.SuccessMessage);
        Assert.Contains("safety.db", viewModel.SuccessMessage);
        Assert.Empty(viewModel.ErrorMessage);
    }

    private static BackupViewModel CreateViewModel(MemoryBackupService backupService)
    {
        var currentUser = new TestCurrentUser();
        var handler = new CreateBackupHandler(
            backupService,
            new AuthorizationService(currentUser));
        return new BackupViewModel(handler);
    }

    private sealed class TestCurrentUser : ICurrentUser
    {
        public long Id => 42;
        public Role Role => Role.Owner;
        public bool MustChangePassword => false;
    }

    private sealed class MemoryBackupService : IBackupService
    {
        public BackupInfo Backup { get; init; } = new(
            "C:\\U-tech\\backups\\snapshot.db",
            new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero),
            1,
            1,
            0,
            false);

        public BackupReason? LastReason { get; private set; }

        public Task<Result<BackupInfo>> CreateAsync(
            BackupReason reason,
            CancellationToken cancellationToken)
        {
            LastReason = reason;
            return Task.FromResult(Result<BackupInfo>.Success(Backup));
        }

        public Task<Result<BackupInfo?>> CreateDailyIfDueAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<BackupRestoreInfo>> RestoreAsync(
            string backupPath,
            CancellationToken cancellationToken) =>
            Task.FromResult(Result<BackupRestoreInfo>.Success(
                new BackupRestoreInfo(
                    backupPath,
                    "C:\\U-tech\\backups\\safety.db")));
    }
}
