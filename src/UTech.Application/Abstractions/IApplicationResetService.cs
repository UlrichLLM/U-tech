using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public sealed record ApplicationResetInfo(string BackupPath, bool ImageCleanupWarning);

public interface IApplicationResetService
{
    public Task<Result<ApplicationResetInfo>> ResetAsync(CancellationToken cancellationToken);
}
