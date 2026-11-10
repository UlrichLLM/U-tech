using UTech.Application.Abstractions;
using UTech.Domain.Common;

namespace UTech.Infrastructure.Persistence;

public sealed class SqliteCashSessionBackup(IBackupService backupService) : ICashSessionBackup
{
    public async Task<Result<string>> CreateAfterCloseAsync(CancellationToken cancellationToken)
    {
        var result = await backupService.CreateAsync(
            BackupReason.CashSessionClose,
            cancellationToken);
        return result.IsSuccess
            ? Result<string>.Success(result.Value.LocalPath)
            : Failure();
    }

    private static Result<string> Failure() =>
        Result<string>.Failure(new Error(
            "Cash.Session.BackupFailed",
            "La clôture est enregistrée, mais la sauvegarde automatique a échoué."));
}
