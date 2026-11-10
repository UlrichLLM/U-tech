using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Backup;

public sealed class CreateBackupHandler(
    IBackupService backupService,
    IAuthorizationService authorizationService)
{
    public async Task<Result<BackupInfo>> ExecuteAsync(CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return Result<BackupInfo>.Failure(authorization.Error);
        }

        return await backupService.CreateAsync(BackupReason.Manual, cancellationToken);
    }
}
