using UTech.Application.Abstractions;
using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Features.Backup;

public sealed class RestoreBackupHandler(
    IBackupService backupService,
    IAuthorizationService authorizationService)
{
    public async Task<Result<BackupRestoreInfo>> ExecuteAsync(
        string backupPath,
        CancellationToken cancellationToken)
    {
        var authorization = authorizationService.Ensure(Permission.ManageShopSettings);
        if (!authorization.IsSuccess)
        {
            return Result<BackupRestoreInfo>.Failure(authorization.Error);
        }

        if (string.IsNullOrWhiteSpace(backupPath))
        {
            return Result<BackupRestoreInfo>.Failure(new Error(
                "Backup.InvalidPath",
                "Le fichier de sauvegarde sélectionné est invalide."));
        }

        string fullPath;
        try
        {
            fullPath = Path.GetFullPath(backupPath);
        }
        catch (Exception exception) when (exception is ArgumentException or NotSupportedException)
        {
            return Result<BackupRestoreInfo>.Failure(new Error(
                "Backup.InvalidPath",
                "Le fichier de sauvegarde sélectionné est invalide."));
        }

        return await backupService.RestoreAsync(fullPath, cancellationToken);
    }
}
