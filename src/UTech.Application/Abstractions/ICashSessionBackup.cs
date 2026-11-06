using UTech.Domain.Common;

namespace UTech.Application.Abstractions;

public interface ICashSessionBackup
{
    public Task<Result<string>> CreateAfterCloseAsync(CancellationToken cancellationToken);
}
