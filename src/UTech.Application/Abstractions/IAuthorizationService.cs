using UTech.Domain.Common;
using UTech.Domain.Identity;

namespace UTech.Application.Abstractions;

public interface IAuthorizationService
{
    public Result Ensure(Permission permission);
}
