using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Backup;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Backup;

public sealed class CreateBackupHandlerTests
{
    [Fact]
    public async Task Execute_WhenOwnerRequestsManualBackup_CreatesBackup()
    {
        var backupService = new MemoryBackupService();
        var handler = CreateHandler(backupService, Role.Owner);

        var result = await handler.ExecuteAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeTrue();
        backupService.LastReason.ShouldBe(BackupReason.Manual);
    }

    [Fact]
    public async Task Execute_WhenSellerRequestsManualBackup_RejectsRequest()
    {
        var backupService = new MemoryBackupService();
        var handler = CreateHandler(backupService, Role.Seller);

        var result = await handler.ExecuteAsync(TestContext.Current.CancellationToken);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        backupService.LastReason.ShouldBeNull();
    }

    private static CreateBackupHandler CreateHandler(MemoryBackupService backupService, Role role) =>
        new(backupService, new AuthorizationService(new TestCurrentUser(role)));

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;
        public Role Role { get; } = role;
        public bool MustChangePassword => false;
    }

    private sealed class MemoryBackupService : IBackupService
    {
        public BackupReason? LastReason { get; private set; }

        public Task<Result<BackupInfo>> CreateAsync(
            BackupReason reason,
            CancellationToken cancellationToken)
        {
            LastReason = reason;
            return Task.FromResult(Result<BackupInfo>.Success(
                new BackupInfo("backup.db", new DateTimeOffset(2026, 11, 10, 12, 0, 0, TimeSpan.Zero), 0, 0, 0, false)));
        }

        public Task<Result<BackupInfo?>> CreateDailyIfDueAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<BackupRestoreInfo>> RestoreAsync(
            string backupPath,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
