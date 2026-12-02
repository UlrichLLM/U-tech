using Shouldly;
using UTech.Application.Abstractions;
using UTech.Application.Authorization;
using UTech.Application.Features.Backup;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Tests.Backup;

public sealed class RestoreBackupHandlerTests
{
    [Fact]
    public async Task Execute_SellerIsRefusedBeforeStoreAccess()
    {
        var service = new TestBackupService();
        var handler = CreateHandler(service, Role.Seller);

        var result = await handler.ExecuteAsync(
            "C:\\backups\\snapshot.db",
            CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Auth.Forbidden");
        service.RestoreCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_BlankPathIsRejectedBeforeStoreAccess()
    {
        var service = new TestBackupService();
        var handler = CreateHandler(service, Role.Owner);

        var result = await handler.ExecuteAsync("   ", CancellationToken.None);

        result.IsSuccess.ShouldBeFalse();
        result.Error.Code.ShouldBe("Backup.InvalidPath");
        service.RestoreCount.ShouldBe(0);
    }

    [Fact]
    public async Task Execute_OwnerRestoresTheSelectedBackup()
    {
        var service = new TestBackupService();
        var handler = CreateHandler(service, Role.Owner);

        var result = await handler.ExecuteAsync(
            "C:\\backups\\snapshot.db",
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.ShouldBe(service.Info);
        service.RestoreCount.ShouldBe(1);
        service.LastPath.ShouldBe("C:\\backups\\snapshot.db");
    }

    private static RestoreBackupHandler CreateHandler(TestBackupService service, Role role) =>
        new(service, new AuthorizationService(new TestCurrentUser(role)));

    private sealed class TestCurrentUser(Role role) : ICurrentUser
    {
        public long Id => 42;

        public Role Role { get; } = role;

        public bool MustChangePassword => false;
    }

    private sealed class TestBackupService : IBackupService
    {
        public BackupRestoreInfo Info { get; } = new(
            "C:\\backups\\snapshot.db",
            "C:\\backups\\safety.db");

        public int RestoreCount { get; private set; }

        public string? LastPath { get; private set; }

        public Task<Result<BackupInfo>> CreateAsync(
            BackupReason reason,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<BackupInfo?>> CreateDailyIfDueAsync(CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<Result<BackupRestoreInfo>> RestoreAsync(
            string backupPath,
            CancellationToken cancellationToken)
        {
            RestoreCount++;
            LastPath = backupPath;
            return Task.FromResult(Result<BackupRestoreInfo>.Success(Info));
        }
    }
}
